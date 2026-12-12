namespace DotShell.Core.Media;

using System.Threading;
using DotShell.Core.Audio;

/// <summary>
/// Ритм-часы: превращают громкость баса в BPM, уверенность и «пульс».
///
/// Зачем это нужно: визуализациям (глаз, спирали, паутина, волны) мало одного
/// спектра. Спектр говорит «как громко», но не «когда ударило». Чтобы картинка
/// дышала в такт музыке, нужен факт удара и оценка темпа — их и считает этот класс.
///
/// Как считаем:
///   1. Раз в 50 мс снимаем энергию баса из AudioSpectrum.Bass, а нижние полосы
///      Levels добавляем как страховку (Bass на старте ещё ноль, пока не пришёл
///      первый FFT-кадр). Это и есть ресемплинг: у FFT свой шаг (~43 мс), у нас —
///      жёсткая сетка 20 Гц, одинаковая при любой частоте захвата.
///   2. Держим кольцо энергии на 12 с. По последним ~1.6 с считаем, какой всплеск
///      энергии «обычный», и порог удара делаем адаптивным.
///   3. Удар — это положительная производная энергии выше адаптивного порога,
///      с паузой не меньше 250 мс (быстрее 240 BPM люди не хлопают).
///   4. Интервалы между ударами в пределах 250–1200 мс складываем в историю на 8 с.
///      По ним строим гистограмму BPM, сложенную октавами в диапазон 60–200:
///      детектор ошибается в обе стороны (пропустил удар — интервал вдвое длиннее),
///      поэтому голоса за половинный и двойной темп тоже учитываются.
///   5. Уверенность — это регулярность интервалов: ровный бит даёт близко к 1,
///      случайные всплески — около нуля. Пульс = 1 в момент удара и гаснет за
///      ~0.35 с. Для анимаций пульс важнее BPM: он работает даже пока темпа нет.
///
/// Если звука нет (AudioSpectrum.Current == null, IsRunning == false или
/// HasSignal == false): BPM держим ещё 5 с (трек мог замолчать на паузе), потом
/// обнуляем; пульс честно гаснет. Никаких исключений наружу — таймер работает
/// в фоне, и падение здесь уронило бы весь шелл.
///
/// Потокобезопасность: таймер пишет, UI читает. BPM, уверенность, пульс и
/// HasBeat прикрыты одним lock — это дешевле, чем ловить гонки на float
/// (volatile для float в C# не бывает). Событие BeatDetected приходит на потоке
/// таймера: подписчик сам решает, как перебросить его в UI.
///
/// Все пороги вынесены в константы: живой подбор темпа — это калибровка, и
/// крутить её лучше в одном месте, а не по коду.
/// </summary>
public sealed class RhythmClock : IDisposable
{
    /// <summary>
    /// Глобальная точка доступа для UI-контролов. Ставится ShellServices рядом
    /// с AudioSpectrum.Current, как и остальные разделяемые сервисы.
    /// </summary>
    public static RhythmClock? Current { get; set; }

    // ---------------- настройки ----------------

    /// <summary>Шаг опроса. 50 мс = 20 Гц: чаще FFT всё равно не обновляется.</summary>
    private const int TickMs = 50;

    /// <summary>Кольцо энергии: 240 * 50 мс = 12 с истории. По контракту нужно 8–12 с.</summary>
    private const int HistorySize = 240;

    /// <summary>Окно «обычного» всплеска: 32 * 50 мс = 1.6 с.</summary>
    private const int NoveltyTicks = 32;

    /// <summary>Удар не чаще раза в 250 мс — это уже 240 BPM.</summary>
    private const int MinIntervalMs = 250;

    /// <summary>Интервал длиннее 1.2 с — не удар, а пауза между фразами.</summary>
    private const int MaxIntervalMs = 1200;

    private const float MinBpm = 60f;
    private const float MaxBpm = 200f;

    /// <summary>Бины по 1 BPM от 60 до 200 включительно.</summary>
    private const int BpmBins = 141;

    /// <summary>Сколько интервалов помним. 32 при 120 BPM — это ~16 с, дольше не нужно.</summary>
    private const int MaxIntervals = 32;

    /// <summary>Интервал старше 8 с к текущему темпу отношения уже не имеет.</summary>
    private const int IntervalLifetimeMs = 8000;

    /// <summary>Пульс гаснет с 1 до 0 за 0.35 с.</summary>
    private const float PulseDecaySeconds = 0.35f;

    /// <summary>Сколько живёт BPM после пропажи звука (трек мог встать на паузу).</summary>
    private const int SignalHoldMs = 5000;

    /// <summary>«Ритм идёт» = удар был не позже 2 с назад.</summary>
    private const int HasBeatWindowMs = 2000;

    /// <summary>Ниже этого бас считаем фоном, а не ударом.</summary>
    private const float MinEnergy = 0.08f;

    /// <summary>Абсолютный порог производной: тихие треки тоже должны биться.</summary>
    private const float MinNovelty = 0.035f;

    /// <summary>Добавка к адаптивному порогу, чтобы шум не просачивался в удары.</summary>
    private const float NoveltyFloor = 0.015f;

    /// <summary>Во сколько раз всплеск должен превысить средний, чтобы стать ударом.</summary>
    private const float NoveltyMultiplier = 1.8f;

    /// <summary>Вес голоса за половинный и двойной темп (октавная страховка).</summary>
    private const float HarmonicVote = 0.4f;

    /// <summary>Ширина приоритета «человеческого» темпа в октавах.</summary>
    private const float PriorSigma = 0.7f;

    // ---------------- общее состояние (под lock) ----------------

    private readonly object _sync = new();
    private float _bpm;
    private float _confidence;
    private float _pulse;
    private bool _hasBeat;

    // ---------------- состояние детектора (только поток таймера) ----------------

    private readonly float[] _energy = new float[HistorySize];
    private int _energyHead;
    private int _energyCount;

    private readonly float[] _intervals = new float[MaxIntervals];
    private readonly int[] _intervalTicks = new int[MaxIntervals];
    private int _intervalCount;

    private readonly float[] _hist = new float[BpmBins];
    private readonly float[] _smoothed = new float[BpmBins];

    private int _lastTick;
    private int _lastSignalTick;
    private int _lastBeatTick;
    private bool _hasBeatEver;

    // ---------------- жизненный цикл ----------------

    private readonly object _lifecycle = new();
    private System.Threading.Timer? _timer;
    private int _running;
    private int _ticking;
    private bool _disposed;

    /// <summary>
    /// Запуск опроса. Повторный вызов безопасен. Старт сбрасывает накопленную
    /// статистику: после остановки старые удары и интервалы к новой сессии
    /// отношения не имеют.
    /// </summary>
    public void Start()
    {
        lock (_lifecycle)
        {
            if (_disposed || Volatile.Read(ref _running) != 0) return;

            _energyHead = 0;
            _energyCount = 0;
            _intervalCount = 0;
            _hasBeatEver = false;
            _lastBeatTick = 0;

            lock (_sync)
            {
                _bpm = 0f;
                _confidence = 0f;
                _pulse = 0f;
                _hasBeat = false;
            }

            int now = Environment.TickCount;
            _lastTick = now;
            _lastSignalTick = now;

            Volatile.Write(ref _running, 1);
            // Периодический таймер: колбэк не должен ничего перевзводить.
            // Тик 50 мс — сознательный компромисс: 20 Гц хватает для ударов,
            // а на 100 Гц мы бы просто жгли CPU без пользы для картинки.
            _timer = new System.Threading.Timer(_ => Tick(), null, TickMs, TickMs);
        }
    }

    /// <summary>Остановка опроса. Пульс и HasBeat гаснут сразу, BPM остаётся до старта.</summary>
    public void Stop()
    {
        System.Threading.Timer? timer;
        lock (_lifecycle)
        {
            Volatile.Write(ref _running, 0);
            timer = _timer;
            _timer = null;
        }

        if (timer is not null)
        {
            try { timer.Dispose(); } catch { }
        }

        lock (_sync)
        {
            _pulse = 0f;
            _hasBeat = false;
        }
    }

    public void Dispose()
    {
        lock (_lifecycle)
        {
            if (_disposed) return;
            _disposed = true;
        }

        Stop();
        if (Current == this) Current = null;
    }

    // ---------------- публичное состояние ----------------

    /// <summary>Текущий темп, BPM. 0 = темпа нет (тишина или мало данных).</summary>
    public float Bpm
    {
        get { lock (_sync) return _bpm; }
    }

    /// <summary>
    /// Уверенность в темпе 0..1. Ниже ~0.3 BPM лучше не показывать как факт:
    /// интервалы ещё не устоялись или детектор ловит случайные всплески.
    /// </summary>
    public float Confidence
    {
        get { lock (_sync) return _confidence; }
    }

    /// <summary>
    /// Пульс удара: 1 сразу после удара, гаснет за ~0.35 с. Для анимаций это
    /// главное значение — оно работает даже пока BPM не определился.
    /// </summary>
    public float Pulse
    {
        get { lock (_sync) return _pulse; }
    }

    /// <summary>Был ли удар за последние 2 с, то есть «ритм сейчас идёт».</summary>
    public bool HasBeat
    {
        get { lock (_sync) return _hasBeat; }
    }

    /// <summary>
    /// Новый удар. Аргумент — текущий BPM (0, если темп ещё не определился).
    /// ВАЖНО: событие приходит на потоке таймера, не на UI-потоке.
    /// </summary>
    public event Action<float>? BeatDetected;

    // ---------------- тик ----------------

    private void Tick()
    {
        if (Volatile.Read(ref _running) == 0) return;

        // Колбэки System.Threading.Timer теоретически могут наложиться, если
        // предыдущий тик задержался. Два детектора на одних данных удвоили бы
        // удары, поэтому пропускаем наложение молча.
        if (Interlocked.CompareExchange(ref _ticking, 1, 0) != 0) return;
        try
        {
            TickCore();
        }
        catch
        {
            // Захват звука может умереть в любой момент (смена устройства, RDP).
            // Часы обязаны пережить это молча — они не должны ронять шелл.
        }
        finally
        {
            Volatile.Write(ref _ticking, 0);
        }
    }

    private void TickCore()
    {
        int now = Environment.TickCount;
        int dtMs = ElapsedMs(now, _lastTick);
        _lastTick = now;

        // Первый тик, пауза ОС или переполнение TickCount: считаем обычный шаг,
        // иначе пульс мог бы «прыгнуть» сразу на ноль.
        if (dtMs <= 0 || dtMs > 500) dtMs = TickMs;

        var spectrum = AudioSpectrum.Current;
        bool signal = spectrum is { IsRunning: true, HasSignal: true };
        if (signal) _lastSignalTick = now;

        float energy = SampleEnergy(spectrum);

        // Пульс гаснет на каждом тике, даже в абсолютной тишине: иначе он
        // застынет на единице и визуализации останутся «заведёнными» навсегда.
        lock (_sync)
        {
            _pulse = Math.Max(0f, _pulse - dtMs * 0.001f / PulseDecaySeconds);
            _hasBeat = _hasBeatEver && ElapsedMs(now, _lastBeatTick) < HasBeatWindowMs;
        }

        // Тишина дольше пяти секунд — темпа больше нет. Пульс и уверенность
        // погасли сами, BPM обнуляем, чтобы UI не врал «120 BPM» в пустой комнате.
        if (!signal && ElapsedMs(now, _lastSignalTick) > SignalHoldMs)
            ResetRhythm();

        bool onset = signal && DetectOnset(energy, now);
        PushEnergy(energy);

        if (onset) OnBeat(now);
    }

    /// <summary>
    /// Энергия низа 0..1. Bass — уже сглаженный «низ» спектра (быстро вверх,
    /// медленно вниз), это лучший признак бочки. Нижние полосы Levels добавляем
    /// как страховку на старте, когда Bass ещё не раскачался.
    /// </summary>
    private static float SampleEnergy(AudioSpectrum? spectrum)
    {
        if (spectrum is null) return 0f;

        float bass = spectrum.Bass;
        float low = 0f;
        var levels = spectrum.Levels;
        if (levels is { Length: > 0 })
        {
            int count = Math.Min(6, levels.Length);
            for (int i = 0; i < count; i++) low += levels[i];
            low /= count;
        }

        return Math.Clamp(Math.Max(bass, low), 0f, 1f);
    }

    private void PushEnergy(float energy)
    {
        _energy[_energyHead] = energy;
        _energyHead++;
        if (_energyHead >= HistorySize) _energyHead = 0;
        if (_energyCount < HistorySize) _energyCount++;
    }

    /// <summary>Индекс кольца: 1 — последний записанный замер, 2 — предыдущий и т.д.</summary>
    private int BackIndex(int back)
    {
        int index = _energyHead - back;
        if (index < 0) index += HistorySize;
        return index;
    }

    /// <summary>
    /// Детектор удара: положительная производная энергии выше адаптивного порога.
    ///
    /// Порог считается по истории именно ПРОИЗВОДНОЙ, а не по среднему уровню
    /// энергии: у танцевального трека бас и так гуляет на полшкалы, и порог от
    /// среднего уровня съел бы все удары. Средний всплеск за 1.6 с — это честный
    /// «фон», на фоне которого удар обязан выделиться.
    /// </summary>
    private bool DetectOnset(float energy, int now)
    {
        if (_energyCount < 6) return false;

        float previous = _energy[BackIndex(1)];
        float novelty = energy - previous;
        if (novelty <= 0f) return false;

        if (energy < MinEnergy) return false;

        // Рефрактерный период: не даём одному удару сработать дважды, если
        // энергия дрогнула на спаде.
        if (_hasBeatEver && ElapsedMs(now, _lastBeatTick) < MinIntervalMs) return false;

        int window = Math.Min(NoveltyTicks, _energyCount - 1);
        float sum = 0f;
        for (int back = 1; back <= window; back++)
        {
            float delta = _energy[BackIndex(back)] - _energy[BackIndex(back + 1)];
            if (delta > 0f) sum += delta;
        }

        float meanNovelty = sum / window;
        float threshold = Math.Max(MinNovelty, meanNovelty * NoveltyMultiplier + NoveltyFloor);
        return novelty >= threshold;
    }

    private void OnBeat(int now)
    {
        if (_hasBeatEver)
        {
            int interval = ElapsedMs(now, _lastBeatTick);
            if (interval >= MinIntervalMs && interval <= MaxIntervalMs)
                AddInterval(now, interval);
            // Слишком длинный интервал — не ошибка: трек мог замолчать и начаться
            // снова. Просто не подмешиваем его в статистику темпа.
        }

        _lastBeatTick = now;
        _hasBeatEver = true;

        // Удар случился прямо сейчас: пульс на полную. BPM и уверенность
        // пересчитываем только здесь — на каждом тике это было бы впустую.
        lock (_sync)
        {
            _pulse = 1f;
            _hasBeat = true;
        }

        Reestimate(now);

        float bpm;
        lock (_sync) bpm = _bpm;

        // Вызываем вне lock: подписчик может читать свойства, а внутри lock
        // это грозило бы мёртвой блокировкой.
        BeatDetected?.Invoke(bpm);
    }

    // ---------------- история интервалов ----------------

    private void AddInterval(int now, float intervalMs)
    {
        PruneIntervals(now);

        if (_intervalCount >= MaxIntervals)
        {
            // Сдвигаем на один: самый старый интервал уже неактуален.
            Array.Copy(_intervals, 1, _intervals, 0, MaxIntervals - 1);
            Array.Copy(_intervalTicks, 1, _intervalTicks, 0, MaxIntervals - 1);
            _intervalCount = MaxIntervals - 1;
        }

        _intervals[_intervalCount] = intervalMs;
        _intervalTicks[_intervalCount] = now;
        _intervalCount++;
    }

    private void PruneIntervals(int now)
    {
        int drop = 0;
        while (drop < _intervalCount
               && ElapsedMs(now, _intervalTicks[drop]) > IntervalLifetimeMs)
            drop++;

        if (drop == 0) return;

        Array.Copy(_intervals, drop, _intervals, 0, _intervalCount - drop);
        Array.Copy(_intervalTicks, drop, _intervalTicks, 0, _intervalCount - drop);
        _intervalCount -= drop;
    }

    // ---------------- оценка темпа ----------------

    /// <summary>
    /// Пересчёт BPM по истории интервалов: гистограмма со свёрткой в 60–200,
    /// голоса за гармоники (октавная страховка) и мягкий приоритет темпа около
    /// 120 — без него гистограмма регулярно уезжает в 60/120 на каждом ударе.
    /// </summary>
    private void Reestimate(int now)
    {
        PruneIntervals(now);
        if (_intervalCount == 0) return;

        Array.Clear(_hist, 0, BpmBins);

        for (int i = 0; i < _intervalCount; i++)
        {
            float raw = 60000f / _intervals[i];
            if (!(raw > 0f) || float.IsInfinity(raw)) continue;

            float bpm = raw;
            int folds = 0;
            while (bpm < MinBpm) { bpm *= 2f; folds++; }
            while (bpm > MaxBpm) { bpm *= 0.5f; folds++; }
            if (bpm < MinBpm || bpm > MaxBpm) continue;

            if (folds == 0)
            {
                // Интервал сам попал в рабочий диапазон — он заслуживает полного
                // голоса, а гармоники страхуют пропуски и лишние удары.
                Vote(bpm, 1f);
                Vote(bpm * 0.5f, HarmonicVote);
                Vote(bpm * 2f, HarmonicVote);
            }
            else
            {
                // Октавная догадка. Голосуем осторожно и НЕ плодим её гармоники:
                // иначе, например, интервал 294 мс (204 BPM, чуть выше потолка)
                // превращался бы в 102 с полным весом и перебивал настоящие 180.
                Vote(bpm, 0.5f);
            }
        }

        // Мягкий треугольник по соседним бинам: темп «128.3» должен попадать в
        // тот же бин, что и «128», а не прыгать между двумя.
        for (int i = 0; i < BpmBins; i++)
        {
            float sum = _hist[i] * 3f;
            if (i > 0) sum += _hist[i - 1] * 2f;
            if (i > 1) sum += _hist[i - 2];
            if (i < BpmBins - 1) sum += _hist[i + 1] * 2f;
            if (i < BpmBins - 2) sum += _hist[i + 2];

            _smoothed[i] = sum * TempoPrior(MinBpm + i);
        }

        // Пик гистограммы — это и есть темп.
        int best = 0;
        for (int i = 1; i < BpmBins; i++)
            if (_smoothed[i] > _smoothed[best]) best = i;

        // Параболическая доводка между бинами даёт дробный BPM (128.4):
        // без неё 120 и 121 — просто соседние бины, и темп «дребезжит».
        float shift = 0f;
        if (best > 0 && best < BpmBins - 1)
        {
            float left = _smoothed[best - 1];
            float middle = _smoothed[best];
            float right = _smoothed[best + 1];
            float denominator = left - 2f * middle + right;
            if (Math.Abs(denominator) > 1e-4f)
                shift = Math.Clamp(0.5f * (left - right) / denominator, -0.5f, 0.5f);
        }

        float estimate = Math.Clamp(MinBpm + best + shift, MinBpm, MaxBpm);
        float confidence = EstimateConfidence(estimate);

        lock (_sync)
        {
            // Октавный скачок (60→120) сглаживать бессмысленно: UI увидел бы
            // проезд через 90. Такие прыжки переносим сразу, мелкие — плавно.
            if (_bpm <= 0f || Math.Abs(estimate - _bpm) > Math.Max(8f, _bpm * 0.15f))
                _bpm = estimate;
            else
                _bpm += (estimate - _bpm) * 0.35f;

            _confidence = confidence;
        }
    }

    /// <summary>Один голос в гистограмму. Вне диапазона 60–200 голос игнорируется.</summary>
    private void Vote(float bpm, float weight)
    {
        if (bpm < MinBpm || bpm > MaxBpm) return;

        int bin = (int)MathF.Round(bpm - MinBpm);
        if (bin < 0) bin = 0;
        else if (bin >= BpmBins) bin = BpmBins - 1;

        _hist[bin] += weight;
    }

    /// <summary>
    /// Приводит темп к ближайшей октаве от reference. Нужно для уверенности:
    /// пропущенный удар даёт интервал вдвое длиннее, но ритм от этого не хуже.
    /// </summary>
    private static float AlignOctave(float bpm, float reference)
    {
        if (!(bpm > 0f) || !(reference > 0f)) return bpm;

        // Ближайшая октава по логарифму: k = round(log2(reference / bpm)).
        // Именно round, а не «пока не влезет в ±40 %»: иначе 63 BPM при
        // reference 120 удваивалось бы до 126 и уже не возвращалось назад.
        int octaves = (int)Math.Round(Math.Log(reference / bpm) / Math.Log(2.0));
        octaves = Math.Clamp(octaves, -8, 8);

        while (octaves > 0) { bpm *= 2f; octaves--; }
        while (octaves < 0) { bpm *= 0.5f; octaves++; }
        return bpm;
    }

    /// <summary>
    /// Мягкий приоритет «человеческого» темпа: 120 BPM вес 1, 60 и 240 — заметно
    /// меньше. Это подсказка, а не жёсткий диапазон: решительный перевес голосов
    /// за медленный или быстрый темп всё равно победит.
    /// </summary>
    private static float TempoPrior(float bpm)
    {
        double octaves = Math.Log(bpm / 120.0) / Math.Log(2.0);
        double x = octaves / PriorSigma;
        return (float)Math.Exp(-0.5 * x * x);
    }

    /// <summary>
    /// Уверенность = регулярность интервалов (0..1) с поправкой на количество
    /// данных. Один-два интервала ещё ничего не доказывают: по одному удару
    /// октаву не определить.
    /// </summary>
    private float EstimateConfidence(float estimate)
    {
        if (_intervalCount == 0) return 0f;

        // Допуск задаём в процентах от темпа, а не в абсолютных BPM: на 120 BPM
        // сетка опроса 50 мс даёт ±6 BPM дрожания, и жёсткие ±5 BPM записали бы
        // ровный бит в «нерегулярный». На 180 BPM процентов нужно больше.
        float tolerance = Math.Max(4f, estimate * 0.07f);

        float spread = 0f;
        int near = 0;
        int counted = 0;

        for (int i = 0; i < _intervalCount; i++)
        {
            // Здесь берём сырой темп, без свёртки в 60–200: свёртка на границах
            // диапазона сама добавила бы октавную ошибку, а AlignOctave решает
            // октаву честно — от уже найденного estimate.
            float bpm = 60000f / _intervals[i];
            if (!(bpm > 0f)) continue;

            float aligned = AlignOctave(bpm, estimate);
            float deviation = Math.Abs(aligned - estimate);
            spread += deviation;
            if (deviation <= tolerance) near++;
            counted++;
        }

        if (counted == 0) return 0f;

        float consistency = near / (float)counted;
        float regularity = Math.Clamp(1f - spread / counted / (tolerance * 2f), 0f, 1f);
        float countFactor = Math.Clamp((_intervalCount - 1) / 6f, 0.15f, 1f);

        return Math.Clamp((consistency * 0.6f + regularity * 0.4f) * countFactor, 0f, 1f);
    }

    // ---------------- сброс и мелочи ----------------

    /// <summary>
    /// Тишина дольше SignalHoldMs: темпа нет. Саму статистику ударов чистим,
    /// чтобы следующий трек не наследовал интервалы предыдущего.
    /// </summary>
    private void ResetRhythm()
    {
        _intervalCount = 0;
        _hasBeatEver = false;

        lock (_sync)
        {
            _bpm = 0f;
            _confidence = 0f;
        }
    }

    /// <summary>
    /// Сколько миллисекунд прошло между двумя показаниями Environment.TickCount.
    /// unchecked-вычитание корректно переживает переполнение счётчика (раз в ~24.8 суток).
    /// </summary>
    private static int ElapsedMs(int now, int then) => unchecked(now - then);
}
