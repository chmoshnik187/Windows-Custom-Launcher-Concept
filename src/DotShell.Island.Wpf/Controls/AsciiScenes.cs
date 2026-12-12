namespace DotShell.Island.Wpf.Controls;

using System.Collections.Concurrent;
using System.Globalization;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

// Portions adapted from ascii.rest (MIT, @bas3line) — visual algorithms of
// the scenes below are ported from its TypeScript sources; see the comment
// above each scene for the source file it came from. The glyph rasteriser,
// palettes and the BGRA blit are DotShell's own (same idea as FamiliarEyeRenderer).

/// <summary>Доступные ASCII-сцены (порты ascii.rest + собственный блейзер).</summary>
public enum AsciiSceneKind
{
    // Меланхолия: медленные, детерминированные сцены «хтонической печали».
    ChthonicSorrow,
    DeterministicSadness,
    AshenSun,
    Drowned,
    Wilt,
    FuneralRain,
    Entropy,
    LonelyWindow,
    // Элегантная, красивая грусть: декадентская сдержанность.
    WillowRiver,
    BeautifulSorrow,
    ChildhoodGrievance,
    SecularMelancholy,
    // Музыкальные референсы Пиро: клуб, море, око, крылья, черепа и цветы.
    DiscoElysium,
    SeaWorried,
    TheEye,
    HundredWings,
    FlowersOnSkulls,
    HellEmpty,
    DelnadrisBye,
    DanceCrescent,
    WitchHammer,
    Valkyrie,
    FavoriteCellar,
    // Умиротворение: тихие медленные сцены без спецэффектов.
    QuietSnow,
    StillWater,
    SlowBreath,
    Candlelight,
    DawnMist,
    GardenAfterRain,
    // Атмосферные кинематографичные сцены по референсам владельца.
    Koi,
    BlackHole,
    GlitchFace,
    CrimsonEye,
    NeonSpider,
    NeuralNet,
    // Порты ascii.rest и собственные сцены.
    Donut,
    TorusKnot,
    DnaHelix,
    Tesseract,
    Starfield,
    Galaxy,
    Eclipse,
    Earth,
    Plasma,
    Mandelbrot,
    JuliaSet,
    Voronoi,
    Sierpinski,
    WaveInterference,
    Chladni,
    Tunnel,
    Rotozoomer,
    Aurora,
    Rain,
    Fireflies,
    Jellyfish,
    Butterfly,
    MatrixRain,
    Synthwave,
    DoomFire,
    Snowfall,
}

/// <summary>
/// Набор живых ASCII-сцен для острова, виджетов и нативного оверлея.
///
/// Зачем отдельный движок, а не WPF-элементы на каждую сцену: кадр — это
/// сетка 8×12-глифов, собранная в маленькую BGRA-картинку. Одна сцена —
/// чистая функция от (сетка, время, пульс, спектр, взгляд), поэтому кадры
/// дешёвые, а сцены можно менять хоть каждую секунду.
///
/// Почему порт ascii.rest, а не свои картинки: у ascii.rest (MIT) уже есть
/// алгоритмы с настоящей геометрией — тор, узел, тессеракт, Мандельброт,
/// Хладни, аврора. Врать «красивыми обоями» не нужно: математика даёт
/// движение, которое не надоедает и не выглядит как случайный шум.
///
/// Производительность: маски глифов кэшируются (Cascadia Mono), массив
/// пикселей не аллоцируется — пишем в переданный int[] BGRA. Цель — кадр
/// дешевле 8 мс на сетке 120×60.
/// </summary>
public sealed class AsciiSceneEngine
{
    /// <summary>Глиф — это ячейка 8×12 пикселей: как в FamiliarEyeRenderer.</summary>
    public const int MaskW = 8;
    public const int MaskH = 12;

    /// <summary>Все сцены в том порядке, в каком их удобно показывать в списке.</summary>
    public static readonly AsciiSceneKind[] AllKinds =
    {
        AsciiSceneKind.ChthonicSorrow,
        AsciiSceneKind.DeterministicSadness,
        AsciiSceneKind.AshenSun,
        AsciiSceneKind.Drowned,
        AsciiSceneKind.Wilt,
        AsciiSceneKind.FuneralRain,
        AsciiSceneKind.Entropy,
        AsciiSceneKind.LonelyWindow,
        AsciiSceneKind.WillowRiver,
        AsciiSceneKind.BeautifulSorrow,
        AsciiSceneKind.ChildhoodGrievance,
        AsciiSceneKind.SecularMelancholy,
        AsciiSceneKind.DiscoElysium,
        AsciiSceneKind.SeaWorried,
        AsciiSceneKind.TheEye,
        AsciiSceneKind.HundredWings,
        AsciiSceneKind.FlowersOnSkulls,
        AsciiSceneKind.HellEmpty,
        AsciiSceneKind.DelnadrisBye,
        AsciiSceneKind.DanceCrescent,
        AsciiSceneKind.WitchHammer,
        AsciiSceneKind.Valkyrie,
        AsciiSceneKind.FavoriteCellar,
        AsciiSceneKind.QuietSnow,
        AsciiSceneKind.StillWater,
        AsciiSceneKind.SlowBreath,
        AsciiSceneKind.Candlelight,
        AsciiSceneKind.DawnMist,
        AsciiSceneKind.GardenAfterRain,
        AsciiSceneKind.Koi,
        AsciiSceneKind.BlackHole,
        AsciiSceneKind.GlitchFace,
        AsciiSceneKind.CrimsonEye,
        AsciiSceneKind.NeonSpider,
        AsciiSceneKind.NeuralNet,
        AsciiSceneKind.Donut,
        AsciiSceneKind.TorusKnot,
        AsciiSceneKind.DnaHelix,
        AsciiSceneKind.Tesseract,
        AsciiSceneKind.Starfield,
        AsciiSceneKind.Galaxy,
        AsciiSceneKind.Eclipse,
        AsciiSceneKind.Earth,
        AsciiSceneKind.Plasma,
        AsciiSceneKind.Mandelbrot,
        AsciiSceneKind.JuliaSet,
        AsciiSceneKind.Voronoi,
        AsciiSceneKind.Sierpinski,
        AsciiSceneKind.WaveInterference,
        AsciiSceneKind.Chladni,
        AsciiSceneKind.Tunnel,
        AsciiSceneKind.Rotozoomer,
        AsciiSceneKind.Aurora,
        AsciiSceneKind.Rain,
        AsciiSceneKind.Fireflies,
        AsciiSceneKind.Jellyfish,
        AsciiSceneKind.Butterfly,
        AsciiSceneKind.MatrixRain,
        AsciiSceneKind.Synthwave,
        AsciiSceneKind.DoomFire,
        AsciiSceneKind.Snowfall,
    };

    /// <summary>Текущая сцена. По умолчанию — «Цветы над черепами».</summary>
    public AsciiSceneKind Scene { get; set; } = AsciiSceneKind.TheEye;

    /// <summary>Кэш растровых масок глифов: буква → 8×12 бит альфы.</summary>
    private static readonly ConcurrentDictionary<char, byte[]> GlyphMasks = new();

    /// <summary>Сетка глифов и яркость каждого глифа (0..1), переиспользуются кадр за кадром.</summary>
    private char[] _glyphs = Array.Empty<char>();
    private float[] _level = Array.Empty<float>();
    private float[] _depth = Array.Empty<float>();

    /// <summary>Общий вспомогательный буфер (поле яркости, «снег», «вода») — не на кадр.</summary>
    private float[] _scratch = Array.Empty<float>();

    /// <summary>Временные буферы для глитч-сдвига строк — не аллоцируются каждый кадр.</summary>
    private char[] _rowChars = Array.Empty<char>();
    private float[] _rowLevel = Array.Empty<float>();

    private int _cols;
    private int _rows;
    private double _lastT = double.NaN;

    // --- кэши предвычислений конкретных сцен (живут на инстанс, не на кадр) ---
    private int _cacheCols, _cacheRows;
    private float[]? _sierpRank;
    private int[]? _sierpMarks;
    private char[][]? _chladniMarks;
    private float[]? _eclipseCorona, _eclipseRing, _eclipseAngle;
    private byte[]? _eclipseStars;
    private int[]? _sierpFirst;
    private int _sierpCycle = int.MinValue;
    private float[]? _tunU, _tunV, _tunZ, _tunL;
    private int _tunW, _tunH;

    // --- состояние Doom fire (единственная сцена с настоящей симуляцией) ---
    private float[]? _fire;
    private float[]? _fireBed, _fireTall, _fireCool;
    private int _fireW, _fireH, _fireRows, _fireN;
    private float _fireAcc;

    // =====================================================================
    //  Публичный контракт
    // =====================================================================

    public static string DisplayName(AsciiSceneKind kind) => kind switch
    {
        AsciiSceneKind.ChthonicSorrow => "Хтоническая печаль",
        AsciiSceneKind.DeterministicSadness => "Детерминированная грусть",
        AsciiSceneKind.AshenSun => "Пепельное солнце",
        AsciiSceneKind.Drowned => "Утонувший",
        AsciiSceneKind.Wilt => "Увядание",
        AsciiSceneKind.FuneralRain => "Похоронный дождь",
        AsciiSceneKind.Entropy => "Энтропия",
        AsciiSceneKind.LonelyWindow => "Одинокое окно",
        AsciiSceneKind.WillowRiver => "Ива над рекой",
        AsciiSceneKind.BeautifulSorrow => "Красивая грусть",
        AsciiSceneKind.ChildhoodGrievance => "Детская обида",
        AsciiSceneKind.SecularMelancholy => "Светская тоска",
        AsciiSceneKind.DiscoElysium => "Диско Элизиум",
        AsciiSceneKind.SeaWorried => "Море волнуется",
        AsciiSceneKind.TheEye => "Око",
        AsciiSceneKind.HundredWings => "Стотысячекрылые",
        AsciiSceneKind.FlowersOnSkulls => "Цветы над черепами",
        AsciiSceneKind.HellEmpty => "Ад пуст, все бесы здесь",
        AsciiSceneKind.DelnadrisBye => "Дельнадрис, пока",
        AsciiSceneKind.DanceCrescent => "Танцуй, полумесяц",
        AsciiSceneKind.WitchHammer => "Молот ведьм",
        AsciiSceneKind.Valkyrie => "Валькирия",
        AsciiSceneKind.FavoriteCellar => "Мой любимый погребок",
        AsciiSceneKind.QuietSnow => "Тихий снег",
        AsciiSceneKind.StillWater => "Тихая вода",
        AsciiSceneKind.SlowBreath => "Медленное дыхание",
        AsciiSceneKind.Candlelight => "Свеча",
        AsciiSceneKind.DawnMist => "Рассветный туман",
        AsciiSceneKind.GardenAfterRain => "Сад после дождя",
        AsciiSceneKind.Koi => "Золотые кои",
        AsciiSceneKind.BlackHole => "Чёрная дыра",
        AsciiSceneKind.GlitchFace => "Глитч-лицо",
        AsciiSceneKind.CrimsonEye => "Багровый глаз",
        AsciiSceneKind.NeonSpider => "Неоновый паук",
        AsciiSceneKind.NeuralNet => "Нейросеть",
        AsciiSceneKind.Donut => "Донат",
        AsciiSceneKind.TorusKnot => "Тор-узел",
        AsciiSceneKind.DnaHelix => "ДНК",
        AsciiSceneKind.Tesseract => "Тессеракт",
        AsciiSceneKind.Starfield => "Звёздное поле",
        AsciiSceneKind.Galaxy => "Галактика",
        AsciiSceneKind.Eclipse => "Затмение",
        AsciiSceneKind.Earth => "Земля",
        AsciiSceneKind.Plasma => "Плазма",
        AsciiSceneKind.Mandelbrot => "Мандельброт",
        AsciiSceneKind.JuliaSet => "Жюлиа",
        AsciiSceneKind.Voronoi => "Вороной",
        AsciiSceneKind.Sierpinski => "Серпинский",
        AsciiSceneKind.WaveInterference => "Интерференция",
        AsciiSceneKind.Chladni => "Хладни",
        AsciiSceneKind.Tunnel => "Туннель",
        AsciiSceneKind.Rotozoomer => "РотоZoomer",
        AsciiSceneKind.Aurora => "Аврора",
        AsciiSceneKind.Rain => "Дождь",
        AsciiSceneKind.Fireflies => "Светлячки",
        AsciiSceneKind.Jellyfish => "Медуза",
        AsciiSceneKind.Butterfly => "Бабочка",
        AsciiSceneKind.MatrixRain => "Матрица",
        AsciiSceneKind.Synthwave => "Синтвейв",
        AsciiSceneKind.DoomFire => "Doom fire",
        AsciiSceneKind.Snowfall => "Снег",
        _ => "Сцена",
    };

    /// <summary>
    /// Сетка глифов для буфера: ячейка 8×12, поэтому всё, что не влезло
    /// целиком, отбрасывается. Вызывающий берёт отсюда cols/rows.
    /// </summary>
    public static (int Cols, int Rows) GridFor(int width, int height)
    {
        if (width <= 0 || height <= 0) return (0, 0);
        int cols = Math.Clamp(width / MaskW, 1, 512);
        int rows = Math.Clamp(height / MaskH, 1, 300);
        return (cols, rows);
    }

    /// <summary>
    /// Собирает кадр сцены в переданный BGRA-буфер.
    ///
    /// bpm/pulse/spectrum — от RhythmClock и AudioSpectrum (агент A), но движок
    /// их не импортирует: вызывающий просто передаёт числа. pulse 0..1 —
    /// акцент на удар, bpm 0 — ритм неизвестен (сцена сама выберет темп).
    /// gazeX/gazeY — направление взгляда для «существ» (-1..1).
    /// glitch — короткий сбой: сцена получает RGB-развал строк и шум.
    /// </summary>
    public void Render(
        int[] pixels, int width, int height,
        int cols, int rows,
        double time, float bpm, float pulse, float[]? spectrum,
        double gazeX, double gazeY, bool glitch)
    {
        if (pixels is null || width <= 0 || height <= 0) return;
        if ((long)width * height > pixels.Length) return;
        if (cols <= 0 || rows <= 0) return;

        EnsureGrid(cols, rows);
        BindPixels(pixels, width, height);
        Array.Clear(pixels, 0, pixels.Length);
        ClearGrid();

        double dt = double.IsNaN(_lastT) ? 0 : Math.Clamp(time - _lastT, 0, 0.25);
        _lastT = time;
        var f = new Frame(cols, rows, time, dt, pulse, spectrum, gazeX, gazeY, bpm);

        switch (Scene)
        {
            case AsciiSceneKind.ChthonicSorrow: SceneChthonicSorrow(in f); break;
            case AsciiSceneKind.DeterministicSadness: SceneDeterministicSadness(in f); break;
            case AsciiSceneKind.AshenSun: SceneAshenSun(in f); break;
            case AsciiSceneKind.Drowned: SceneDrowned(in f); break;
            case AsciiSceneKind.Wilt: SceneWilt(in f); break;
            case AsciiSceneKind.FuneralRain: SceneFuneralRain(in f); break;
            case AsciiSceneKind.Entropy: SceneEntropy(in f); break;
            case AsciiSceneKind.LonelyWindow: SceneLonelyWindow(in f); break;
            case AsciiSceneKind.WillowRiver: SceneWillowRiver(in f); break;
            case AsciiSceneKind.BeautifulSorrow: SceneBeautifulSorrow(in f); break;
            case AsciiSceneKind.ChildhoodGrievance: SceneChildhoodGrievance(in f); break;
            case AsciiSceneKind.SecularMelancholy: SceneSecularMelancholy(in f); break;
            case AsciiSceneKind.DiscoElysium: SceneDiscoElysium(in f); break;
            case AsciiSceneKind.SeaWorried: SceneSeaWorried(in f); break;
            case AsciiSceneKind.TheEye: SceneTheEye(in f); break;
            case AsciiSceneKind.HundredWings: SceneHundredWings(in f); break;
            case AsciiSceneKind.FlowersOnSkulls: SceneFlowersOnSkulls(in f); break;
            case AsciiSceneKind.HellEmpty: SceneHellEmpty(in f); break;
            case AsciiSceneKind.DelnadrisBye: SceneDelnadrisBye(in f); break;
            case AsciiSceneKind.DanceCrescent: SceneDanceCrescent(in f); break;
            case AsciiSceneKind.WitchHammer: SceneWitchHammer(in f); break;
            case AsciiSceneKind.Valkyrie: SceneValkyrie(in f); break;
            case AsciiSceneKind.FavoriteCellar: SceneFavoriteCellar(in f); break;
            case AsciiSceneKind.QuietSnow: SceneQuietSnow(in f); break;
            case AsciiSceneKind.StillWater: SceneStillWater(in f); break;
            case AsciiSceneKind.SlowBreath: SceneSlowBreath(in f); break;
            case AsciiSceneKind.Candlelight: SceneCandlelight(in f); break;
            case AsciiSceneKind.DawnMist: SceneDawnMist(in f); break;
            case AsciiSceneKind.GardenAfterRain: SceneGardenAfterRain(in f); break;
            case AsciiSceneKind.Koi: SceneKoi(in f); break;
            case AsciiSceneKind.BlackHole: SceneBlackHole(in f); break;
            case AsciiSceneKind.GlitchFace: SceneGlitchFace(in f); break;
            case AsciiSceneKind.CrimsonEye: SceneCrimsonEye(in f); break;
            case AsciiSceneKind.NeonSpider: SceneNeonSpider(in f); break;
            case AsciiSceneKind.NeuralNet: SceneNeuralNet(in f); break;
            case AsciiSceneKind.Donut: SceneDonut(in f); break;
            case AsciiSceneKind.TorusKnot: SceneTorusKnot(in f); break;
            case AsciiSceneKind.DnaHelix: SceneDnaHelix(in f); break;
            case AsciiSceneKind.Tesseract: SceneTesseract(in f); break;
            case AsciiSceneKind.Starfield: SceneStarfield(in f); break;
            case AsciiSceneKind.Galaxy: SceneGalaxy(in f); break;
            case AsciiSceneKind.Eclipse: SceneEclipse(in f); break;
            case AsciiSceneKind.Earth: SceneEarth(in f); break;
            case AsciiSceneKind.Plasma: ScenePlasma(in f); break;
            case AsciiSceneKind.Mandelbrot: SceneMandelbrot(in f); break;
            case AsciiSceneKind.JuliaSet: SceneJuliaSet(in f); break;
            case AsciiSceneKind.Voronoi: SceneVoronoi(in f); break;
            case AsciiSceneKind.Sierpinski: SceneSierpinski(in f); break;
            case AsciiSceneKind.WaveInterference: SceneWaveInterference(in f); break;
            case AsciiSceneKind.Chladni: SceneChladni(in f); break;
            case AsciiSceneKind.Tunnel: SceneTunnel(in f); break;
            case AsciiSceneKind.Rotozoomer: SceneRotozoomer(in f); break;
            case AsciiSceneKind.Aurora: SceneAurora(in f); break;
            case AsciiSceneKind.Rain: SceneRain(in f); break;
            case AsciiSceneKind.Fireflies: SceneFireflies(in f); break;
            case AsciiSceneKind.Jellyfish: SceneJellyfish(in f); break;
            case AsciiSceneKind.Butterfly: SceneButterfly(in f); break;
            case AsciiSceneKind.MatrixRain: SceneMatrixRain(in f); break;
            case AsciiSceneKind.Synthwave: SceneSynthwave(in f); break;
            case AsciiSceneKind.DoomFire: SceneDoomFire(in f); break;
            case AsciiSceneKind.Snowfall: SceneSnowfall(in f); break;
            default: SceneDonut(in f); break;
        }

        if (glitch) ApplyGlitch(in f);
        FlushPalette(in f, PaletteFor(Scene));
    }

    // =====================================================================
    //  Кадр
    // =====================================================================

    private readonly struct Frame
    {
        public readonly int Cols;
        public readonly int Rows;
        public readonly double T;
        public readonly double Dt;
        public readonly float Pulse;
        public readonly float[]? Spectrum;
        public readonly double GazeX;
        public readonly double GazeY;
        public readonly double Energy;
        public readonly float Bpm;

        public Frame(int cols, int rows, double t, double dt, float pulse,
            float[]? spectrum, double gazeX, double gazeY, float bpm)
        {
            Cols = cols;
            Rows = rows;
            T = t;
            Dt = dt;
            Pulse = pulse < 0 ? 0 : pulse > 1 ? 1 : pulse;
            Spectrum = spectrum;
            GazeX = gazeX;
            GazeY = gazeY;
            Bpm = bpm;

            float e = 0;
            if (spectrum is { Length: > 0 })
            {
                int n = Math.Min(spectrum.Length, 16);
                for (int i = 0; i < n; i++) e += spectrum[i];
                e /= n;
            }
            else e = 0.4f;
            Energy = e < 0 ? 0 : e > 1 ? 1 : e;
        }

        public double Cx => (Cols - 1) * 0.5;
        public double Cy => (Rows - 1) * 0.5;
    }

    // =====================================================================
    //  Сетка и запись глифов
    // =====================================================================

    private void EnsureGrid(int cols, int rows)
    {
        if (cols == _cols && rows == _rows) return;
        _cols = cols;
        _rows = rows;
        int n = cols * rows;
        if (_glyphs.Length != n) _glyphs = new char[n];
        if (_level.Length != n) _level = new float[n];
        if (_depth.Length != n) _depth = new float[n];
        if (_scratch.Length != n) _scratch = new float[n];
        if (_rowChars.Length < cols) _rowChars = new char[cols];
        if (_rowLevel.Length < cols) _rowLevel = new float[cols];
        InvalidateCaches();
    }

    private void InvalidateCaches()
    {
        _cacheCols = 0;
        _cacheRows = 0;
        _sierpRank = null;
        _sierpMarks = null;
        _chladniMarks = null;
        _eclipseCorona = null;
        _eclipseRing = null;
        _eclipseAngle = null;
        _eclipseStars = null;
        _sierpFirst = null;
        _sierpCycle = int.MinValue;
        _tunU = null;
        _tunV = null;
        _tunZ = null;
        _tunL = null;
        _tunW = 0;
        _tunH = 0;
    }

    private void ClearGrid()
    {
        Array.Fill(_glyphs, ' ');
        Array.Fill(_level, 0f);
    }

    private void ClearGridWithDepth()
    {
        ClearGrid();
        Array.Fill(_depth, float.NegativeInfinity);
    }

    /// <summary>Ставит глиф в клетку. level — яркость 0..1 для палитры сцены.</summary>
    private void Put(int col, int row, char glyph, double level)
    {
        if ((uint)col >= (uint)_cols || (uint)row >= (uint)_rows) return;
        int i = row * _cols + col;
        _glyphs[i] = glyph;
        _level[i] = level < 0 ? 0f : level > 1 ? 1f : (float)level;
    }

    /// <summary>Ставит глиф, только если клетка пуста (стены, горы, облака).</summary>
    private void PutIfEmpty(int col, int row, char glyph, double level)
    {
        if ((uint)col >= (uint)_cols || (uint)row >= (uint)_rows) return;
        int i = row * _cols + col;
        if (_glyphs[i] != ' ') return;
        _glyphs[i] = glyph;
        _level[i] = level < 0 ? 0f : level > 1 ? 1f : (float)level;
    }

    /// <summary>Запись с z-буфером: ближе — значит видно (3D-сцены).</summary>
    private void PutDepth(int col, int row, char glyph, double level, double z)
    {
        if ((uint)col >= (uint)_cols || (uint)row >= (uint)_rows) return;
        int i = row * _cols + col;
        if (z <= _depth[i]) return;
        _depth[i] = (float)z;
        _glyphs[i] = glyph;
        _level[i] = level < 0 ? 0f : level > 1 ? 1f : (float)level;
    }

    /// <summary>
    /// Отрезок по клеткам с глифом по направлению шага. Используется там, где
    /// исходник рисует «линию» вручную (рёбра тессеракта, ветки, травинки).
    /// </summary>
    private void StrokeLine(double x0, double y0, double x1, double y1, double level, bool onlyEmpty = false)
    {
        double dx = x1 - x0, dy = y1 - y0;
        int steps = (int)Math.Ceiling(Math.Max(Math.Abs(dx), Math.Abs(dy)) * 1.6);
        if (steps < 1)
        {
            char g0 = '.';
            if (onlyEmpty) PutIfEmpty((int)Math.Round(x0), (int)Math.Round(y0), g0, level);
            else Put((int)Math.Round(x0), (int)Math.Round(y0), g0, level);
            return;
        }
        int px = (int)Math.Round(x0), py = (int)Math.Round(y0);
        for (int s = 0; s <= steps; s++)
        {
            double q = s / (double)steps;
            int cx = (int)Math.Round(x0 + dx * q);
            int cy = (int)Math.Round(y0 + dy * q);
            int ddx = cx - px, ddy = cy - py;
            char g = Math.Abs(ddx) == 0 ? '|' : Math.Abs(ddy) == 0 ? '-' : ddx * ddy > 0 ? '\\' : '/';
            if (onlyEmpty) PutIfEmpty(cx, cy, g, level);
            else Put(cx, cy, g, level);
            px = cx;
            py = cy;
        }
    }

    // =====================================================================
    //  Палитры и вывод в пиксели
    // =====================================================================

    private static int Rgb(int r, int g, int b)
    {
        r = r < 0 ? 0 : r > 255 ? 255 : r;
        g = g < 0 ? 0 : g > 255 ? 255 : g;
        b = b < 0 ? 0 : b > 255 ? 255 : b;
        return unchecked((int)0xFF000000) | (r << 16) | (g << 8) | b;
    }

    /// <summary>Ступенчатая палитра из N цветов: уровень 0..1 выбирает индекс.</summary>
    private static int[] Expand(int n, params (int R, int G, int B)[] stops)
    {
        var ramp = new int[n];
        for (int i = 0; i < n; i++)
        {
            double pos = i * (stops.Length - 1) / (double)Math.Max(1, n - 1);
            int a = (int)pos;
            if (a > stops.Length - 2) a = stops.Length - 2;
            if (a < 0) a = 0;
            double k = pos - a;
            var s0 = stops[a];
            var s1 = stops[Math.Min(stops.Length - 1, a + 1)];
            ramp[i] = Rgb((int)(s0.R + (s1.R - s0.R) * k), (int)(s0.G + (s1.G - s0.G) * k), (int)(s0.B + (s1.B - s0.B) * k));
        }
        return ramp;
    }

    // Цветовые семейства: тёмный фон → акцент → почти белый блик.
    private static readonly int[] Crimson = Expand(64, (16, 3, 5), (74, 10, 14), (146, 26, 30), (206, 52, 44), (246, 110, 86), (255, 200, 172));
    private static readonly int[] Brass = Expand(64, (24, 17, 6), (86, 58, 20), (164, 112, 40), (222, 170, 74), (255, 220, 140), (255, 250, 224));
    private static readonly int[] Ocean = Expand(64, (4, 10, 26), (10, 40, 80), (18, 86, 140), (40, 150, 190), (110, 214, 226), (220, 250, 255));
    private static readonly int[] IceBlue = Expand(64, (8, 14, 30), (26, 60, 110), (70, 130, 190), (140, 200, 240), (210, 240, 255), (250, 255, 255));
    private static readonly int[] MatrixGreen = Expand(64, (2, 8, 4), (8, 40, 16), (16, 90, 34), (40, 160, 60), (130, 240, 130), (230, 255, 230));
    private static readonly int[] Violet = Expand(64, (10, 4, 24), (38, 14, 70), (84, 32, 140), (140, 64, 200), (200, 130, 240), (250, 220, 255));
    private static readonly int[] Teal = Expand(64, (2, 12, 16), (6, 48, 60), (12, 100, 118), (30, 170, 180), (110, 235, 230), (235, 255, 250));
    private static readonly int[] Rose = Expand(64, (20, 4, 14), (80, 16, 40), (160, 44, 80), (228, 90, 120), (255, 160, 170), (255, 230, 225));
    private static readonly int[] Jade = Expand(64, (4, 14, 10), (12, 50, 30), (24, 100, 60), (60, 170, 100), (150, 230, 170), (235, 255, 230));
    private static readonly int[] Nebula = Expand(64, (8, 8, 22), (40, 24, 70), (96, 44, 130), (160, 70, 160), (210, 120, 160), (255, 210, 220));
    private static readonly int[] Solar = Expand(64, (18, 6, 10), (80, 20, 20), (170, 70, 24), (240, 150, 50), (255, 225, 150), (255, 255, 245));
    private static readonly int[] AuroraPal = Expand(64, (4, 10, 16), (8, 60, 52), (24, 170, 130), (80, 225, 200), (130, 180, 240), (210, 160, 255));
    private static readonly int[] Synth = Expand(64, (10, 4, 24), (60, 12, 80), (150, 30, 130), (240, 70, 120), (255, 150, 120), (255, 240, 200));
    private static readonly int[] Ember = Expand(64, (10, 3, 2), (80, 14, 4), (170, 44, 8), (240, 110, 16), (255, 190, 60), (255, 248, 200));
    private static readonly int[] Jelly = Expand(64, (8, 16, 30), (30, 80, 120), (70, 150, 180), (180, 120, 190), (240, 160, 210), (255, 235, 245));
    private static readonly int[] Wing = Expand(64, (18, 10, 6), (70, 50, 30), (140, 100, 60), (210, 170, 110), (250, 220, 180), (255, 250, 235));
    private static readonly int[] Moon = Expand(64, (14, 18, 26), (40, 50, 66), (80, 92, 112), (140, 150, 170), (210, 215, 225), (250, 250, 255));

    // Меланхолия: холодные, приглушённые, но читаемые семейства.
    private static readonly int[] ChthonicPal = Expand(64, (10, 7, 16), (26, 16, 40), (55, 80, 107), (95, 115, 142), (145, 168, 192), (210, 228, 244));
    private static readonly int[] MechanicalPal = Expand(64, (14, 16, 19), (42, 46, 54), (113, 128, 143), (160, 174, 186), (205, 214, 224), (245, 249, 252));
    private static readonly int[] AshenPal = Expand(64, (16, 15, 14), (50, 47, 44), (105, 100, 95), (150, 145, 138), (200, 194, 185), (240, 235, 226));
    private static readonly int[] DrownedPal = Expand(64, (4, 10, 14), (10, 34, 42), (22, 72, 86), (55, 130, 138), (130, 195, 192), (220, 245, 238));
    private static readonly int[] WiltPal = Expand(64, (14, 7, 9), (48, 14, 20), (96, 26, 30), (150, 70, 60), (195, 155, 145), (230, 212, 200));
    private static readonly int[] FuneralPal = Expand(64, (10, 11, 12), (34, 38, 41), (78, 84, 88), (135, 143, 148), (190, 197, 202), (238, 241, 244));
    private static readonly int[] EntropyPal = Expand(64, (9, 10, 15), (28, 32, 44), (62, 72, 96), (120, 136, 170), (180, 196, 220), (245, 250, 255));
    private static readonly int[] WindowPal = Expand(64, (10, 9, 8), (30, 28, 26), (70, 66, 60), (125, 120, 112), (185, 182, 175), (235, 234, 228));

    // Элегантная грусть: серебро, слоновая кость, бордо, приглушённое золото и пыльно-синий.
    private static readonly int[] WillowPal = Expand(64, (8, 16, 18), (26, 44, 46), (58, 88, 88), (108, 140, 138), (168, 196, 192), (228, 242, 238));
    private static readonly int[] BeautyPal = Expand(64, (16, 6, 9), (52, 14, 22), (104, 28, 38), (168, 112, 96), (218, 198, 174), (248, 242, 230));
    private static readonly int[] ChildPal = Expand(64, (28, 20, 14), (68, 48, 30), (118, 84, 50), (168, 130, 86), (208, 180, 142), (242, 228, 204));
    private static readonly int[] SecularPal = Expand(64, (16, 18, 28), (42, 46, 66), (88, 82, 84), (146, 124, 88), (200, 182, 138), (238, 228, 204));

    // Музыкальные референсы Пиро: ровно пять hex на трек, по TRACKS.md.
    // Ramp идёт от материи-фона к акценту и блику; отдельных цветов нет,
    // поэтому сцена не «съезжает» с палитры песни.
    private static readonly int[] DiscoPal = Expand(64, (8, 7, 13), (58, 58, 74), (138, 43, 226), (255, 46, 99), (255, 201, 60));
    private static readonly int[] SeaWorriedPal = Expand(64, (4, 18, 31), (11, 61, 92), (46, 196, 182), (244, 162, 97), (234, 244, 244));
    private static readonly int[] TheEyePal = Expand(64, (5, 6, 10), (179, 0, 27), (255, 107, 0), (154, 157, 166), (255, 210, 63));
    private static readonly int[] HundredWingsPal = Expand(64, (10, 15, 26), (76, 110, 245), (169, 199, 255), (201, 162, 39), (232, 236, 239));
    private static readonly int[] SkullPal = Expand(64, (23, 18, 14), (107, 142, 35), (181, 101, 29), (217, 199, 167), (242, 232, 213));
    private static readonly int[] HellPal = Expand(64, (13, 7, 10), (122, 14, 30), (230, 57, 70), (201, 162, 39), (241, 233, 218));
    private static readonly int[] ByePal = Expand(64, (11, 20, 16), (46, 83, 57), (127, 176, 105), (201, 162, 39), (230, 213, 184));
    private static readonly int[] CrescentPal = Expand(64, (13, 10, 26), (106, 76, 147), (247, 37, 133), (184, 192, 255), (255, 214, 224));
    private static readonly int[] WitchPal = Expand(64, (18, 13, 8), (92, 26, 27), (166, 58, 80), (217, 176, 140), (232, 225, 213));
    private static readonly int[] ValkPal = Expand(64, (11, 11, 11), (127, 29, 29), (192, 192, 192), (212, 175, 55), (245, 245, 245));
    private static readonly int[] CellarPal = Expand(64, (20, 16, 12), (62, 44, 28), (107, 79, 58), (140, 154, 107), (199, 178, 153));

    // Умиротворение: пастельные, тихие семейства.
    private static readonly int[] QuietSnowPal = Expand(64, (20, 26, 33), (58, 72, 84), (112, 133, 148), (169, 184, 195), (205, 216, 224), (240, 246, 250));
    private static readonly int[] StillWaterPal = Expand(64, (16, 28, 32), (44, 68, 70), (90, 122, 128), (143, 166, 178), (190, 210, 212), (230, 244, 240));
    private static readonly int[] SlowBreathPal = Expand(64, (30, 24, 20), (76, 62, 50), (128, 106, 86), (176, 152, 126), (218, 203, 187), (246, 240, 232));
    private static readonly int[] CandlePal = Expand(64, (22, 16, 12), (62, 44, 28), (118, 82, 48), (176, 128, 74), (220, 174, 114), (245, 226, 194));
    private static readonly int[] DawnPal = Expand(64, (36, 36, 44), (74, 74, 84), (122, 120, 128), (168, 158, 160), (202, 187, 184), (232, 222, 218));
    private static readonly int[] GardenPal = Expand(64, (22, 28, 26), (58, 70, 62), (100, 118, 104), (143, 166, 146), (188, 204, 188), (226, 236, 222));

    // Атмосферные: золото, огонь, глитч, кровь, неон, сеть.
    private static readonly int[] KoiGold = Expand(64, (5, 3, 12), (20, 10, 4), (80, 38, 8), (160, 78, 16), (255, 122, 26), (255, 200, 120), (255, 245, 215));
    private static readonly int[] HoleOrange = Expand(64, (3, 2, 2), (30, 8, 2), (90, 24, 2), (200, 80, 0), (255, 150, 50), (255, 224, 176), (255, 252, 240));
    private static readonly int[] GlitchViolet = Expand(64, (22, 0, 32), (60, 4, 70), (150, 10, 60), (255, 42, 26), (255, 120, 90), (255, 235, 225));
    private static readonly int[] EyeCrimson = Expand(64, (10, 1, 3), (60, 4, 8), (150, 8, 16), (215, 25, 32), (255, 80, 70), (255, 200, 185));
    private static readonly int[] SpiderRed = Expand(64, (7, 2, 2), (40, 0, 4), (120, 6, 10), (255, 59, 48), (255, 155, 145), (255, 215, 200), (255, 248, 242));
    private static readonly int[] NeuralBlue = Expand(64, (3, 7, 14), (10, 30, 60), (43, 107, 255), (127, 215, 255), (215, 245, 255), (255, 255, 255));

    private static int[] PaletteFor(AsciiSceneKind kind) => kind switch
    {
        AsciiSceneKind.ChthonicSorrow => ChthonicPal,
        AsciiSceneKind.DeterministicSadness => MechanicalPal,
        AsciiSceneKind.AshenSun => AshenPal,
        AsciiSceneKind.Drowned => DrownedPal,
        AsciiSceneKind.Wilt => WiltPal,
        AsciiSceneKind.FuneralRain => FuneralPal,
        AsciiSceneKind.Entropy => EntropyPal,
        AsciiSceneKind.LonelyWindow => WindowPal,
        AsciiSceneKind.WillowRiver => WillowPal,
        AsciiSceneKind.BeautifulSorrow => BeautyPal,
        AsciiSceneKind.ChildhoodGrievance => ChildPal,
        AsciiSceneKind.SecularMelancholy => SecularPal,
        AsciiSceneKind.DiscoElysium => DiscoPal,
        AsciiSceneKind.SeaWorried => SeaWorriedPal,
        AsciiSceneKind.TheEye => TheEyePal,
        AsciiSceneKind.HundredWings => HundredWingsPal,
        AsciiSceneKind.FlowersOnSkulls => SkullPal,
        AsciiSceneKind.HellEmpty => HellPal,
        AsciiSceneKind.DelnadrisBye => ByePal,
        AsciiSceneKind.DanceCrescent => CrescentPal,
        AsciiSceneKind.WitchHammer => WitchPal,
        AsciiSceneKind.Valkyrie => ValkPal,
        AsciiSceneKind.FavoriteCellar => CellarPal,
        AsciiSceneKind.QuietSnow => QuietSnowPal,
        AsciiSceneKind.StillWater => StillWaterPal,
        AsciiSceneKind.SlowBreath => SlowBreathPal,
        AsciiSceneKind.Candlelight => CandlePal,
        AsciiSceneKind.DawnMist => DawnPal,
        AsciiSceneKind.GardenAfterRain => GardenPal,
        AsciiSceneKind.Koi => KoiGold,
        AsciiSceneKind.BlackHole => HoleOrange,
        AsciiSceneKind.GlitchFace => GlitchViolet,
        AsciiSceneKind.CrimsonEye => EyeCrimson,
        AsciiSceneKind.NeonSpider => SpiderRed,
        AsciiSceneKind.NeuralNet => NeuralBlue,
        AsciiSceneKind.Donut => Brass,
        AsciiSceneKind.TorusKnot => Crimson,
        AsciiSceneKind.DnaHelix => Ocean,
        AsciiSceneKind.Tesseract => IceBlue,
        AsciiSceneKind.Starfield => Moon,
        AsciiSceneKind.Galaxy => Nebula,
        AsciiSceneKind.Eclipse => Solar,
        AsciiSceneKind.Earth => Ocean,
        AsciiSceneKind.Plasma => Nebula,
        AsciiSceneKind.Mandelbrot => Ember,
        AsciiSceneKind.JuliaSet => Teal,
        AsciiSceneKind.Voronoi => Jade,
        AsciiSceneKind.Sierpinski => Rose,
        AsciiSceneKind.WaveInterference => Ocean,
        AsciiSceneKind.Chladni => Brass,
        AsciiSceneKind.Tunnel => Violet,
        AsciiSceneKind.Rotozoomer => Brass,
        AsciiSceneKind.Aurora => AuroraPal,
        AsciiSceneKind.Rain => Ocean,
        AsciiSceneKind.Fireflies => MatrixGreen,
        AsciiSceneKind.Jellyfish => Jelly,
        AsciiSceneKind.Butterfly => Wing,
        AsciiSceneKind.MatrixRain => MatrixGreen,
        AsciiSceneKind.Synthwave => Synth,
        AsciiSceneKind.DoomFire => Ember,
        AsciiSceneKind.Snowfall => IceBlue,
        _ => Crimson,
    };

    /// <summary>Раскладывает сетку глифов в BGRA-пиксели через маски.</summary>
    private void FlushPalette(in Frame f, int[] palette)
    {
        for (int row = 0; row < _rows; row++)
        {
            int rowBase = row * _cols;
            for (int col = 0; col < _cols; col++)
            {
                char g = _glyphs[rowBase + col];
                if (g == ' ') continue;
                int pi = (int)(_level[rowBase + col] * (palette.Length - 1) + 0.5f);
                if (pi < 0) pi = 0;
                else if (pi >= palette.Length) pi = palette.Length - 1;
                BlitGlyph(col, row, g, palette[pi]);
            }
        }
    }

    private void BlitGlyph(int col, int row, char glyph, int argb)
    {
        int baseX = col * MaskW;
        int baseY = row * MaskH;
        if (!GlyphMasks.TryGetValue(glyph, out var mask))
        {
            mask = BuildMask(glyph);
            GlyphMasks[glyph] = mask;
        }

        for (int y = 0; y < MaskH; y++)
        {
            int dy = baseY + y;
            if ((uint)dy >= (uint)_pixelH) continue;
            int dest = dy * _pixelW + baseX;
            int mrow = y * MaskW;
            for (int x = 0; x < MaskW; x++)
            {
                if (mask[mrow + x] == 0) continue;
                int dx = baseX + x;
                if ((uint)dx >= (uint)_pixelW) continue;
                _pixelBuf![dest + x] = argb;
            }
        }
    }

    private int _pixelW;
    private int _pixelH;
    private int[]? _pixelBuf;

    private void BindPixels(int[] pixels, int width, int height)
    {
        _pixelBuf = pixels;
        _pixelW = width;
        _pixelH = height;
    }

    /// <summary>Строит битовую маску глифа: Cascadia Mono, как в FamiliarEyeRenderer.</summary>
    private static byte[] BuildMask(char glyph)
    {
        var mask = new byte[MaskW * MaskH];
        try
        {
            var text = new FormattedText(
                glyph.ToString(),
                CultureInfo.InvariantCulture,
                FlowDirection.LeftToRight,
                new Typeface(new FontFamily("Cascadia Mono"), FontStyles.Normal, FontWeights.Normal, FontStretches.Normal),
                26,
                Brushes.White,
                1.0);

            int pw = Math.Max(2, (int)Math.Ceiling(text.Width));
            int ph = Math.Max(2, (int)Math.Ceiling(text.Height));
            var visual = new DrawingVisual();
            using (var dc = visual.RenderOpen())
                dc.DrawText(text, new Point(0, 0));

            var bitmap = new RenderTargetBitmap(pw, ph, 96, 96, PixelFormats.Pbgra32);
            bitmap.Render(visual);
            var src = new byte[pw * ph * 4];
            bitmap.CopyPixels(src, pw * 4, 0);

            for (int y = 0; y < MaskH; y++)
            {
                int sy = Math.Min(ph - 1, y * ph / MaskH);
                for (int x = 0; x < MaskW; x++)
                {
                    int sx = Math.Min(pw - 1, x * pw / MaskW);
                    mask[y * MaskW + x] = src[(sy * pw + sx) * 4 + 3] > 40 ? (byte)1 : (byte)0;
                }
            }
        }
        catch { }
        return mask;
    }

    // =====================================================================
    //  Глитч: сдвиг строк и RGB-шум поверх готовой сцены
    // =====================================================================

    private void ApplyGlitch(in Frame f)
    {
        int seed = (int)(f.T * 19.0);
        int rows = (int)_rows;
        int cols = (int)_cols;

        for (int k = 0; k < 2 && rows > 2; k++)
        {
            int row = 1 + Hash(seed, k, 11) % (rows - 2);
            int shift = 1 + Hash(seed, k, 17) % 3;
            int srcRow = Math.Clamp(row + (k == 0 ? -1 : 1), 0, rows - 1);
            int srcBase = srcRow * cols;
            int dstBase = row * cols;
            Array.Copy(_glyphs, srcBase, _rowChars, 0, cols);
            Array.Copy(_level, srcBase, _rowLevel, 0, cols);
            for (int c = 0; c < cols; c++)
            {
                char g = _rowChars[(c + shift) % cols];
                float lv = _rowLevel[(c + shift) % cols];
                if (g == ' ') continue;
                _glyphs[dstBase + c] = g;
                _level[dstBase + c] = Math.Min(1f, lv + 0.35f);
            }
        }

        int noise = Math.Max(10, cols * rows / 26);
        const string GlitchChars = ".:;*+#%@<>/\\|";
        for (int i = 0; i < noise; i++)
        {
            int col = Hash(seed, i, 23) % cols;
            int row = Hash(seed, i, 29) % rows;
            int pick = Hash(seed, i, 31);
            char g = GlitchChars[pick % GlitchChars.Length];
            _glyphs[row * cols + col] = g;
            _level[row * cols + col] = 0.75f + (pick % 25) * 0.01f;
        }
    }

    // =====================================================================
    //  Мелкая математика, общая для сцен
    // =====================================================================

    private static double Clamp01(double v) => v < 0 ? 0 : v > 1 ? 1 : v;
    private static double Frac(double v) => v - Math.Floor(v);
    private static double Ease(double t) => t * t * (3 - 2 * t);
    private static int Hash(int x, int y, int seed)
    {
        unchecked
        {
            int h = x * 374761393 + y * 668265263 + seed * 69069;
            h = (h ^ (h >> 13)) * 1274126177;
            return (h ^ (h >> 16)) & 0x7FFFFFFF;
        }
    }

    private static double Hash01(int x, int y, int seed) => Hash(x, y, seed) / 2147483647.0;

    /// <summary>Дешёвый value-noise с гладкой интерполяцией (для тумана, огня, авроры).</summary>
    private static double Noise(double x, double y, int seed)
    {
        int xi = (int)Math.Floor(x);
        int yi = (int)Math.Floor(y);
        double xf = x - xi, yf = y - yi;
        double u = xf * xf * (3 - 2 * xf);
        double v = yf * yf * (3 - 2 * yf);
        double a = Hash01(xi, yi, seed);
        double b = Hash01(xi + 1, yi, seed);
        double c = Hash01(xi, yi + 1, seed);
        double d = Hash01(xi + 1, yi + 1, seed);
        return a + (b - a) * u + (c - a) * v + (a - b - c + d) * u * v;
    }

    /// <summary>Индекс в строку-рампу по яркости (общая лестница для многих сцен).</summary>
    private static char RampGlyph(string ramp, double v)
    {
        int i = (int)(Clamp01(v) * (ramp.Length - 1) + 0.5);
        if (i < 0) i = 0;
        else if (i >= ramp.Length) i = ramp.Length - 1;
        return ramp[i];
    }

    /// <summary>Спектр: полосы приходят от AudioSpectrum; если его нет — синус.</summary>
    private static double Band(in Frame f, double pos)
    {
        var sp = f.Spectrum;
        if (sp is null || sp.Length == 0)
            return 0.45 + 0.3 * Math.Sin(f.T * 1.7 + pos * 12.0);
        int i = (int)(Clamp01(pos) * (sp.Length - 1));
        float v = sp[i];
        return v < 0 ? 0 : v > 1 ? 1 : v;
    }

    // =====================================================================
    //  Общие помощники атмосферных сцен (свечение, фон, виньетка, глифы
    //  по координатам и пунктирные нити). Всё детерминировано и без
    //  аллокаций на кадр.
    // =====================================================================

    /// <summary>Поставить глиф по «дробным» координатам клетки.</summary>
    private void PutAt(double col, double row, char glyph, double level)
        => Put((int)Math.Floor(col), (int)Math.Floor(row), glyph, level);

    private void PutAtIfEmpty(double col, double row, char glyph, double level)
        => PutIfEmpty((int)Math.Floor(col), (int)Math.Floor(row), glyph, level);

    /// <summary>
    /// Мягкое свечение: яркие клетки подкрашивают соседей затухающими
    /// глифами. Несколько проходов дают ореол вокруг огней и фигур.
    /// </summary>
    private void GlowPass(double radius, double gain)
    {
        int n = _cols * _rows;
        if (n <= 0 || _scratch.Length < n) return;
        Array.Copy(_level, _scratch, n);
        int rad = Math.Max(1, (int)Math.Round(radius));
        int r2max = rad * rad;
        for (int r = 0; r < _rows; r++)
        {
            int rowBase = r * _cols;
            for (int c = 0; c < _cols; c++)
            {
                double src = _scratch[rowBase + c];
                if (src < 0.45) continue;
                for (int dy = -rad; dy <= rad; dy++)
                {
                    int rr = r + dy;
                    if ((uint)rr >= (uint)_rows) continue;
                    int ddy = dy * dy;
                    int rrBase = rr * _cols;
                    for (int dx = -rad; dx <= rad; dx++)
                    {
                        int cc = c + dx;
                        if ((uint)cc >= (uint)_cols) continue;
                        int d2 = dx * dx + ddy;
                        if (d2 == 0 || d2 > r2max) continue;
                        double w = src * gain / (1 + d2 * 0.65);
                        if (w < 0.07) continue;
                        int i = rrBase + cc;
                        if (_level[i] >= w) continue;
                        _glyphs[i] = w > 0.42 ? ':' : '.';
                        _level[i] = (float)Math.Min(0.95, w);
                    }
                }
            }
        }
    }

    /// <summary>Тёмный атмосферный фон с еле заметным зерном (не чистый чёрный).</summary>
    private void Backdrop(in Frame f, double baseLevel, double grain, int seed)
    {
        for (int r = 0; r < _rows; r++)
        {
            int rowBase = r * _cols;
            for (int c = 0; c < _cols; c++)
            {
                int i = rowBase + c;
                if (_glyphs[i] != ' ') continue;
                double n = Noise(c * 0.21, r * 0.27 + f.T * 0.05, seed);
                _glyphs[i] = n > 0.9 ? ':' : '.';
                _level[i] = (float)(baseLevel + grain * n);
            }
        }
    }

    /// <summary>Виньетка, сканлайны и лёгкое зерно поверх готового кадра.</summary>
    private void Grade(in Frame f, double vignette, double scan, double grain)
    {
        double cx = (_cols - 1) * 0.5, cy = (_rows - 1) * 0.5;
        double nx = 1.0 / Math.Max(1.0, cx), ny = 1.0 / Math.Max(1.0, cy);
        int tick = (int)(f.T * 24);
        for (int r = 0; r < _rows; r++)
        {
            double dy = (r - cy) * ny;
            double scanRow = 1 - scan * (0.5 + 0.5 * Math.Cos(r * Math.PI));
            scanRow -= scan * 0.35 * (0.5 + 0.5 * Math.Sin(r * 0.5 - f.T * 2.7));
            if (scanRow < 0.2) scanRow = 0.2;
            int rowBase = r * _cols;
            for (int c = 0; c < _cols; c++)
            {
                int i = rowBase + c;
                if (_glyphs[i] == ' ') continue;
                double dx = (c - cx) * nx;
                double v = 1 - vignette * (dx * dx * 1.1 + dy * dy * 1.35);
                if (v < 0.10) v = 0.10;
                double g = 1 - grain * Hash01(c, r, tick + 5);
                double lv = _level[i] * v * scanRow * g;
                if (lv <= 0) lv = 0;
                else if (lv >= 1) lv = 1;
                else lv = Math.Pow(lv, 0.60);   // экспозиция: атмосфера, но не чернота
                _level[i] = (float)lv;
            }
        }
    }

    /// <summary>Пунктирный отрезок из одного глифа: нити, ветки, дорожки.</summary>
    private void DottedStroke(double x0, double y0, double x1, double y1,
        char glyph, double level, double density, int seed, bool onlyEmpty = true)
    {
        double dx = x1 - x0, dy = y1 - y0;
        int steps = (int)Math.Ceiling(Math.Max(Math.Abs(dx), Math.Abs(dy)) * 1.7);
        if (steps < 1)
        {
            if (onlyEmpty) PutAtIfEmpty(x0, y0, glyph, level);
            else PutAt(x0, y0, glyph, level);
            return;
        }
        int pc = int.MinValue, pr = int.MinValue;
        for (int s = 0; s <= steps; s++)
        {
            double q = s / (double)steps;
            int c = (int)Math.Round(x0 + dx * q);
            int r = (int)Math.Round(y0 + dy * q);
            if (c == pc && r == pr) continue;
            pc = c;
            pr = r;
            if (Hash01(c, r, seed) > density) continue;
            if (onlyEmpty) PutIfEmpty(c, r, glyph, level);
            else Put(c, r, glyph, level);
        }
    }

    /// <summary>Пунктирная «кость» с глифом по направлению шага (ноги, ветви).</summary>
    private void DottedBone(double x0, double y0, double x1, double y1,
        double level, double density, int seed)
    {
        double dx = x1 - x0, dy = y1 - y0;
        int steps = (int)Math.Ceiling(Math.Max(Math.Abs(dx), Math.Abs(dy)) * 1.7);
        char dirGlyph = Math.Abs(dx) < 0.6 ? '|' : Math.Abs(dy) < 0.6 ? '-' : dx * dy > 0 ? '\\' : '/';
        if (steps < 1)
        {
            PutAt(x0, y0, dirGlyph, level);
            return;
        }
        int pc = int.MinValue, pr = int.MinValue;
        for (int s = 0; s <= steps; s++)
        {
            double q = s / (double)steps;
            int c = (int)Math.Round(x0 + dx * q);
            int r = (int)Math.Round(y0 + dy * q);
            if (c == pc && r == pr) continue;
            pc = c;
            pr = r;
            if (Hash01(c, r, seed) > density) continue;
            Put(c, r, dirGlyph, level);
        }
    }

    // =====================================================================
    //  Донат — порт donut.ts: литой тор, вращающийся вокруг двух осей.
    //  Честный z-буфер: ближняя часть трубки перекрывает дальнюю.
    // =====================================================================

    private static readonly double[] DonutThC = RingCos(90, 0.07);
    private static readonly double[] DonutThS = RingSin(90, 0.07);
    private static readonly double[] DonutPhC = RingCos(210, 0.03);
    private static readonly double[] DonutPhS = RingSin(210, 0.03);
    private const string DonutRamp = ".,-~:;=!*#$@";

    private static double[] RingCos(int n, double step)
    {
        var a = new double[n];
        for (int i = 0; i < n; i++) a[i] = Math.Cos(i * step);
        return a;
    }

    private static double[] RingSin(int n, double step)
    {
        var a = new double[n];
        for (int i = 0; i < n; i++) a[i] = Math.Sin(i * step);
        return a;
    }

    private void SceneDonut(in Frame f)
    {
        ClearGridWithDepth();
        const double R1 = 1, R2 = 2, K2 = 6, Aspect = 0.5;
        double K1 = (f.Cols - 2) / 2.0 / ((R1 + R2) / Math.Sqrt(K2 * K2 - (R1 + R2) * (R1 + R2)));
        double m = Math.Sqrt(0.16 + 1 + 1);
        double lx = -0.4 / m, ly = 1 / m, lz = -1 / m;
        double A = 1 + f.T * 0.8, B = 1 + f.T * 0.35;
        double cA = Math.Cos(A), sA = Math.Sin(A), cB = Math.Cos(B), sB = Math.Sin(B);
        double cxo = f.Cols / 2.0, cyo = f.Rows / 2.0;

        for (int ti = 0; ti < DonutThC.Length; ti++)
        {
            double ct = DonutThC[ti], st = DonutThS[ti];
            for (int pi = 0; pi < DonutPhC.Length; pi++)
            {
                double cp = DonutPhC[pi], sp = DonutPhS[pi];
                double h = R2 + R1 * ct;
                double x = h * (cB * cp + sA * sB * sp) - R1 * st * cA * sB;
                double y = h * (sB * cp - sA * cB * sp) + R1 * st * cA * cB;
                double ooz = 1 / (K2 + cA * h * sp + R1 * st * sA);
                int col = (int)Math.Floor(cxo + K1 * ooz * x);
                int row = (int)Math.Floor(cyo - K1 * Aspect * ooz * y);
                if ((uint)col >= (uint)f.Cols || (uint)row >= (uint)f.Rows) continue;

                double nx = ct * (cB * cp + sA * sB * sp) - st * cA * sB;
                double ny = ct * (sB * cp - sA * cB * sp) + st * cA * cB;
                double nz = cA * ct * sp + st * sA;
                double light = Math.Max(0, nx * lx + ny * ly + nz * lz);
                int gi = (int)Math.Round(light * (DonutRamp.Length - 1));
                PutDepth(col, row, DonutRamp[gi], 0.2 + 0.8 * light, ooz);
            }
        }
    }

    // =====================================================================
    //  Тор-узел — порт torus-knot.ts: трилистник литой трубкой, спекуляр,
    //  z-буфер, чтобы пряди проходили друг над другом.
    // =====================================================================

    private const int TkNu = 360, TkNv = 20;
    private const double TkTUBE = 0.28, TkD = 11, TkAspect = 0.5;
    private static float[]? TkPx, TkPy, TkPz, TkNx, TkNy, TkNz;
    private static double TkMx, TkMy;
    private static bool TkReady;

    private static void BuildTorusKnot()
    {
        int n = TkNu * TkNv;
        var px = new float[n];
        var py = new float[n];
        var pz = new float[n];
        var nx = new float[n];
        var ny = new float[n];
        var nz = new float[n];
        var c = new double[3];
        var d = new double[3];

        for (int i = 0; i < TkNu; i++)
        {
            double u = i / (double)TkNu * 6.2832;
            TorusCurve(u, c);
            TorusCurve(u + 1e-3, d);
            double tx = d[0] - c[0], ty = d[1] - c[1], tz = d[2] - c[2];
            double tl = Math.Sqrt(tx * tx + ty * ty + tz * tz);
            tx /= tl; ty /= tl; tz /= tl;
            double ax = ty, ay = -tx;
            double al = Math.Sqrt(ax * ax + ay * ay);
            ax /= al; ay /= al;
            double bx = -tz * ay, by = tz * ax, bz = tx * ay - ty * ax;
            for (int j = 0; j < TkNv; j++)
            {
                double v = j / (double)TkNv * 6.2832;
                double cv = Math.Cos(v), sv = Math.Sin(v);
                int k = i * TkNv + j;
                nx[k] = (float)(ax * cv + bx * sv);
                ny[k] = (float)(ay * cv + by * sv);
                nz[k] = (float)(bz * sv);
                px[k] = (float)(c[0] + TkTUBE * nx[k]);
                py[k] = (float)(c[1] + TkTUBE * ny[k]);
                pz[k] = (float)(c[2] + TkTUBE * nz[k]);
            }
        }

        TkPx = px; TkPy = py; TkPz = pz;
        TkNx = nx; TkNy = ny; TkNz = nz;

        // Насколько картинка вырастает за один поворот — чтобы масштаб не дышал.
        double mx = 0, my = 0;
        for (double a = 0; a < 6.283; a += 0.1)
        {
            for (double T = 0.2; T <= 0.77; T += 0.07)
            {
                double cS = Math.Cos(a), sS = Math.Sin(a), cT = Math.Cos(T), sT = Math.Sin(T);
                for (int k = 0; k < n; k += 7)
                {
                    double x = cS * px[k] - sS * py[k];
                    double y = cT * (sS * px[k] + cS * py[k]) - sT * pz[k];
                    double z = sT * (sS * px[k] + cS * py[k]) + cT * pz[k];
                    mx = Math.Max(mx, Math.Abs(x) / (TkD - z));
                    my = Math.Max(my, Math.Abs(y) / (TkD - z));
                }
            }
        }
        TkMx = mx;
        TkMy = my;
        TkReady = true;
    }

    private static void TorusCurve(double u, double[] o)
    {
        double r = 2 + Math.Cos(3 * u);
        o[0] = r * Math.Cos(2 * u);
        o[1] = r * Math.Sin(2 * u);
        o[2] = -Math.Sin(3 * u);
    }

    private void SceneTorusKnot(in Frame f)
    {
        if (!TkReady) BuildTorusKnot();
        ClearGridWithDepth();
        int n = TkNu * TkNv;
        double K = Math.Min((f.Cols - 2) / 2.0 / TkMx, (f.Rows - 2) / 2.0 / TkAspect / TkMy);
        double S = f.T * 0.3;
        double T = 0.48 - 0.28 * Math.Cos(f.T * 0.35);
        double cS = Math.Cos(S), sS = Math.Sin(S), cT = Math.Cos(T), sT = Math.Sin(T);
        double r00 = cS, r01 = -sS;
        double r10 = cT * sS, r11 = cT * cS, r12 = -sT;
        double r20 = sT * sS, r21 = sT * cS, r22 = cT;

        const double Lx = -0.35, Ly = 0.45, Lz = 1;
        double lm = Math.Sqrt(Lx * Lx + Ly * Ly + Lz * Lz);
        double lx = Lx / lm, ly = Ly / lm, lz = Lz / lm;
        double hm = Math.Sqrt(lx * lx + ly * ly + (lz + 1) * (lz + 1));
        double hx = lx / hm, hy = ly / hm, hz = (lz + 1) / hm;
        const string ramp = ".:-=+*#%@";
        int maxI = ramp.Length - 1;
        var px = TkPx!; var py = TkPy!; var pz = TkPz!;
        var nx = TkNx!; var ny = TkNy!; var nz = TkNz!;
        double cxo = f.Cols / 2.0, cyo = f.Rows / 2.0;

        for (int k = 0; k < n; k++)
        {
            double wx = r00 * nx[k] + r01 * ny[k];
            double wy = r10 * nx[k] + r11 * ny[k] + r12 * nz[k];
            double wz = r20 * nx[k] + r21 * ny[k] + r22 * nz[k];
            if (wz < -0.15) continue;
            double x = r00 * px[k] + r01 * py[k];
            double y = r10 * px[k] + r11 * py[k] + r12 * pz[k];
            double z = r20 * px[k] + r21 * py[k] + r22 * pz[k];
            double ooz = 1 / (TkD - z);
            int col = (int)Math.Floor(cxo + K * ooz * x);
            int row = (int)Math.Floor(cyo - K * TkAspect * ooz * y);
            if ((uint)col >= (uint)f.Cols || (uint)row >= (uint)f.Rows) continue;

            double diff = Math.Max(0, wx * lx + wy * ly + wz * lz);
            double s = Math.Max(0, wx * hx + wy * hy + wz * hz);
            double s2 = s * s, s4 = s2 * s2, s8 = s4 * s4;
            double spec = s8 * s8 * s8;
            int gi = (int)Math.Round(Math.Min(1, 0.08 + diff * 0.8 + spec * 0.5) * maxI);
            PutDepth(col, row, ramp[gi], 0.2 + 0.8 * Math.Min(1, diff + spec), z);
        }
    }

    // =====================================================================
    //  ДНК — порт dna-helix.ts: двойная спираль с перемычками, ближняя
    //  половина тяжёлая, дальняя точками, бороздки чередуются.
    // =====================================================================

    private void SceneDnaHelix(in Frame f)
    {
        ClearGridWithDepth();
        double A = Math.Max(1.6, f.Rows * 0.24);
        double pitch = Math.Max(10.0, f.Cols * 0.80);
        double K = 2 * Math.PI / pitch;
        const double Groove = 0.64 * Math.PI;
        double a = 2.2 + 0.5 * f.T;
        int lo = 2, hi = f.Cols - 3;
        if (hi <= lo) return;

        // Перемычки: пары оснований между двумя остовами.
        int pair = Math.Max(3, (int)(f.Cols * 0.065));
        for (int col = lo + 3; col <= hi - 3; col += pair)
        {
            DNAAt(f, col + 0.5, 0, a, K, A, Groove, out double y0, out double z0);
            DNAAt(f, col + 0.5, 1, a, K, A, Groove, out double y1, out double z1);
            int r0 = (int)Math.Floor(Math.Min(y0, y1));
            int r1 = (int)Math.Floor(Math.Max(y0, y1));
            for (int r = r0 + 1; r < r1; r++)
            {
                double u = (r + 0.5 - y0) / Math.Max(1e-6, y1 - y0);
                double z = z0 + u * (z1 - z0);
                PutDepth(col, r, z > 0 ? '|' : ':', z > 0 ? 0.35 + 0.5 * z : 0.22, z);
            }
        }

        // Остовы: за осью — точка, впереди — подъём / \, гребень — череда _.
        for (int s = 0; s < 2; s++)
        {
            for (int col = lo; col <= hi; col++)
            {
                DNAAt(f, col + 0.5, s, a, K, A, Groove, out double y, out double z, out double crest);
                DNAAt(f, col + 1, s, a, K, A, Groove, out double yNext, out _, out _);
                double dy = yNext - y;
                int rowc = (int)Math.Floor(y);
                double lv = 0.35 + 0.45 * Clamp01((z + 1) / 2);
                if (z < -0.2)
                {
                    PutDepth(col, rowc, '.', 0.3, z);
                }
                else if (Math.Abs(dy) >= 0.3)
                {
                    PutDepth(col, rowc, dy > 0 ? '\\' : '/', lv, z + 0.5);
                }
                else
                {
                    // Плоская вершина гребца — пробег «_» по строке гребня, как в источнике.
                    int cap = (int)Math.Floor(crest - 0.25);
                    PutDepth(col, cap, '_', lv, z + 0.5);
                }
            }
        }
    }

    private static void DNAAt(in Frame f, double x, int s, double a, double K, double A, double groove,
        out double y, out double z, out double crest)
    {
        double th = K * (x - f.Cols / 2.0) - a - s * groove;
        double c = Math.Cos(th);
        y = f.Rows / 2.0 + A * c;
        z = -Math.Sin(th);
        crest = f.Rows / 2.0 + (c > 0 ? A : -A);
    }

    private static void DNAAt(in Frame f, double x, int s, double a, double K, double A, double groove,
        out double y, out double z)
    {
        DNAAt(in f, x, s, a, K, A, groove, out y, out z, out _);
    }

    // =====================================================================
    //  Тессеракт — порт tesseract.ts: гиперкуб в 4D, проекция через два
    //  глаза; ближняя сторона — сплошная, дальняя — точками.
    // =====================================================================

    private static readonly int[][] TessV = BuildTessV();
    private static readonly int[][] TessE = BuildTessE();

    private static int[][] BuildTessV()
    {
        var v = new int[16][];
        for (int i = 0; i < 16; i++)
            v[i] = new[] { (i & 1) != 0 ? 1 : -1, (i & 2) != 0 ? 1 : -1, (i & 4) != 0 ? 1 : -1, (i & 8) != 0 ? 1 : -1 };
        return v;
    }

    private static int[][] BuildTessE()
    {
        var list = new List<int[]>();
        for (int i = 0; i < 16; i++)
            for (int b = 1; b < 16; b <<= 1)
                if ((i & b) == 0) list.Add(new[] { i, i | b });
        return list.ToArray();
    }

    private void SceneTesseract(in Frame f)
    {
        ClearGrid();
        const int W = 3, D = 7;
        const double Aspect = 0.5;
        double ct0 = Math.Cos(0.5), st0 = Math.Sin(0.5);
        double ct1 = Math.Cos(0.32), st1 = Math.Sin(0.32);
        double ca = Math.Cos(0.4 + f.T * 0.35), sa = Math.Sin(0.4 + f.T * 0.35);
        double cb = Math.Cos(0.2 + f.T * 0.0875), sb = Math.Sin(0.2 + f.T * 0.0875);

        Span<double> sx = stackalloc double[16];
        Span<double> sy = stackalloc double[16];
        Span<double> sw = stackalloc double[16];
        double mx = 0, my = 0;

        for (int i = 0; i < 16; i++)
        {
            var p = TessV[i];
            double x = p[0] * ca - p[3] * sa;
            double w = p[0] * sa + p[3] * ca;
            double y = p[1] * cb - p[2] * sb;
            double z = p[1] * sb + p[2] * cb;
            double fac = W / (W - w);
            double X = x * fac, Y = y * fac, Z = z * fac;
            double X1 = X * ct0 + Z * st0;
            double Z1 = -X * st0 + Z * ct0;
            double Y1 = Y * ct1 - Z1 * st1;
            double Z2 = Y * st1 + Z1 * ct1;
            double den = D - Z2;
            if (Math.Abs(den) < 1e-6) den = 1e-6;
            sx[i] = X1 / den;
            sy[i] = Y1 / den;
            sw[i] = w;
            mx += sx[i] / 16;
            my += sy[i] / 16;
        }

        double ex = 0, ey = 0;
        for (int i = 0; i < 16; i++)
        {
            sx[i] -= mx;
            sy[i] -= my;
            ex = Math.Max(ex, Math.Abs(sx[i]));
            ey = Math.Max(ey, Math.Abs(sy[i]));
        }
        double K = Math.Min((f.Cols - 2) / 2.0 / Math.Max(1e-6, ex), (f.Rows - 1) / 2.0 / Aspect / Math.Max(1e-6, ey));
        double cxo = f.Cols / 2.0, cyo = f.Rows / 2.0;

        Span<double> px = stackalloc double[16];
        Span<double> py = stackalloc double[16];
        for (int i = 0; i < 16; i++)
        {
            px[i] = cxo + K * sx[i];
            py[i] = cyo - K * Aspect * sy[i];
        }

        // Сначала сплошные рёбра, потом пунктир — чтобы дальняя сторона не залезала на ближнюю.
        for (int pass = 0; pass < 2; pass++)
        {
            for (int i = 0; i < 16; i++)
            {
                bool solid = sw[i] >= 0;
                if (solid != (pass == 0)) continue;
                int c = (int)Math.Floor(px[i]);
                int r = (int)Math.Floor(py[i]);
                PutIfEmpty(c, r, solid ? 'o' : '+', solid ? 0.95 : 0.45);
            }
            foreach (var e in TessE)
            {
                int i = e[0], j = e[1];
                bool solid = (sw[i] + sw[j]) * 0.5 >= 0;
                if (solid != (pass == 0)) continue;
                StrokeTessEdge(px[i], py[i], px[j], py[j], solid);
            }
        }
    }

    private void StrokeTessEdge(double x0, double y0, double x1, double y1, bool solid)
    {
        double dx = x1 - x0, dy = y1 - y0;
        int steps = (int)Math.Ceiling(Math.Max(Math.Abs(dx), Math.Abs(dy)) * 1.5);
        if (steps < 1)
        {
            PutIfEmpty((int)Math.Round(x0), (int)Math.Round(y0), '.', solid ? 0.8 : 0.4);
            return;
        }
        int ppx = (int)Math.Round(x0), ppy = (int)Math.Round(y0);
        for (int s = 0; s <= steps; s++)
        {
            if (!solid && s % 3 == 2) continue;
            double q = s / (double)steps;
            int cx = (int)Math.Round(x0 + dx * q);
            int cy = (int)Math.Round(y0 + dy * q);
            int ddx = cx - ppx, ddy = cy - ppy;
            char g = Math.Abs(ddx) == 0 ? '|' : Math.Abs(ddy) == 0 ? '-' : ddx * ddy > 0 ? '\\' : '/';
            PutIfEmpty(cx, cy, g, solid ? 0.85 : 0.4);
            ppx = cx; ppy = cy;
        }
    }

    // =====================================================================
    //  Звёздное поле — порт starfield.ts: полёт сквозь звёзды, голова
    //  точки, у края — хвост-штрих, уходящий к точке схода.
    // =====================================================================

    private const int StarCount = 60;
    private static readonly double[] StarPhases = Mulberry(7, StarCount);

    private static double[] Mulberry(int seed, int count)
    {
        var a = new double[count];
        uint s = unchecked((uint)seed);
        for (int i = 0; i < count; i++)
        {
            unchecked
            {
                s += 0x6d2b79f5u;
                uint t = (s ^ (s >> 15)) * (1u | s);
                t = (t + (t ^ (t >> 7)) * (61u | t)) ^ t;
                a[i] = (t ^ (t >> 14)) / 4294967296.0;
            }
        }
        return a;
    }

    private static double MulberryAt(int seed)
    {
        uint s = unchecked((uint)seed);
        unchecked
        {
            s += 0x6d2b79f5u;
            uint t = (s ^ (s >> 15)) * (1u | s);
            t = (t + (t ^ (t >> 7)) * (61u | t)) ^ t;
            return (t ^ (t >> 14)) / 4294967296.0;
        }
    }

    private void SceneStarfield(in Frame f)
    {
        ClearGrid();
        double cx = f.Cols / 2.0, cy = f.Rows / 2.0;
        double F = f.Cols / 6.4;
        const double NEAR = 0.04, FAR = 1.3, SEEN = 1.05, SHUTTER = 0.16, LIFE = 4;
        Span<float> zs = stackalloc float[StarCount];
        Span<int> order = stackalloc int[StarCount];
        for (int i = 0; i < StarCount; i++)
        {
            double u = StarPhases[i] + f.T / LIFE;
            double k = Math.Floor(u);
            zs[i] = (float)(FAR - (FAR - NEAR) * (u - k));
            order[i] = i;
        }
        for (int i = 1; i < StarCount; i++)
        {
            int v = order[i];
            float zv = zs[v];
            int j = i - 1;
            while (j >= 0 && zs[order[j]] > zv)
            {
                order[j + 1] = order[j];
                j--;
            }
            order[j + 1] = v;
        }

        for (int oi = 0; oi < StarCount; oi++)
        {
            int i = order[oi];
            double z = zs[i];
            if (z > SEEN) continue;
            int pass = (int)Math.Floor(StarPhases[i] + f.T / LIFE);
            double r0 = Hash01(i, pass, 13);
            double r1 = Hash01(i, pass, 17);
            double ang = (i + r0) / StarCount * Math.Tau;
            double d = 0.25 + 0.75 * Math.Sqrt(r1);
            double x = Math.Cos(ang) * d, y = Math.Sin(ang) * d;
            double hx = cx + x / z * F, hy = cy + y / z * F * 0.5;
            int c1 = (int)Math.Floor(hx), r1i = (int)Math.Floor(hy);
            double zt = z + SHUTTER;
            int c0 = (int)Math.Floor(cx + x / zt * F), r0i = (int)Math.Floor(cy + y / zt * F * 0.5);
            PutIfEmpty(c1, r1i, z > 0.5 ? '.' : z > 0.25 ? '+' : '*', 0.3 + 0.65 * Clamp01(1 - z / 1.3));
            if (z > 0.5) continue;
            int n = Math.Max(Math.Abs(c1 - c0), Math.Abs(r1i - r0i));
            int fade = Math.Min(2, n / 3);
            for (int s = 0; s < n; s++)
            {
                int c = (int)Math.Round(c0 + (c1 - c0) * (double)s / n);
                int r = (int)Math.Round(r0i + (r1i - r0i) * (double)s / n);
                int dc = (int)Math.Round(c0 + (c1 - c0) * (double)(s + 1) / n) - c;
                int dr = (int)Math.Round(r0i + (r1i - r0i) * (double)(s + 1) / n) - r;
                char g = dr == 0 ? '-' : dc == 0 ? '|' : dc * dr > 0 ? '\\' : '/';
                PutIfEmpty(c, r, s < fade ? '.' : g, s < fade ? 0.28 : 0.7);
            }
        }
    }

    // =====================================================================
    //  Галактика — порт galaxy.ts: наклонённый двухрукавный спиральный диск,
    //  ближе к ядру звёзды оборачиваются быстрее, балдж ярче.
    // =====================================================================

    private void SceneGalaxy(in Frame f)
    {
        ClearGrid();
        int n = f.Cols * f.Rows;
        var field = _scratch;
        Array.Clear(_scratch, 0, _scratch.Length);

        double cxo = f.Cols / 2.0, cyo = f.Rows / 2.0;
        double R = f.Cols * 0.44;
        const double INC = 0.78, PA = -0.14, PATTERN = 0.1;
        double WIND = 1.0 / Math.Tan(0.5);
        double cpa = Math.Cos(PA), spa = Math.Sin(PA);
        double turn = -PATTERN * f.T;

        for (int r = 0; r < f.Rows; r++)
        {
            for (int c = 0; c < f.Cols; c++)
            {
                double x = c + 0.5 - cxo;
                double y1 = (r + 0.25 - cyo) * 2;
                double y2 = (r + 0.75 - cyo) * 2;
                field[c + r * f.Cols] = (float)((GalaxyLight(x, y1, turn, R, INC, cpa, spa, WIND) + GalaxyLight(x, y2, turn, R, INC, cpa, spa, WIND)) * 0.5);
            }
        }

        // Звёзды диска: угловая скорость падает как 1/r, поэтому ядро «кипит».
        for (int i = 0; i < 110; i++)
        {
            double sr = 0.3 + 0.62 * Math.Sqrt(Hash01(i, 1, 3));
            double sa0 = Hash01(i, 2, 5) * Math.Tau;
            double sb = 0.2 + 0.2 * Hash01(i, 3, 7);
            double a = sa0 - sb * f.T / (sr + 0.08);
            double u = sr * Math.Cos(a) * R, v = sr * Math.Sin(a) * R * INC;
            double x = u * cpa - v * spa, y = u * spa + v * cpa;
            int c = (int)Math.Floor(cxo + x), r = (int)Math.Floor(cyo + y / 2);
            if ((uint)c >= (uint)f.Cols || (uint)r >= (uint)f.Rows) continue;
            field[c + r * f.Cols] *= 1.6f;
        }

        const string ramp = " .:-=+*#%@";
        for (int k = 0; k < n; k++)
        {
            double b = 1 - Math.Exp(-1.8 * field[k]);
            char g = RampGlyph(ramp, b);
            if (g == ' ') continue;
            Put(k % f.Cols, k / f.Cols, g, 0.2 + 0.8 * b);
        }

        // Фоновые звёзды в пустом небе.
        for (int gy = 0; gy < 4; gy++)
            for (int gx = 0; gx < 6; gx++)
            {
                int h = Hash(gx, gy, 17);
                int c = 1 + h % Math.Max(1, f.Cols - 2);
                int r = 1 + Hash(gx, gy, 19) % Math.Max(1, f.Rows - 2);
                double x = c - cxo, y = (r - cyo) * 2;
                double u = (x * cpa + y * spa) / R, v = (-x * spa + y * cpa) / (R * INC);
                if (u * u + v * v < 1.4) continue;
                PutIfEmpty(c, r, Hash(gx, gy, 23) % 5 == 0 ? '+' : '.', 0.35);
            }
    }

    private static double GalaxyLight(double x, double y, double turn, double R, double INC, double cpa, double spa, double wind)
    {
        double u = (x * cpa + y * spa) / R;
        double v = (-x * spa + y * cpa) / (R * INC);
        double r = Math.Sqrt(u * u + v * v);
        if (r > 1.1) return 0;
        double phi = Math.Atan2(v, u);
        double bulge = 1.6 * Math.Exp(-Math.Pow(Math.Sqrt(u * u + v * INC * 1.4 * (v * INC * 1.4)) / 0.17, 2));
        double disc = 0.15 * Math.Exp(-r / 0.3);
        double w = 2 * (phi - turn - Math.Log(r + 1e-6) * wind);
        double arm = Math.Pow(0.5 + 0.5 * Math.Cos(w), 3.5);
        double dust = Math.Pow(0.5 + 0.5 * Math.Cos(w - 1.3), 8);
        double s = Math.Min(1, Math.Max(0, (r - 0.12) / 0.16));
        double reach = s * s * (3 - 2 * s) * (1.3 - 0.8 * r) * Math.Exp(-Math.Pow(r / 0.8, 3));
        return (bulge + disc + arm * reach) * (1 - 0.75 * dust * reach * Math.Min(1, r / 0.3));
    }

    // =====================================================================
    //  Затмение — порт eclipse.ts: луна ползёт по солнцу, роговой алмаз,
    //  затем корона с протуберанцами и стримерами.
    // =====================================================================

    private static readonly double[][] EclipseStreamers =
    {
        new[] { 0.1, 0.42, 0.44, 0.85 }, new[] { 3.28, 0.45, 0.44, 0.8 },
        new[] { 0.85, 0.15, 0.5, 0.6 }, new[] { 2.35, 0.16, 0.48, 0.6 },
        new[] { -0.6, 0.15, 0.45, 0.55 }, new[] { 3.9, 0.14, 0.42, 0.5 },
    };

    private static readonly double[][] EclipseProms =
    {
        new[] { 2.9, 0.06 }, new[] { -0.9, 0.05 }, new[] { 0.5, 0.04 },
    };

    private const double EclipseMoon = 1.06;
    private const double EclipseLoop = 18;
    private const double EclipseMid = 5.3;
    private const double EclipseTilt = 0.2;
    private const double EclipseMiss = 0.005;
    private const string EclipseRamp = " .:-=+*#%@";

    private static double SmoothStep(double a, double b, double x)
    {
        double u = Math.Min(1, Math.Max(0, (x - a) / (b - a)));
        return u * u * (3 - 2 * u);
    }

    private static double WrapAngle(double a) => Math.Atan2(Math.Sin(a), Math.Cos(a));

    private void EnsureEclipseCache(in Frame f)
    {
        if (_eclipseCorona is not null && _cacheCols == f.Cols && _cacheRows == f.Rows) return;
        int n = f.Cols * f.Rows;
        var corona = new float[n];
        var ring = new float[n];
        var angle = new float[n];
        var stars = new byte[n];
        static double X(int cols, double rad, double c) => (c - cols / 2.0) / (2 * rad);
        static double Y(int rows, double rad, double r) => (rows / 2.0 - r) / rad;

        for (int r = 0; r < f.Rows; r++)
        {
            for (int c = 0; c < f.Cols; c++)
            {
                int k = r * f.Cols + c;
                double x = X(f.Cols, f.Rows * 0.22, c + 0.5), y = Y(f.Rows, f.Rows * 0.22, r + 0.5);
                double d = Math.Sqrt(x * x + y * y), a = Math.Atan2(y, x);
                angle[k] = (float)a;
                if (d < 1) continue;
                double s = 0;
                foreach (var st in EclipseStreamers)
                {
                    double off = WrapAngle(a - st[0]) / (st[1] / Math.Pow(d, 1.7));
                    s += st[3] * Math.Exp(-off * off) * Math.Exp(-(d - 1) / st[2]);
                }
                double pole = Math.Exp(-Math.Pow((Math.Abs(a) - Math.PI / 2) / 0.4, 2)) * (0.5 + 0.5 * Math.Cos(26 * a));
                ring[k] = (float)Math.Exp(-(d - 1) / 0.07);
                foreach (var pr in EclipseProms)
                {
                    double prx = Math.Cos(pr[0]) * (1 + pr[1]), pry = Math.Sin(pr[0]) * (1 + pr[1]);
                    ring[k] += (float)(1.4 * Math.Exp(-(Math.Pow((x - prx) / pr[1], 2) + Math.Pow((y - pry) / (pr[1] * 0.8), 2))));
                }
                corona[k] = (float)(0.25 * Math.Exp(-(d - 1) / 0.16) + s + 0.3 * pole * Math.Exp(-(d - 1) / 0.2));
                if (d > 1.7 && corona[k] < 0.02 && Hash01(c, r, 5) < 0.014) stars[k] = 1;
            }
        }
        _eclipseCorona = corona;
        _eclipseRing = ring;
        _eclipseAngle = angle;
        _eclipseStars = stars;
        _cacheCols = f.Cols;
        _cacheRows = f.Rows;
    }

    private void SceneEclipse(in Frame f)
    {
        EnsureEclipseCache(in f);
        ClearGrid();
        const int SS = 3;
        int nMax = EclipseRamp.Length - 1;
        double tau = ((f.T - EclipseMid + EclipseLoop / 2) % EclipseLoop + EclipseLoop) % EclipseLoop - EclipseLoop / 2;
        double dd = 0.035 * tau + 0.00515 * tau * tau * tau;
        double mx = dd * Math.Cos(EclipseTilt) + EclipseMiss * Math.Sin(EclipseTilt);
        double my = -dd * Math.Sin(EclipseTilt) + EclipseMiss * Math.Cos(EclipseTilt);
        double off = Math.Sqrt(mx * mx + my * my);
        double gap = off + 1 - EclipseMoon;
        double show = 1 - SmoothStep(0, 0.07, gap);
        double flare = SmoothStep(0, -0.03, gap);
        double bead = SmoothStep(-0.004, 0.01, gap) * (1 - SmoothStep(0.04, 0.09, gap));
        double glow = 0.75 + 0.45 * SmoothStep(0, -0.055, gap);

        static double X(int cols, double rad, double c) => (c - cols / 2.0) / (2 * rad);
        static double Y(int rows, double rad, double r) => (rows / 2.0 - r) / rad;
        double rad = Math.Max(3.0, f.Rows * 0.22);

        var corona = _eclipseCorona!;
        var ring = _eclipseRing!;
        var angle = _eclipseAngle!;
        var stars = _eclipseStars!;

        for (int r = 0; r < f.Rows; r++)
        {
            for (int c = 0; c < f.Cols; c++)
            {
                int k = r * f.Cols + c;
                double lit = 0, moonShare = 0;
                for (int j = 0; j < SS; j++)
                {
                    for (int i = 0; i < SS; i++)
                    {
                        double x = X(f.Cols, rad, c + (i + 0.5) / SS);
                        double y = Y(f.Rows, rad, r + (j + 0.5) / SS);
                        double dx = x - mx, dy = y - my;
                        double dm = Math.Sqrt(dx * dx + dy * dy);
                        if (dm < EclipseMoon + 0.02) moonShare++;
                        else
                        {
                            double q = 1 - x * x - y * y;
                            if (q > 0) lit += 0.72 + 0.28 * Math.Sqrt(q);
                        }
                    }
                }
                int moon = (int)moonShare;
                int idx = 0;
                if (lit > 0)
                {
                    double avg = lit / (SS * SS);
                    idx = (int)Math.Round(Math.Max(Math.Pow(avg, 0.7), 0.2) * nMax);
                }
                if (moon < SS * SS && corona[k] + ring[k] > 0)
                {
                    double a = angle[k];
                    double shimmer = 1 + 0.25 * Math.Sin(9 * a + 1.9 * f.T) * Math.Sin(5 * a - 1.2 * f.T);
                    double cv = (corona[k] + 1.3 * ring[k] * shimmer) * glow;
                    double litShare = Math.Min(1, cv * show) * (1 - moon / (double)(SS * SS));
                    int cvi = (int)Math.Floor(Math.Pow(litShare, 0.8) * nMax + 0.1);
                    idx = Math.Max(idx, Math.Min(nMax, cvi));
                }
                if (idx <= 0)
                {
                    if (stars[k] != 0 && flare > 0.4) Put(c, r, '.', 0.5);
                    else if (moon > 0 && moon < SS * SS && show < 0.5) Put(c, r, '.', 0.28);
                }
                else
                {
                    Put(c, r, EclipseRamp[Math.Min(nMax, idx)], 0.18 + 0.82 * idx / (double)nMax);
                }
            }
        }

        // Алмазное кольцо: одна слишком яркая бусина на лимбе с короткими лучами.
        if (bead > 0.05 && off > 1e-6)
        {
            double bx = f.Cols / 2.0 - mx / off * 2 * rad;
            double by = f.Rows / 2.0 + my / off * rad;
            int col = (int)Math.Floor(bx), row = (int)Math.Floor(by);
            int arm = bead > 0.5 ? 2 : 1;
            for (int s = 1; s <= arm; s++)
            {
                Put(col + s, row, s == arm ? '-' : '=', 0.9);
                Put(col - s, row, s == arm ? '-' : '=', 0.9);
            }
            if (bead > 0.4)
            {
                Put(col, row - 1, bead > 0.75 ? '|' : ':', 0.85);
                Put(col, row + 1, bead > 0.75 ? '|' : ':', 0.85);
            }
            Put(col, row, '@', 1.0);
        }
    }

    // =====================================================================
    //  Земля — порт earth.ts: глобус под низким солнцем, материки читаются
    //  с ручной карты мира, ночь — тонкий серп справа.
    // =====================================================================

    private static readonly string[] EarthMap =
    {
        "                                                                        ",
        "                     ##   ######                                        ",
        "             ###################       #                #               ",
        "           ###########   #######                  ###########           ",
        "#  ##############   ###  #####         #################################",
        "   ##############    ##   ##    #    ### ############################## ",
        "    #    #########  ####           # ## ########################   ##   ",
        "          ###############         ## ###########################        ",
        "           #############           #############################        ",
        "           ###########            ### ####  ## ###############  #       ",
        "           ##########             ##     ################### #          ",
        "            ########              ##### #  #################  #         ",
        "             ####  #             ###########################            ",
        "               ##                ###############  #########             ",
        "                ###              ##############    ##  ###  #           ",
        "                  ##             #############     #    ##  #           ",
        "                    #####         ############          #   #           ",
        "                    ######            #######          ## ##            ",
        "                    ########          ######            # ### ##        ",
        "                    #########         ######             ##    ###      ",
        "                     ########          #####                  #         ",
        "                      ######          ###### #               ####       ",
        "                      ######           ####  #             #######      ",
        "                      ####             ####                ########     ",
        "                     ####              ###                 #######      ",
        "                     ###                                        ##      ",
        "                     ##                                               # ",
        "                     ##                                                 ",
        "                     #                                                  ",
        "                                                                        ",
        "                                                                        ",
        "                       #                       ##################       ",
        "                    ####        ######################################  ",
        "  ####################################################################  ",
        "########################################################################",
        "########################################################################",
    };

    private const int EarthMW = 72;
    private const int EarthMH = 36;
    private const string EarthLand = ":+*#%@";

    private static double EarthLandAt(double u, double v)
    {
        double x = u - 0.5;
        double y = Math.Min(EarthMH - 1, Math.Max(0, v - 0.5));
        int x0 = (int)Math.Floor(x), y0 = (int)Math.Floor(y);
        double fx = x - x0, fy = y - y0;
        int y1 = Math.Min(EarthMH - 1, y0 + 1);
        int a = ((x0 % EarthMW) + EarthMW) % EarthMW;
        int b = (a + 1) % EarthMW;
        double top = LandBit(a, y0) * (1 - fx) + LandBit(b, y0) * fx;
        double bot = LandBit(a, y1) * (1 - fx) + LandBit(b, y1) * fx;
        return top * (1 - fy) + bot * fy;
    }

    private static double LandBit(int c, int r)
    {
        var line = EarthMap[Math.Clamp(r, 0, EarthMH - 1)];
        if (line.Length == 0) return 0;
        return line[Math.Clamp(c, 0, line.Length - 1)] == '#' ? 1 : 0;
    }

    private void SceneEarth(in Frame f)
    {
        ClearGrid();
        const double Day = 36, Start = 20, Tilt = 0.3;
        int SS = f.Cols > 80 ? 1 : 2;
        double R = Math.Max(1, f.Rows / 2.0 - 1);
        double cxo = f.Cols / 2.0, cyo = f.Rows / 2.0;
        double turn = (Start - 360 * (f.T % Day) / Day) * Math.PI / 180;
        double m = Math.Sqrt(0.1764 + 0.0784 + 0.7396);
        double lx = -0.42 / m, ly = 0.28 / m, lz = 0.86 / m;
        double hm = Math.Sqrt(lx * lx + ly * ly + (lz + 1) * (lz + 1));
        double hx = lx / hm, hy = ly / hm, hz = (lz + 1) / hm;
        double cT = Math.Cos(Tilt), sT = Math.Sin(Tilt);

        for (int r = 0; r < f.Rows; r++)
        {
            for (int c = 0; c < f.Cols; c++)
            {
                double accV = 0, accL = 0, accG = 0;
                int count = 0;
                double u0 = 0;
                for (int j = 0; j < SS; j++)
                {
                    for (int i = 0; i < SS; i++)
                    {
                        double x = (c + (i + 0.5) / SS - cxo) / (2 * R);
                        double y = (cyo - r - (j + 0.5) / SS) / R;
                        double d2 = x * x + y * y;
                        if (d2 >= 1) continue;
                        double z = Math.Sqrt(1 - d2);
                        double py = y * cT + z * sT, pz = z * cT - y * sT;
                        double lat = Math.Asin(Math.Clamp(py, -1, 1));
                        double lon = Math.Atan2(x, pz);
                        double u = ((lon + turn) / (2 * Math.PI) + 0.5) * EarthMW % EarthMW;
                        if (u < 0) u += EarthMW;
                        if (count == 0) u0 = u;
                        accL += EarthLandAt(u, (Math.PI / 2 - lat) / Math.PI * EarthMH);
                        accV += Math.Max(0, x * lx + y * ly + z * lz);
                        accG += Math.Pow(Math.Max(0, x * hx + y * hy + z * hz), 300);
                        count++;
                    }
                }

                if (count == 0)
                {
                    double dEdge = Math.Sqrt((c + 0.5 - cxo) * (c + 0.5 - cxo) / (4 * R * R) + (cyo - r - 0.5) * (cyo - r - 0.5) / (R * R));
                    if (dEdge > 1 && dEdge < 1.05 && Hash01(c, r, 7) < 0.18) Put(c, r, '.', 0.3);
                    else if (Hash01(c, r, 11) < 0.03) Put(c, r, '.', 0.28);
                    continue;
                }

                double v = accV / count, l = accL / count, g = accG / count;
                if (l >= 0.5)
                {
                    if (v < 0.03) Put(c, r, '.', 0.28);
                    else
                    {
                        int gi = Math.Min(EarthLand.Length - 1, (int)Math.Floor(v * 1.15 * EarthLand.Length));
                        Put(c, r, EarthLand[gi], 0.3 + 0.65 * v);
                    }
                }
                else if (v < 0.1)
                {
                    // Ночь над океаном — пусто, только лимб чуть светится.
                }
                else if (g > 0.4) Put(c, r, '=', 0.85);
                else if (v > 0.5 && (g > 0.08 || Hash01((int)u0, r, 3) < 0.12)) Put(c, r, '~', 0.55 + 0.3 * v);
                else Put(c, r, v > 0.5 ? '-' : '.', 0.2 + 0.35 * v);
            }
        }
    }

    // =====================================================================
    //  Плазма — порт plasma.ts: четыре синусоидальных поля, одно — кольца
    //  вокруг блуждающего центра; сумма читается мягкими кляксами.
    // =====================================================================

    private void ScenePlasma(in Frame f)
    {
        ClearGrid();
        const string ramp = ".,-~:;=+*#%@";
        const double P = 30, WA = 2 * Math.PI / P, Gain = 0.32;
        double a = WA * f.T;
        double ca = Math.Cos(a), sa = Math.Sin(a);
        double rcx = 14 * Math.Sin(a), rcy = 9 * Math.Cos(2 * a);
        int nRamp = ramp.Length;
        for (int r = 0; r < f.Rows; r++)
        {
            double y = (r + 0.5 - f.Rows / 2.0) * 2;
            for (int c = 0; c < f.Cols; c++)
            {
                double x = c + 0.5 - f.Cols / 2.0;
                double v = Math.Sin(x * 0.11 + 3 * a);
                v += Math.Sin(y * 0.13 - 2 * a);
                v += Math.Sin((x * ca + y * sa) * 0.09 + 4 * a);
                v += Math.Sin(Math.Sqrt((x - rcx) * (x - rcx) + (y - rcy) * (y - rcy)) * 0.17 - 5 * a);
                double u = v * Gain + a / Math.PI;
                double k = Math.Abs(u - 2 * Math.Floor(u / 2 + 0.5));
                int i = Math.Min(nRamp - 1, (int)Math.Floor(k * nRamp));
                Put(c, r, ramp[i], 0.15 + 0.85 * i / (nRamp - 1.0));
            }
        }
    }

    // =====================================================================
    //  Мандельброт — порт mandelbrot.ts: медленный зум в «долину морских
    //  коньков» и обратно; свечение прижато к границе множества.
    // =====================================================================

    private void SceneMandelbrot(in Frame f)
    {
        ClearGrid();
        const string ramp = " .:-=+*#%@";
        const double P = 48, T0 = 1.5, TX = -0.74435, TY = 0.12119, CX = -0.75, Span = 3;
        double deep = Math.Log(6000);
        double z = Math.Exp(deep * (1 - Math.Cos(2 * Math.PI * (f.T + T0) / P)) / 2);
        double cx = TX + (CX - TX) / z, cy = TY - TY / z;
        double dx = Span / z / f.Cols, dy = dx * 2;
        int maxIt = (int)Math.Min(110, Math.Round(40 + 18 * Math.Log2(z)));
        double edge = 3 + (1.2 - 3) * Math.Log(z) / deep;
        int nRamp = ramp.Length;

        for (int r = 0; r < f.Rows; r++)
        {
            for (int c = 0; c < f.Cols; c++)
            {
                double x0 = cx + (c + 0.5 - f.Cols / 2.0) * dx;
                double y0 = cy - (r + 0.5 - f.Rows / 2.0) * dy;
                double q = (x0 - 0.25) * (x0 - 0.25) + y0 * y0;
                if (q * (q + x0 - 0.25) < 0.25 * y0 * y0 || (x0 + 1) * (x0 + 1) + y0 * y0 < 0.0625) continue;

                double x = 0, y = 0, u = 0, v = 0;
                int n = 0;
                double m = 0;
                for (; n < maxIt; n++)
                {
                    double nu = 2 * (x * u - y * v) + 1;
                    v = 2 * (x * v + y * u);
                    u = nu;
                    double xx = x * x, yy = y * y;
                    y = 2 * x * y + y0;
                    x = xx - yy + x0;
                    m = x * x + y * y;
                    if (m > 1e6) break;
                }
                if (n >= maxIt) continue;

                double dist = 0.5 * Math.Sqrt(m) * Math.Log(m) / Math.Sqrt(u * u + v * v) / dx;
                double ink = Math.Max(0, 1 - Math.Log2(1 + dist) / edge);
                int gi = Math.Min(nRamp - 1, (int)Math.Floor(ink * nRamp));
                if (gi <= 0) continue;
                Put(c, r, ramp[gi], 0.15 + 0.85 * ink);
            }
        }
    }

    // =====================================================================
    //  Жюлиа — порт julia-set.ts: множество Жюлиа, c идёт по кругу, свечение
    //  только по границе; низ — верх, повёрнутый на 180°.
    // =====================================================================

    private void SceneJuliaSet(in Frame f)
    {
        ClearGrid();
        const string ramp = " .:-=+*#%@";
        const double P = 40, CX = -0.4, R = 0.68, A0 = Math.PI / 2, MAX = 90, Span = 3.7, Reach = 4;
        int nRamp = ramp.Length;
        double a = A0 + 2 * Math.PI * f.T / P;
        double cr = CX + R * Math.Cos(a), ci = R * Math.Sin(a);
        double dx = Span / f.Cols, dy = dx * 2;
        int half = f.Rows / 2;

        for (int r = 0; r < half; r++)
        {
            double y0 = (r + 0.5 - half) * dy;
            for (int c = 0; c < f.Cols; c++)
            {
                double x = (c + 0.5 - f.Cols / 2.0) * dx, y = y0;
                int n = 0;
                double m = 0;
                double ex = 1, ey = 0;
                for (; n < MAX; n++)
                {
                    double xx = x * x, yy = y * y;
                    m = xx + yy;
                    if (m > 1e4) break;
                    double t2 = 2 * (x * ex - y * ey);
                    ey = 2 * (x * ey + y * ex);
                    ex = t2;
                    y = 2 * x * y + ci;
                    x = xx - yy + cr;
                }
                if (n >= MAX) continue;
                double zz = Math.Sqrt(m);
                double d = 0.5 * zz * Math.Log(zz) / Math.Sqrt(ex * ex + ey * ey) / dx;
                double k = Math.Max(0, 1 - Math.Pow(d / Reach, 0.6));
                if (k <= 0.02) continue;
                int gi = Math.Min(nRamp - 1, (int)Math.Floor(k * nRamp));
                char g = ramp[gi];
                double lv = 0.15 + 0.85 * k;
                Put(c, r, g, lv);
                Put(f.Cols - 1 - c, f.Rows - 1 - r, g, lv);
            }
        }
    }

    // =====================================================================
    //  Вороной — порт voronoi.ts: плоскость, разбитая на клетки ближайшего
    //  дрейфующего зерна; границы — там, где меняется ближайшее зерно.
    // =====================================================================

    private void SceneVoronoi(in Frame f)
    {
        ClearGrid();
        const double CW = 0.6, RH = 1.2, PERIOD = 30;
        int nSeeds = 13;
        Span<double> sx = stackalloc double[16];
        Span<double> sy = stackalloc double[16];

        // Дома на шахматной сетке 4/5/4, каждое зерно обегает дом круг за период.
        int idx = 0;
        double X = f.Cols * CW, Y = f.Rows * RH;
        for (int row = 0; row < 3 && idx < nSeeds; row++)
        {
            int perRow = row == 1 ? 5 : 4;
            for (int i = 0; i < perRow && idx < nSeeds; i++)
            {
                double hx = (i + 0.5 + (Hash01(i, row, 3) - 0.5) * 0.5) / perRow * X;
                double hy = (row + 0.5 + (Hash01(i, row, 5) - 0.5) * 0.4) / 3 * Y;
                double rad = 2.2 + Hash01(i, row, 7) * 1.4;
                hx = Math.Clamp(hx, rad + 1, X - rad - 1);
                hy = Math.Clamp(hy, 0.8 * rad + 0.8, Y - 0.8 * rad - 0.8);
                double turns = (Hash01(i, row, 11) < 0.5 ? 1 : -1) * (1 + Math.Floor(Hash01(i, row, 13) * 2));
                double ph = Hash01(i, row, 17) * 6.283;
                double aa = 2 * Math.PI * f.T / PERIOD;
                sx[idx] = hx + rad * Math.Cos(turns * aa + ph);
                sy[idx] = hy + rad * 0.8 * Math.Sin(turns * aa + ph);
                idx++;
            }
        }
        int N = idx;
        if (N <= 0) return;

        var nearest = _scratch;
        Array.Clear(nearest, 0, nearest.Length);
        for (int r = 0; r < f.Rows; r++)
        {
            for (int c = 0; c < f.Cols; c++)
            {
                double px = (c + 0.5) * CW, py = (r + 0.5) * RH;
                double d1 = double.MaxValue, d2 = double.MaxValue;
                int best = 0;
                for (int i = 0; i < N; i++)
                {
                    double ddx = px - sx[i], ddy = py - sy[i];
                    double d = ddx * ddx + ddy * ddy;
                    if (d < d1)
                    {
                        d2 = d1;
                        d1 = d;
                        best = i;
                    }
                    else if (d < d2) d2 = d;
                }
                nearest[r * f.Cols + c] = best;
                double fr = Math.Sqrt(d1 / Math.Max(1e-9, d2));
                if (fr < 0.22) Put(c, r, ':', 0.5);
                else if (fr < 0.42) Put(c, r, '.', 0.3);
                else if (fr < 0.62 && ((r + c) & 1) == 0) Put(c, r, '.', 0.16);
            }
        }

        // Границы: сосед справа/снизу из другой клетки → штрих по границе.
        for (int r = 0; r < f.Rows; r++)
        {
            for (int c = 0; c < f.Cols; c++)
            {
                int k = r * f.Cols + c;
                int mine = (int)nearest[k];
                if (c + 1 < f.Cols && (int)nearest[k + 1] != mine)
                    Put(c, r, '|', 0.75);
                if (r + 1 < f.Rows && (int)nearest[k + f.Cols] != mine)
                    Put(c, r, '-', 0.75);
            }
        }
        // Зёрна и их кайма.
        for (int i = 0; i < N; i++)
        {
            int c = (int)Math.Floor(sx[i] / CW), r = (int)Math.Floor(sy[i] / RH);
            if ((uint)c >= (uint)f.Cols || (uint)r >= (uint)f.Rows) continue;
            if (c > 0) Put(c - 1, r, ' ', 0);
            if (c + 1 < f.Cols) Put(c + 1, r, ' ', 0);
            Put(c, r, '@', 0.98);
        }
    }

    // =====================================================================
    //  Серпинский — порт sierpinski.ts: игра хаоса заполняет треугольник
    //  точками, затем фигура стирается вдоль «стрелочного» пути по подобиям.
    //  Огрублено до клетки (в исходнике — четверть клетки): у нас сетка
    //  глифов и так крупная.
    // =====================================================================

    private const int SierpPoints = 6000;
    private const double SierpCycle = 9.6, SierpFill = 6, SierpHold = 7.3, SierpClear = 9.3, SierpStart = 6.1;
    private static readonly double[] SierpScale = { (SierpPoints - 60 * SierpFill) / (Math.Exp(SierpFill) - 1) };

    private static double SierpPlace(double x, double y, double top, double baseY, double half, double cx)
    {
        double v = (y - top) / (baseY - top);
        double s = (x - cx) / half;
        Span<double> w = stackalloc double[3];
        w[0] = 1 - v;
        w[1] = (v - s) / 2;
        w[2] = (v + s) / 2;
        if (w[0] < 0 || w[1] < 0 || w[2] < 0) return -1;

        Span<int> p = stackalloc int[3];
        p[0] = 1; p[1] = 0; p[2] = 2;
        double at = 0, step = 1;
        const int depth = 6;
        for (int l = 0; l < depth; l++)
        {
            int k = -1;
            for (int j = 0; j < 3; j++) if (w[j] >= 0.5) { k = j; break; }
            if (k < 0) return -1;
            for (int j = 0; j < 3; j++) w[j] = j == k ? 2 * w[j] - 1 : 2 * w[j];
            int i = k == p[0] ? 0 : k == p[1] ? 1 : 2;
            step /= 3;
            at += i * step;
            if (i == 0)
            {
                int tmp = p[1]; p[1] = p[2]; p[2] = tmp;
            }
            else if (i == 2)
            {
                int tmp = p[0]; p[0] = p[1]; p[1] = tmp;
            }
        }
        return at;
    }

    private void EnsureSierpinski(in Frame f)
    {
        if (_sierpRank is not null && _cacheCols == f.Cols && _cacheRows == f.Rows) return;
        int n = f.Cols * f.Rows;
        var rank = new float[n];
        Array.Fill(rank, -1f);
        var marks = new int[3];
        double top = 1, baseY = f.Rows - 2;
        double half = Math.Max(1, (baseY - top) / Math.Sin(Math.PI / 3));
        double cx = f.Cols / 2.0;
        for (int r = 0; r < f.Rows; r++)
        {
            for (int c = 0; c < f.Cols; c++)
            {
                double first = 2;
                bool any = false;
                for (int i = 0; i < 4; i++)
                {
                    double qx = c + ((i & 1) == 0 ? 0.25 : 0.75);
                    double qy = r + ((i & 2) == 0 ? 0.25 : 0.75);
                    double at = SierpPlace(qx, qy, top, baseY, half, cx);
                    if (at < 0) continue;
                    any = true;
                    first = Math.Min(first, at);
                }
                if (any) rank[r * f.Cols + c] = (float)first;
            }
        }
        marks[0] = Math.Clamp((int)Math.Floor(cx / 2.0) + (int)Math.Floor((top + 1) / 2.0) * f.Cols, 0, n - 1);
        marks[1] = Math.Clamp((int)Math.Floor((cx - half + 1) / 2.0) + (int)Math.Floor((baseY - 1) / 2.0) * f.Cols, 0, n - 1);
        marks[2] = Math.Clamp((int)Math.Floor((cx + half - 1) / 2.0) + (int)Math.Floor((baseY - 1) / 2.0) * f.Cols, 0, n - 1);
        _sierpRank = rank;
        _sierpMarks = marks;
        _cacheCols = f.Cols;
        _cacheRows = f.Rows;
    }

    private void BuildSierpinskiFirst(in Frame f, int cycle)
    {
        int n = f.Cols * f.Rows;
        var first = _sierpFirst;
        if (first is null || first.Length != n) first = new int[n];
        int points = SierpPoints;
        Array.Fill(first, points - 1);
        double top = 1, baseY = f.Rows - 2;
        double half = Math.Max(1, (baseY - top) / Math.Sin(Math.PI / 3));
        double cx = f.Cols / 2.0;
        Span<double> cxs = stackalloc double[3];
        cxs[0] = cx;
        cxs[1] = cx - half;
        cxs[2] = cx + half;
        Span<double> cys = stackalloc double[3];
        cys[0] = top;
        cys[1] = baseY;
        cys[2] = baseY;
        uint state = unchecked((uint)(cycle * 977 + 31));        double rx = cxs[(int)(NextMulberry(ref state) * 3)];
        double ry = cys[(int)(NextMulberry(ref state) * 3)];
        for (int k = 0; k < points; k++)
        {
            int ci = (int)(NextMulberry(ref state) * 3);
            rx = (rx + cxs[ci]) / 2;
            ry = (ry + cys[ci]) / 2;
            int cell = (int)Math.Floor(rx) + (int)Math.Floor(ry) * f.Cols;
            if ((uint)cell >= (uint)n) continue;
            if (first[cell] > k) first[cell] = k;
        }
        _sierpFirst = first;
        _sierpCycle = cycle;
    }

    private static double NextMulberry(ref uint s)
    {
        unchecked
        {
            s += 0x6d2b79f5u;
            uint t = (s ^ (s >> 15)) * (1u | s);
            t = (t + (t ^ (t >> 7)) * (61u | t)) ^ t;
            return (t ^ (t >> 14)) / 4294967296.0;
        }
    }

    private void SceneSierpinski(in Frame f)
    {
        EnsureSierpinski(in f);
        ClearGrid();
        int n = f.Cols * f.Rows;
        var rank = _sierpRank!;
        var marks = _sierpMarks!;
        double u = f.T + SierpStart;
        int cycle = (int)Math.Floor(u / SierpCycle);
        if (cycle != _sierpCycle) BuildSierpinskiFirst(in f, cycle);
        double tau = u - cycle * SierpCycle;
        int shown = tau >= SierpFill ? SierpPoints : (int)Math.Floor(60 * tau + SierpScale[0] * (Math.Exp(tau) - 1));
        double gone = tau <= SierpHold ? 0 : (tau - SierpHold) / (SierpClear - SierpHold);
        bool marked = tau < SierpFill || tau >= SierpClear;
        var first = _sierpFirst!;
        const string ramp = ".:+*#%@";

        for (int i = 0; i < n; i++)
        {
            if (rank[i] < 0 || rank[i] < gone) continue;
            if (first[i] >= shown) continue;
            int age = shown - first[i];
            double lv = age < 40 ? 0.95 : age < 400 ? 0.7 : 0.5;
            char g = ramp[(int)Math.Min(ramp.Length - 1, 1 + (age < 60 ? 5 : age < 900 ? 3 : 1))];
            Put(i % f.Cols, i / f.Cols, g, lv);
        }
        if (marked)
        {
            foreach (int m in marks)
                Put(m % f.Cols, m / f.Cols, '.', 0.55);
        }
    }

    // =====================================================================
    //  Интерференция — порт wave-interference.ts: две «ложки» в круглой
    //  ванне, там где волны гасят друг друга — спокойные веера.
    // =====================================================================

    private void SceneWaveInterference(in Frame f)
    {
        ClearGrid();
        const string ramp = " .:=*#";
        const int Calm = 2;
        const double Period = 1;
        double lam = Math.Max(3, f.Rows * 0.2);
        double k = 2 * Math.PI / lam;
        double cx = f.Cols / 4.0, cy = f.Rows / 2.0;
        double A = Math.Max(2, cx - 0.6), B = Math.Max(2, cy - 0.4);
        double w = 2 * Math.PI * f.T / Period;
        double half = Math.Min(B - 1.5, lam * 2.2 * (1 + 0.2 * Math.Sin(2 * Math.PI * f.T / 30)) / 2);
        half = Math.Max(0.5, half);
        double tilt = 0.25 * Math.Sin(2 * Math.PI * f.T / 45);
        double s0x = cx - half * Math.Sin(tilt), s1x = cx + half * Math.Sin(tilt);
        double s0y = cy - half * Math.Cos(tilt), s1y = cy + half * Math.Cos(tilt);
        int nRamp = ramp.Length;

        for (int r = 0; r < f.Rows; r++)
        {
            for (int c = 0; c < f.Cols; c++)
            {
                double x = (c + 0.5) / 2.0, y = r + 0.5;
                double q = Math.Sqrt(Math.Pow((x - cx) / A, 2) + Math.Pow((y - cy) / B, 2));
                if (q >= 1) continue;
                double d1 = Math.Sqrt((x - s0x) * (x - s0x) + (y - s0y) * (y - s0y));
                double d2 = Math.Sqrt((x - s1x) * (x - s1x) + (y - s1y) * (y - s1y));
                double a1 = 1 / Math.Sqrt(1 + d1 * 0.1), a2 = 1 / Math.Sqrt(1 + d2 * 0.1);
                double calm = Math.Min(1, (1 - q) / 0.2);
                double h = (a1 * Math.Cos(k * d1 - w) + a2 * Math.Cos(k * d2 - w)) / (a1 + a2) * calm * calm * (3 - 2 * calm);
                int i = h < 0 ? (int)Math.Round(Calm * (1 + h)) : (int)Math.Round(Calm + (nRamp - 1 - Calm) * h);
                i = Math.Clamp(i, 0, nRamp - 1);
                if (ramp[i] == ' ') continue;
                Put(c, r, ramp[i], 0.2 + 0.8 * i / (nRamp - 1.0));
            }
        }
        for (int i = 0; i < 2; i++)
        {
            int c = (int)Math.Floor((i == 0 ? s0x : s1x) * 2);
            int r = (int)Math.Floor(i == 0 ? s0y : s1y);
            Put(c, r, 'O', 1.0);
            Put(c - 1, r, ' ', 0);
            Put(c + 1, r, ' ', 0);
        }
    }

    // =====================================================================
    //  Хладни — порт chladni.ts: песок на пластинке собирается на узловых
    //  линиях моды cos(nπx)cos(mπy) ± cos(mπx)cos(nπy); моды сменяются.
    // =====================================================================

    private static readonly int[][] ChladniModes =
    {
        new[] { 1, 3, -1 }, new[] { 1, 5, -1 }, new[] { 3, 5, -1 }, new[] { 3, 7, -1 },
        new[] { 5, 7, -1 }, new[] { 3, 7, 1 }, new[] { 3, 5, 1 }, new[] { 1, 5, 1 },
    };

    private static double ChladniWave(int n, int m, int s, double x, double y)
    {
        double a = Math.Cos(n * Math.PI * x), b = Math.Cos(m * Math.PI * y);
        double c = Math.Cos(m * Math.PI * x), d = Math.Cos(n * Math.PI * y);
        return a * b + s * c * d;
    }

    private void EnsureChladni(in Frame f)
    {
        if (_chladniMarks is not null && _cacheCols == f.Cols && _cacheRows == f.Rows) return;
        int ic = Math.Max(6, f.Cols - 2), ir = Math.Max(6, f.Rows - 2);
        var marksAll = new char[ChladniModes.Length][];
        for (int mi = 0; mi < ChladniModes.Length; mi++)
        {
            var mode = ChladniModes[mi];
            var marks = new char[ic * ir];
            for (int r = 0; r < ir; r++)
            {
                for (int c = 0; c < ic; c++)
                {
                    double x = (c + 0.5) / ic, y = (r + 0.5) / ir;
                    double v = ChladniWave(mode[0], mode[1], mode[2], x, y);
                    double vr = c + 1 < ic ? ChladniWave(mode[0], mode[1], mode[2], (c + 1.5) / ic, y) : v;
                    double vd = r + 1 < ir ? ChladniWave(mode[0], mode[1], mode[2], x, (r + 1.5) / ir) : v;
                    bool crossR = c + 1 < ic && v * vr < 0;
                    bool crossD = r + 1 < ir && v * vd < 0;
                    marks[r * ic + c] = crossR && crossD ? '+' : crossR ? '|' : crossD ? '-' : Math.Abs(v) < 0.10 ? '.' : ' ';
                }
            }
            marksAll[mi] = marks;
        }
        _chladniMarks = marksAll;
        _chladniIC = ic;
        _chladniIR = ir;
        _cacheCols = f.Cols;
        _cacheRows = f.Rows;
    }

    private int _chladniIC, _chladniIR;

    private void SceneChladni(in Frame f)
    {
        EnsureChladni(in f);
        ClearGrid();
        const double Move = 2.8, Start = 4 * 5.0 - 0.2;
        int ic = _chladniIC, ir = _chladniIR;
        int ox = (f.Cols - ic) / 2, oy = (f.Rows - ir) / 2;
        if (ox < 0) ox = 0;
        if (oy < 0) oy = 0;
        double tt = Start + f.T;
        int n = (int)Math.Floor(tt / 5.0);
        double tau = tt - n * 5.0;
        int k = ((n % ChladniModes.Length) + ChladniModes.Length) % ChladniModes.Length;
        int prev = ((k - 1) + ChladniModes.Length) % ChladniModes.Length;
        bool moving = tau < Move;

        // Рамка пластинки.
        for (int c = 0; c < ic; c++)
        {
            PutIfEmpty(ox + c, oy - 1, '-', 0.35);
            PutIfEmpty(ox + c, oy + ir, '-', 0.35);
        }
        for (int r = 0; r < ir; r++)
        {
            PutIfEmpty(ox - 1, oy + r, '|', 0.35);
            PutIfEmpty(ox + ic, oy + r, '|', 0.35);
        }
        PutIfEmpty(ox - 1, oy - 1, '+', 0.35);
        PutIfEmpty(ox + ic, oy - 1, '+', 0.35);
        PutIfEmpty(ox - 1, oy + ir, '+', 0.35);
        PutIfEmpty(ox + ic, oy + ir, '+', 0.35);

        var now = _chladniMarks![k];
        var was = _chladniMarks[prev];
        for (int r = 0; r < ir; r++)
        {
            for (int c = 0; c < ic; c++)
            {
                int i = r * ic + c;
                char g = now[i];
                double lv;
                if (moving)
                {
                    // Песок пересыпается: старые линии гаснут, новые проступают.
                    double ph = Clamp01((tau - 0.1) / (Move - 0.3));
                    if (g != ' ')
                    {
                        lv = 0.35 + 0.6 * ph;
                        PutIfEmpty(ox + c, oy + r, g, lv);
                    }
                    else
                    {
                        char old = was[i];
                        if (old != ' ' && Hash01(c, r, (int)(f.T * 3)) > ph * 0.9)
                            PutIfEmpty(ox + c, oy + r, old, 0.4 - 0.25 * ph);
                    }
                }
                else if (g != ' ')
                {
                    lv = g == '+' ? 0.95 : 0.75;
                    PutIfEmpty(ox + c, oy + r, g, lv);
                    // Россыпь зерна рядом с линией.
                    if (Hash01(c, r, 7) > 0.86) PutIfEmpty(ox + c, oy + r + (Hash01(c, r, 9) > 0.5 ? 1 : -1), '.', 0.4);
                }
            }
        }
    }

    // =====================================================================
    //  Туннель — порт tunnel.ts: полёт по плиточному туннелю с изгибом,
    //  стенки спирально проворачиваются, даль тонет в тумане.
    // =====================================================================

    private void EnsureTunnel(in Frame f)
    {
        int w = f.Cols + 1, h = f.Rows + 1;
        if (_tunU is not null && _tunW == w && _tunH == h) return;
        _tunW = w;
        _tunH = h;
        int n = w * h;
        _tunU = new float[n];
        _tunV = new float[n];
        _tunZ = new float[n];
        _tunL = new float[n];
    }

    private static double TunnelWrap(double x) => x - Math.Floor(x);

    private static double TunnelWave(double x, double w)
    {
        return (2 * (Math.Abs(TunnelWrap((x - w / 2) / 2) - 0.5) - Math.Abs(TunnelWrap((x + w / 2) / 2) - 0.5))) / w;
    }

    private static double TunnelRidge(double x, double g) => Math.Floor(x + g) * 2 * g + Math.Min(TunnelWrap(x + g), 2 * g);

    private static double TunnelPulse(double x, double w, double g) => (TunnelRidge(x + w / 2, g) - TunnelRidge(x - w / 2, g)) / w;

    private void SceneTunnel(in Frame f)
    {
        EnsureTunnel(in f);
        ClearGrid();
        const string ramp = " .,:;-=+*#%@";
        double F = Math.Max(8.0, f.Cols / 3.55);
        const double Around = 10, Along = 0.55, Dim = 0.35, Mortar = 0.1, Gap = 0.07, Speed = 2.4, Twist = 0.06, Fog = 2.8, Bend = 3, Key = 0.12, Sharp = 0.7;
        int W = _tunW, H = _tunH;
        var U = _tunU!; var V = _tunV!; var Z = _tunZ!; var L = _tunL!;
        const double TAU = 2 * Math.PI;
        double ax = 0.42 * Math.Sin(f.T * 0.55), ay = 0.26 * Math.Sin(f.T * 0.9 + 1);
        double spin = f.T * 0.06;

        for (int r = 0; r < H; r++)
        {
            for (int c = 0; c < W; c++)
            {
                double sx = (c + 0.5 - f.Cols / 2.0) / F;
                double sy = -((r + 0.5 - f.Rows / 2.0) * 2) / F;
                double z = 1 / Math.Max(1e-3, Math.Sqrt(sx * sx + sy * sy));
                double dx = sx, dy = sy;
                for (int it = 0; it < 4; it++)
                {
                    // 1 - exp(-z/Bend) без экспоненты: рациональная аппроксимация
                    double q = z / Bend;
                    double lean = 1 - 1 / (1 + q + 0.5 * q * q);
                    dx = sx - ax * lean;
                    dy = sy - ay * lean;
                    z = Math.Min(60, 1 / Math.Max(1e-3, Math.Sqrt(dx * dx + dy * dy)));
                }
                int k = c + r * W;
                U[k] = (float)((Math.Atan2(dy, dx) / TAU + spin + z * Twist) * Around);
                V[k] = (float)(z * Along + f.T * Speed * Along);
                Z[k] = (float)z;
                L[k] = (float)(Math.Exp(-z / Fog) * (1 - Key + Key * (dx - dy) * z * Math.Sqrt(0.5)));
            }
        }
        double turn(double d) => d - Around * Math.Round(d / Around);
        int nRamp = ramp.Length;

        for (int r = 0; r < f.Rows; r++)
        {
            for (int c = 0; c < f.Cols; c++)
            {
                int k = c + r * W;
                double z = Z[k];
                double wu = Sharp * Math.Max(Math.Max(Math.Abs(turn(U[k + 1] - U[k])), Math.Abs(turn(U[k + W] - U[k]))), 0.01);
                double wv = Sharp * Math.Max(Math.Max(Math.Abs(V[k + 1] - V[k]), Math.Abs(V[k + W] - V[k])), 0.01);
                double light = 0.5 - 0.5 * TunnelWave(U[k], wu) * TunnelWave(V[k], wv);
                double gu = Math.Min(Gap, z * Around / (4 * Math.PI * F));
                double gv = Math.Min(Gap, z * z * Along / F);
                double mortar = 1 - (1 - TunnelPulse(U[k], wu, gu)) * (1 - TunnelPulse(V[k], wv, gv));
                double b = ((Dim + (1 - Dim) * light) * (1 - mortar) + Mortar * mortar) * L[k] * 1.25;
                double bn = b <= 0 ? 0 : b * Math.Sqrt(Math.Sqrt(b)); // b^0.75 вместо Pow(b, 0.8)
                int i = Math.Min(nRamp - 1, (int)Math.Round(bn * (nRamp - 1)));
                if (i <= 0) continue;
                Put(c, r, ramp[i], 0.15 + 0.85 * i / (nRamp - 1.0));
            }
        }
    }

    // =====================================================================
    //  РотоZoomer — порт rotozoomer.ts: кирпичная стена с фасками, крутится
    //  и звенит масштабом вокруг центра; кирпичи со сдвигом через ряд.
    // =====================================================================

    private static readonly double[] RotoCut = { 0.12, 0.44, 0.78, 0.93 };
    private static readonly double[] RotoEdge = { 1, 0.86, 0.3, 0.22 };

    private static readonly double[] RotoSx = { -0.25, 0.25, -0.25, 0.25 };
    private static readonly double[] RotoSy = { -1.0, -1.0, 1.0, 1.0 };

    private void SceneRotozoomer(in Frame f)
    {
        ClearGrid();
        const string shades = " .:+#@";
        const double P = 16, M = 0.085, B = 0.15, Face = 0.66, MortarLevel = 0.02;
        const double W = 2 * Math.PI / P;

        double th = W * f.T + 0.08;
        double a = th - 0.14 * Math.Sin(4 * th);
        double L = (f.Cols / 64.0) * 13 * Math.Exp(0.25 * Math.Cos(2 * W * f.T));
        double ca = Math.Cos(a) / L, sa = Math.Sin(a) / L;
        double u0 = 4 * f.T / P + 0.7 * Math.Sin(W * f.T) + 0.35;
        double v0 = 2 * f.T / P + 0.7 * Math.Cos(W * f.T) - 0.2;

        for (int r = 0; r < f.Rows; r++)
        {
            double y = (r + 0.5 - f.Rows / 2.0) * 2;
            for (int c = 0; c < f.Cols; c++)
            {
                double x = c + 0.5 - f.Cols / 2.0;
                double v = 0;
                for (int s = 0; s < 4; s++)
                {
                    double px = x + RotoSx[s], py = y + RotoSy[s];
                    double uu = px * ca + py * sa + u0;
                    double vv = py * ca - px * sa + v0;
                    int iv = (int)Math.Floor(vv);
                    double xx = uu + (iv & 1);
                    double lx = xx - 2 * Math.Floor(xx / 2) - M, ly = vv - iv - M;
                    double w = 2 - 2 * M, h = 1 - 2 * M;
                    double tex;
                    if (lx < 0 || ly < 0 || lx > w || ly > h) tex = MortarLevel;
                    else
                    {
                        double e = Math.Min(Math.Min(ly, lx), Math.Min(w - lx, h - ly));
                        if (e > B) tex = Face;
                        else tex = RotoEdge[e == ly ? 0 : e == lx ? 1 : e == w - lx ? 2 : 3];
                    }
                    v += tex;
                }
                v /= 4;
                int idx = 0;
                while (idx < 4 && v > RotoCut[idx]) idx++;
                if (shades[idx] == ' ') continue;
                Put(c, r, shades[idx], idx / 4.0);
            }
        }
    }

    // =====================================================================
    //  Аврора — порт aurora.ts: занавес света над ельником, яркий нижний
    //  край рябит, лучи уходят вверх и гаснут, звёзды мигают.
    // =====================================================================

    private void SceneAurora(in Frame f)
    {
        ClearGrid();
        const string ramp = " .:!|I";
        double ridge = f.Rows * 0.88;
        double hemBase = f.Rows * 0.52;
        double hs = Math.Max(0.8, f.Rows / 20.0); // масштаб «строчных» величин под сетку
        int nRamp = ramp.Length;

        for (int c = 0; c < f.Cols; c++)
        {
            double x = c + 0.5;
            double y0 = hemBase + 1.2 * hs * Math.Sin(x * 0.12 + f.T * 0.35) + 0.55 * hs * Math.Sin(x * 0.31 - f.T * 0.7 + 1);
            double slope = 1.2 * hs * 0.12 * Math.Cos(x * 0.12 + f.T * 0.35) + 0.55 * hs * 0.31 * Math.Cos(x * 0.31 - f.T * 0.7 + 1);
            double lit = (0.9 + 0.5 * Ease(Noise(x * 0.07 - f.T * 0.25, 3.3, 5))) * (1 + 0.9 * Math.Min(1, Math.Abs(slope) * 2));
            double ray = Ease(Math.Min(1, Math.Max(0, (Noise(x * 0.9 - f.T * 1.4, 7 + f.T * 0.3, 9) - 0.18) / 0.42)));
            double height = (1.2 + 6.2 * ray * (0.6 + 0.6 * Noise(x * 0.12 + f.T * 0.15, 11, 13))) * hs;

            for (int r = 0; r < f.Rows; r++)
            {
                double d = y0 - (r + 0.5);
                double hemW = d > 0 ? 0.6 * hs : 0.35 * hs;
                double hem = Math.Exp(-Math.Pow(Math.Max(0, Math.Abs(d) - 0.5 * hs) / hemW, 2));
                double v = Math.Max(hem, d >= 0
                    ? (0.28 + 0.72 * ray) * Math.Pow(Math.Max(0, 1 - d / Math.Max(0.5, height)), 1.3)
                    : Math.Exp(d / (1.5 * hs)) * (0.4 + 0.4 * ray));
                double b = lit * v - 0.06;
                if (b <= 0) continue;
                double gg = Clamp01(b * 1.35);
                int gi = Math.Min(nRamp - 1, 1 + (int)Math.Floor(gg * (nRamp - 2)));
                Put(c, r, ramp[gi], 0.3 + 0.7 * gg);
            }
        }

        // Ельник: только кромка и контуры ёлок — силуэт, а не заливка.
        int iridge = Math.Min(f.Rows - 1, (int)Math.Floor(ridge));
        for (int c = 0; c < f.Cols; c++)
        {
            double edge = Math.Sin(c * 0.13 + 1) > 0.3 ? 0.0 : 1.0;
            bool crest = edge > 0.5;
            Put(c, iridge, crest ? '#' : '_', 0.24);
            // Ёлка: 2–4 яруса, только контур.
            int tall = 2 + (int)(Hash01(c, 1, 5) * 3);
            if (Hash01(c, 2, 5) > 0.45)
            {
                for (int k = 0; k < tall; k++)
                {
                    int r = iridge - tall + k;
                    int half = 1 + (k >> 1);
                    if (r < 0) continue;
                    for (int dc = -half + 1; dc <= half; dc++)
                    {
                        int cc = c + dc;
                        if ((uint)cc >= (uint)f.Cols) continue;
                        char g = dc == -half + 1 ? '/' : dc == half ? '\\' : ' ';
                        if (g == ' ') continue;
                        Put(cc, r, g, 0.26 + k * 0.04);
                    }
                }
            }
        }

        // Звёзды.
        for (int i = 0; i < 40; i++)
        {
            int c = Hash(i, 1, 17) % f.Cols;
            int r = Hash(i, 2, 19) % Math.Max(1, (int)hemBase);
            double tw = Math.Sin(f.T * (0.3 + Hash01(i, 3, 21) * 1.1) * Math.Tau + Hash01(i, 4, 23) * Math.Tau);
            if (tw > 0.3) PutIfEmpty(c, r, Hash(i, 5, 25) % 5 == 0 ? '+' : '.', 0.4);
        }
    }

    // =====================================================================
    //  Дождь — порт rain.ts: косой дождь в три глубины над землёй, лужи,
    //  короны брызг на земле и кольца на воде.
    // =====================================================================

    private static readonly double[][] RainPuddles =
    {
        new[] { 0.70, 0.68, 6.0, 0.7 }, new[] { 0.27, 0.78, 10.0, 1.6 }, new[] { 0.69, 0.93, 14.0, 1.6 },
    };

    private static readonly double[][] RainLayers =
    {
        new[] { 46.0, 11.0, 1.0, 0.60, 0.70, 44.0 }, // 44 = ','
        new[] { 30.0, 19.0, 2.0, 0.70, 0.85, 47.0 }, // 47 = '/'
        new[] { 16.0, 30.0, 4.0, 0.85, 1.00, 124.0 }, // 124 = '|'
    };

    private void SceneRain(in Frame f)
    {
        ClearGrid();
        double horizon = f.Rows * 0.55;
        int ihor = Math.Min(f.Rows - 1, (int)Math.Floor(horizon));
        var pool = _scratch;
        Array.Fill(pool, -1f);

        // Земля: горизонт и редкий сор.
        for (int c = 0; c < f.Cols; c++) Put(c, ihor, '_', 0.22);
        for (int r = ihor + 1; r < f.Rows; r++)
        {
            for (int c = 0; c < f.Cols; c++)
            {
                double h = Hash01(r * f.Cols + c, 3, 5);
                double near = (r - ihor) / Math.Max(1.0, f.Rows - ihor);
                if (h < 0.035) Put(c, r, near > 0.5 && h < 0.012 ? '`' : '.', 0.18);
            }
        }

        // Лужи — плоские овалы в перспективе.
        for (int p = 0; p < RainPuddles.Length; p++)
        {
            double pcx = RainPuddles[p][0] * f.Cols, pcy = RainPuddles[p][1] * f.Rows, prx = RainPuddles[p][2], pry = RainPuddles[p][3];
            for (int r = (int)Math.Floor(pcy - pry); r <= (int)Math.Ceiling(pcy + pry); r++)
            {
                double v = (r + 0.5 - pcy) / pry;
                if (Math.Abs(v) >= 1) continue;
                double w = prx * Math.Sqrt(1 - v * v);
                int a = (int)Math.Round(pcx - w + (Hash01(r, p, 20) - 0.5) * 2.5);
                int b = (int)Math.Round(pcx + w + (Hash01(r, p, 30) - 0.5) * 2.5);
                for (int c = Math.Max(0, a); c < Math.Min(f.Cols, b); c++)
                {
                    if ((uint)r >= (uint)f.Rows) continue;
                    Put(c, r, '-', 0.3);
                    pool[r * f.Cols + c] = p;
                }
            }
        }

        // Три слоя капель: дальний — запятые, ближний — жирные штрихи.
        for (int li = 0; li < RainLayers.Length; li++)
        {
            int count = (int)RainLayers[li][0];
            double speed = RainLayers[li][1];
            int len = (int)RainLayers[li][2];
            double from = RainLayers[li][3] * f.Rows, to = RainLayers[li][4] * f.Rows;
            char glyph = (char)(int)RainLayers[li][5];
            double cycle = (to + len) / speed + 0.6;
            for (int i = 0; i < count; i++)
            {
                double tt = f.T + Hash01(i, li * 3, 7) * cycle;
                double k = Math.Floor(tt / cycle);
                double u = tt - k * cycle;
                int id = i * 977 + (int)k * 13 + li;
                int land = (int)Math.Floor(from + (to - from) * Hash01(id, 1, 9));
                int lx = (int)Math.Floor(Hash01(id, 2, 11) * (f.Cols + 2)) - 1;
                double head = -len + speed * u;
                if (head < land)
                {
                    for (int j = 0; j < len; j++)
                    {
                        int r = (int)Math.Floor(head) - j;
                        int c = lx + (land - r);
                        if (r < 0 || r >= land || (uint)c >= (uint)f.Cols || r == ihor || r >= f.Rows) continue;
                        if (pool[r * f.Cols + c] >= 0) continue;
                        Put(c, r, glyph, 0.3 + 0.2 * li);
                    }
                    continue;
                }

                // Капля упала: брызги на земле или кольцо в луже.
                double age = (head - land) / speed;
                if ((uint)lx >= (uint)f.Cols || land < 0 || land >= f.Rows) continue;
                int pk = lx + land * f.Cols;
                if (pool[pk] >= 0)
                {
                    double life = li == 0 ? 0.35 : li == 1 ? 0.6 : 0.85;
                    if (age > life) continue;
                    int dd = (int)Math.Floor(age / life * (2 + 3 * li));
                    if (dd == 0) Put(lx, land, 'o', 0.75);
                    else
                    {
                        int cl = lx - dd, cr = lx + dd;
                        if ((uint)cl < (uint)f.Cols && (uint)cr < (uint)f.Cols && pool[land * f.Cols + cl] >= 0 && pool[land * f.Cols + cr] >= 0)
                        {
                            Put(cl, land, '(', 0.5);
                            Put(cr, land, ')', 0.5);
                        }
                    }
                    continue;
                }
                if (li == 0)
                {
                    if (age < 0.1) Put(lx, land, '.', 0.4);
                }
                else if (li == 1)
                {
                    if (age < 0.08) Put(lx, land, 'v', 0.55);
                    else if (age < 0.22) { Put(lx - 1, land, '.', 0.5); Put(lx + 1, land, '.', 0.5); }
                }
                else if (age < 0.09)
                {
                    Put(lx - 1, land - 1, '\\', 0.8);
                    Put(lx, land - 1, '|', 0.8);
                    Put(lx + 1, land - 1, '/', 0.8);
                    Put(lx, land, '.', 0.7);
                }
                else if (age < 0.2) { Put(lx - 2, land - 1, '\'', 0.6); Put(lx + 2, land - 1, '\'', 0.6); }
                else if (age < 0.32) { Put(lx - 2, land, '.', 0.45); Put(lx + 2, land, '.', 0.45); }
            }
        }
    }

    // =====================================================================
    //  Светлячки — порт fireflies.ts: ночной луг, камыши, месяц и тучи
    //  светлячков; вспышка бежит от края к краю, потом у каждого свой такт.
    // =====================================================================

    private static readonly string[] FireflyMoon =
    {
        "   _.._", " .' .-'", "/  /", "|  |", "\\  \\", " `._`-.",
    };

    private static readonly string[] FireflyTrees =
    {
        "                  .-.                         _",
        "     .-.   .--. .'   `.  .-.       .--.    .-' `-.   .-.",
        "__.-'   `-'    `       `-'   `-.__.'    `--'      `-'   `-._",
    };

    private const double FireflyWave = 11, FireflySpeed = 13, FireflyStart = 2.4;

    private void SceneFireflies(in Frame f)
    {
        ClearGrid();
        int ground = (int)(f.Rows * 0.94);
        int horizon = (int)(f.Rows * 0.44);
        double s = FireflyWave * 3 + FireflyStart + f.T;

        // Небо: звёзды, месяц, дальний лес.
        for (int i = 0; i < 16; i++)
        {
            int r = Hash(i, 1, 5) % Math.Max(1, (int)(f.Rows * 0.28));
            int c = Hash(i, 2, 7) % Math.Max(1, f.Cols);
            double p = Hash01(i, 3, 9);
            Put(c, r, p < 0.25 && Math.Sin(f.T * 1.3 + p * 50) > 0.3 ? '+' : '.', 0.35);
        }
        for (int i = 0; i < FireflyMoon.Length; i++)
        {
            int r = 1 + i;
            for (int j = 0; j < FireflyMoon[i].Length; j++)
            {
                char ch = FireflyMoon[i][j];
                if (ch == ' ') continue;
                Put((int)(f.Cols - 12) + j, r, ch, 0.85);
            }
        }
        for (int i = 0; i < FireflyTrees.Length; i++)
        {
            int r = horizon - 3 + i;
            for (int j = 0; j < FireflyTrees[i].Length; j++)
            {
                char ch = FireflyTrees[i][j];
                if (ch == ' ' || r < 0 || r >= f.Rows) continue;
                Put(j, r, ch, 0.4);
            }
        }
        if (ground < f.Rows) for (int c = 0; c < f.Cols; c++) Put(c, ground, '_', 0.3);

        // Камыши: тучки с веером травинок, качаются.
        for (double x = 2 + Hash01(0, 1, 3) * 3; x < f.Cols - 2; x += 4 + Hash01((int)x, 2, 5) * 7)
        {
            int c = (int)Math.Floor(x);
            int h = 2 + (int)(Hash01(c, 3, 5) * 4);
            double ph = x * 0.23;
            double sway = 0.6 * Math.Sin(s * 0.8 - ph);
            int lean = Hash01(c, 4, 7) < 0.5 ? -1 : 1;
            double px = c + 0.5;
            for (int k = 1; k <= h; k++)
            {
                double xx = c + 0.5 + lean * k + sway * Math.Pow(k / (double)h, 2);
                double dx = xx - px;
                int cc = (int)Math.Floor(xx);
                if ((uint)cc < (uint)f.Cols) Put(cc, ground - k, dx > 0.5 ? '/' : dx < -0.5 ? '\\' : '|', 0.38);
                px = xx;
            }
        }

        // Светлячки: путь — несколько медленных волн, вспышка бежит от края.
        int count = 44;
        double W = FireflyWave;
        for (int i = 0; i < count; i++)
        {
            double fx = 3 + Hash01(i, 1, 11) * (f.Cols - 6);
            double fy = f.Rows * 0.5 + Hash01(i, 2, 13) * (f.Rows * 0.28);
            double w0 = 0.05 + Hash01(i, 3, 15) * 0.08;
            double w1 = 0.11 + Hash01(i, 4, 17) * 0.1;
            double w2 = 0.07 + Hash01(i, 5, 19) * 0.08;
            double p0 = Hash01(i, 6, 21) * Math.Tau;
            double p1 = Hash01(i, 7, 23) * Math.Tau;
            double p2 = Hash01(i, 8, 25) * Math.Tau;
            double posX = fx + 6 * Math.Sin(w0 * s + p0) + 2.5 * Math.Sin(w1 * s + p1);
            double posY = fy + 1.4 * Math.Sin(w2 * s + p2) + 0.6 * Math.Sin(w1 * 1.7 * s + p0);
            // Опорная точка волны — самый крайний светлячок.
            int w = (int)Math.Floor(s / W);
            double originX = w % 2 == 0 ? double.MaxValue : double.MinValue;
            for (int j = 0; j < count; j++)
            {
                double ox = 3 + Hash01(j, 1, 11) * (f.Cols - 6);
                double oy = f.Rows * 0.5 + Hash01(j, 2, 13) * (f.Rows * 0.28);
                double jx = ox + 6 * Math.Sin((0.05 + Hash01(j, 3, 15) * 0.08) * w * W + Hash01(j, 6, 21) * Math.Tau)
                    + 2.5 * Math.Sin((0.11 + Hash01(j, 4, 17) * 0.1) * w * W + Hash01(j, 7, 23) * Math.Tau);
                if (w % 2 == 0) originX = Math.Min(originX, jx);
                else originX = Math.Max(originX, jx);
            }
            double arrival = w * W + Math.Sqrt((posX - originX) * (posX - originX) + 4 * (posY - fy) * (posY - fy)) / FireflySpeed;
            double rate = 1.0 / (5 + 3.5 * Hash01(7 + i, w, 27));
            if (s < arrival) arrival -= W;
            double ph = (s - arrival) * rate;
            double v = ph < 0 ? 0 : FireflyGlow(ph - Math.Floor(ph));
            if (v <= 0.05) continue;
            int c = (int)Math.Floor(posX), r = (int)Math.Floor(posY);
            LightFirefly(c, r, v, f.Cols, horizon, ground, Math.Max(1.0, f.Rows / 22.0));
            // След: там, где было ярче чуть раньше.
            for (int k = 1; k <= 4; k++)
            {
                double oldPh = (s - k * 0.3 - arrival) * rate;
                double old = oldPh < 0 ? 0 : FireflyGlow(oldPh - Math.Floor(oldPh));
                if (old <= v) continue;
                double ox = fx + 6 * Math.Sin(w0 * (s - k * 0.3) + p0) + 2.5 * Math.Sin(w1 * (s - k * 0.3) + p1);
                double oy = fy + 1.4 * Math.Sin(w2 * (s - k * 0.3) + p2) + 0.6 * Math.Sin(w1 * 1.7 * (s - k * 0.3) + p0);
                int oc = (int)Math.Floor(ox), orr = (int)Math.Floor(oy);
                if (orr >= horizon && orr < ground) PutIfEmpty(oc, orr, '.', 0.25 * old);
            }
        }
    }

    private static double FireflyGlow(double ph)
    {
        return ph < 0.04 ? ph / 0.04 : Math.Exp(-(ph - 0.04) / 0.13);
    }

    private static readonly int[][] FireflyHalo =
    {
        new[] { 0, 0, 100 }, new[] { -1, 0, 45 }, new[] { 1, 0, 45 },
        new[] { -2, 0, 13 }, new[] { 2, 0, 13 }, new[] { 0, -1, 16 }, new[] { 0, 1, 16 },
    };

    private void LightFirefly(int c, int r, double v, int cols, int horizon, int ground, double hs)
    {
        foreach (var h in FireflyHalo)
        {
            int cc = c + (int)Math.Round(h[0] * hs);
            int rr = r + (int)Math.Round(h[1] * hs);
            if (cc < 0 || cc >= cols || rr < horizon || rr >= ground) continue;
            double k = v * h[2] / 100.0;
            if (k < 0.07) continue;
            char g = k >= 0.6 ? '*' : k >= 0.34 ? '+' : '.';
            if (_glyphs[rr * _cols + cc] == ' ') Put(cc, rr, g, 0.35 + 0.65 * Math.Min(1, k));
        }
    }

    // =====================================================================
    //  Медуза — порт jellyfish.ts: лунная медуза плывёт вверх, колокол
    //  сжимается, щупальца опаздывают, вокруг дрейфуют искры планктона.
    // =====================================================================

    private const double JellyP = 2.2, JellySQ = 0.28;

    private static double JellyPhase(double tt) => ((tt % JellyP) + JellyP) % JellyP / JellyP;

    private static double JellySqueeze(double tt)
    {
        double p = JellyPhase(tt);
        return p < JellySQ ? Ease(p / JellySQ) : 1 - Ease((p - JellySQ) / (1 - JellySQ));
    }

    private static double JellyLift(double tt)
    {
        double p = JellyPhase(tt);
        return p < 0.4 ? Ease(p / 0.4) : 1 - Ease((p - 0.4) / 0.6);
    }

    private (double C, double X, double Y, double Half) JellyRim(in Frame f, double tt)
    {
        double c = JellySqueeze(tt);
        double x = f.Cols / 2.0 + 1.5 * Math.Sin(2 * Math.PI * tt / (5 * JellyP));
        double y = f.Rows * 0.42 - 0.8 * c - 1.4 * JellyLift(tt);
        double half = (f.Rows * 0.5 - 2.6 * c) * (1 - 0.3 * c);
        return (c, x, y, half);
    }

    private static double JellyTravel(double tt)
    {
        double k = Math.Floor(tt / JellyP), p = JellyPhase(tt);
        return 0.9 * tt + 2.4 * (k + (p < JellySQ ? 0.8 * Ease(p / JellySQ) : 0.8 + 0.2 * (p - JellySQ) / (1 - JellySQ)));
    }

    private void SceneJellyfish(in Frame f)
    {
        ClearGrid();
        const string ramp = " .::=+*#%@";
        int nRamp = ramp.Length;

        double D = JellyTravel(f.T);
        // Планктон.
        for (int i = 0; i < 30; i++)
        {
            double sx = Hash01(i, 1, 3) * f.Cols;
            double sy = Hash01(i, 2, 5) * f.Rows;
            double z = 0.4 + Hash01(i, 3, 7) * 0.6;
            double w = Hash01(i, 4, 9) * 6.3;
            int r = (int)Math.Floor(((sy + D * z) % f.Rows + f.Rows) % f.Rows);
            int c = (int)Math.Floor(sx + 0.6 * Math.Sin(f.T * 0.5 + w));
            Put(c, r, z > 0.8 ? '.' : '.', 0.25);
        }

        var now = JellyRim(in f, f.T);
        int rim = (int)Math.Floor(now.Y);
        double a = f.Rows * 0.5 - 2.6 * now.C, b = f.Rows * 0.5 + 2 * now.C;
        double cWid = now.X;

        // Щупальца: 8 нитей, каждая помнит, где колокол был мгновение назад.
        for (int i = 0; i < 8; i++)
        {
            double u = -0.92 + 1.84 * i / 7;
            double len = 8.5 + 3.2 * (1 - Math.Abs(u)) + (i * 3 % 5) * 0.8;
            double prevX = cWid + u * now.Half;
            double prevDx = 0;
            for (int y = rim + 1; y < f.Rows; y++)
            {
                double d = y - rim;
                if (d > len) break;
                var was = JellyRim(in f, f.T - d * 0.06);
                double wob = Math.Sin(d * 0.5 - f.T * 3 + i * 1.9);
                double x = was.X + u * was.Half * (1 - 0.01 * d) + (0.05 + d * 0.013) * d * wob;
                double dx = x - prevX;
                double bow = dx - prevDx;
                char ch = d / len > 0.9 ? '.' : d / len > 0.8 ? ':' : dx > 0.6 ? '\\' : dx < -0.6 ? '/' : bow > 0.22 ? '(' : bow < -0.22 ? ')' : '|';
                Put((int)Math.Round(x), y, ch, 0.45 + 0.35 * (1 - d / len));
                prevX = x;
                prevDx = dx;
            }
        }

        // Ротовые лопасти — две ленты, в профиль шириной в две клетки.
        for (int i = 0; i < 2; i++)
        {
            double sgn = i == 0 ? -1 : 1;
            for (int y = rim + 1; y < Math.Min(f.Rows, rim + (int)(f.Rows * 0.45)); y++)
            {
                double d = y - rim;
                var was = JellyRim(in f, f.T - d * 0.09);
                double x = was.X + sgn * 2 * (1 - d * 0.06) * (was.Half / 10) + 0.9 * Math.Sin(d * 0.6 - f.T * 2.2 + i * 2.5);
                double tw = Math.Cos(d * 1.1 + i * 1.3 - f.T * 1.6);
                if (Math.Abs(tw) >= 0.35) Put((int)Math.Round(x), y, ';', 0.5);
                else Put((int)Math.Round(x), y, ':', 0.4);
                if (tw > 0.5) Put((int)Math.Round(x) + (int)sgn, y, sgn > 0 ? ')' : '(', 0.35);
            }
        }

        // Колокол: полусфера, стеклянная в середине, плотная по краям.
        for (int r = 0; r < rim; r++)
        {
            for (int c = 0; c < f.Cols; c++)
            {
                int n = 0;
                double sx = 0, sy = 0;
                for (int j = 0; j < 2; j++)
                {
                    for (int i = 0; i < 2; i++)
                    {
                        double X = c + (i + 0.5) / 2.0 - cWid;
                        double yy = r + (j + 0.5) / 2.0;
                        double ss = (now.Y - yy) * 2 / b;
                        double wgt = a * Math.Sqrt(Math.Max(0, 1 - ss * ss)) * (1 - 0.3 * now.C * Math.Pow(1 - ss, 2));
                        if (ss >= 0 && ss < 1 && Math.Abs(X) < wgt) { n++; sx += i - 0.5; sy += 1 - j; }
                    }
                }
                if (n == 0) continue;
                if (n < 3)
                {
                    double ux = sx / n, uy = sy / n;
                    char ch = uy > Math.Abs(ux) * 1.2 ? '-' : Math.Abs(ux) > uy * 1.5 ? (ux > 0 ? ')' : '(') : '.';
                    Put(c, r, ch, 0.5);
                    continue;
                }
                double s = Math.Max(0, (now.Y - r - 0.5) * 2 / b);
                double uu = Math.Clamp((c + 0.5 - cWid) / Math.Max(0.001, a * Math.Sqrt(Math.Max(0, 1 - s * s))), -0.999, 0.999);
                double nz = Math.Sqrt(1 - uu * uu) * Math.Sqrt(1 - s * s);
                double ph = Math.Asin(uu);
                double g = Math.Min(Math.Abs(ph - 0.6), Math.Abs(ph + 0.6));
                double ring = Math.Max(0, 1 - Math.Abs(Math.Sqrt(Math.Pow(g / 0.36, 2) + Math.Pow((s - 0.45) / 0.26, 2)) - 1) * 3.5);
                double crown = 1 - 0.6 * Ease(Math.Max(0, (s - 0.62) / 0.38));
                double v = Math.Min(1, (0.16 + 0.07 * s + 0.6 * Math.Pow(1 - nz, 2)) * crown + 0.55 * ring);
                int gi = Math.Max(1, (int)Math.Round(v * (nRamp - 1)));
                Put(c, r, ramp[gi], 0.25 + 0.7 * v);
            }
        }
        // Кромка.
        for (int c = 0; c < f.Cols; c++)
        {
            double u = (c + 0.5 - cWid) / Math.Max(0.001, a);
            if (Math.Abs(u) < 1) Put(c, rim, Math.Abs(u) > 0.93 ? '\'' : (c & 1) == 0 ? '~' : '\'', 0.7);
        }
    }

    // =====================================================================
    //  Бабочка — порт butterfly.ts: вид сверху, крылья бьют серией и
    //  планируют, на подъёме крыло встаёт на ребро и сужается.
    // =====================================================================

    private static void BflyDrop(double x, double y, double wx, double wy, double wa, double wb, double wr,
        out double p, out double q, out double r2)
    {
        double dx = x - wx, dy = y - wy;
        double c = Math.Cos(wr), s = Math.Sin(wr);
        p = (dx * c + dy * s) / wa;
        double widen = 0.58 + 0.42 * Math.Min(1, Math.Max(0, (p + 1) / 2));
        q = (dy * c - dx * s) / (wb * widen);
        r2 = p * p + q * q;
    }

    private static double BflyWing(double x, double y)
    {
        bool root = Math.Sqrt(x * x + y * 0.8 * (y * 0.8)) < 3.6;
        BflyDrop(x, y, 9.6, 5.6, 11.6, 7.2, 0.5, out double p, out double q, out double r2);
        if (r2 < 1)
        {
            double rho = Math.Sqrt(r2), be = Math.Atan2(q, p);
            if (rho > 0.76 + 0.2 * Math.Min(1, Math.Max(0, (0.5 - p) / 0.8)))
                return rho > 0.8 && rho < 0.95 && p > 0.3 && Math.Cos(be * 7 + 0.3) > 0.45 ? 0.9 : 0.24;
            if (Math.Abs(p * 0.85 + q * 0.5 - 0.02) < 0.17) return 0.9;
            return root ? 0.3 : 0.55;
        }
        BflyDrop(x, y, 7, -4.6, 8.8, 7.4, -0.62, out p, out q, out r2);
        if (r2 >= 1) return -1;
        double e = Math.Sqrt((x - 9.4) * (x - 9.4) + (y + 6.4) * 0.8 * ((y + 6.4) * 0.8));
        if (e < 1) return 1;
        if (e < 2.3) return 0.1;
        if (e < 3.8) return 0.9;
        if (Math.Sqrt(r2) > 0.8 && p > -0.3) return 0.24;
        return root ? 0.3 : 0.55;
    }

    private void SceneButterfly(in Frame f)
    {
        ClearGrid();
        const string ramp = " .:-=+*#%@";
        const double LOOP = 16, BEAT = 2.5;
        double S = Math.Max(1.0, f.Cols / 64.0);
        double EYE = 120 * S;
        int nRamp = ramp.Length;
        double u = ((f.T % LOOP) + LOOP) % LOOP;
        double w = 2 * Math.PI / LOOP;
        double g8 = u % 8;
        double flap = g8 < 4 ? 1 : g8 < 4.4 ? 1 - (g8 - 4) / 0.4 : g8 > 7.6 ? (g8 - 7.6) / 0.4 : 0;
        double beat = Math.Cos(2 * Math.PI * BEAT * u);
        double th = flap * (0.6 - 0.72 * beat) - 0.06 * (1 - flap);
        double bx = Math.Round(f.Cols / 2.0 + (9 * Math.Sin(w * u) + 2 * Math.Sin(3 * w * u + 0.6)) * S) - 0.5;
        double by = f.Rows / 2.0 + 0.6 + (1.4 * Math.Sin(2 * w * u + 1) + 0.35 * flap * Math.Sin(2 * Math.PI * BEAT * u)) * S;
        double bank = (0.16 - 0.1 * flap) * (Math.Cos(w * u) + 0.67 * Math.Cos(3 * w * u + 0.6)) / 1.67;
        double tiltL = th - bank, tiltR = th + bank;
        double ctL = Math.Cos(tiltL), stL = Math.Sin(tiltL);
        double ctR = Math.Cos(tiltR), stR = Math.Sin(tiltR);
        double dim = 0.82 + 0.18 * Math.Cos(th);

        double Sample(double X, double Y)
        {
            double ct = X < 0 ? ctL : ctR;
            double st = X < 0 ? stL : stR;
            double ax = Math.Abs(X), den = EYE * ct + ax * st;
            if (den <= 0) return -1;
            double x = ax * EYE / den;
            double k = EYE / (EYE - x * st);
            return BflyWing(x / S, Y / (k * S));
        }

        // Тело рисуем последним, усики — первыми, чтобы поднятое крыло их прятало.
        double col = bx - 0.5;
        double sway = 0.4 * Math.Sin(2 * Math.PI * 0.5 * u);
        for (int side = -1; side <= 1; side += 2)
        {
            for (int k = 1; k <= 5; k++)
            {
                double fr = k / 5.0;
                int cc = (int)Math.Round(col + side * (0.5 + 2.6 * fr + sway * fr * fr) * S);
                int rr = (int)Math.Round(by - (2 + 5 * fr) * S);
                Put(cc, rr, k == 5 ? 'o' : side > 0 ? '/' : '\\', k == 5 ? 0.8 : 0.55);
            }
        }

        for (int r = 0; r < f.Rows; r++)
        {
            for (int c = 0; c < f.Cols; c++)
            {
                int n = 0;
                double sx = 0, sy = 0;
                for (int j = 0; j < 3; j++)
                {
                    for (int i = 0; i < 2; i++)
                    {
                        double v = Sample(c + 0.25 + i * 0.5 - bx, (by - r - (j + 0.5) / 3) * 2);
                        if (v < 0) continue;
                        n++;
                        sx += i - 0.5;
                        sy += 1 - j;
                    }
                }
                if (n == 0) continue;
                if (n < 5)
                {
                    double ux = sx / n, uy = sy / n;
                    char ch = Math.Abs(uy) > Math.Abs(ux) * 2
                        ? (uy < 0 ? (n < 3 ? '.' : '_') : (n < 3 ? '\'' : '-'))
                        : Math.Abs(ux) > Math.Abs(uy) * 2
                            ? (ux > 0 ? '(' : ')')
                            : ux * uy < 0 ? '/' : '\\';
                    Put(c, r, ch, 0.3);
                    continue;
                }
                double vv = Sample(c + 0.5 - bx, (by - r - 0.5) * 2);
                int gi = Math.Max(1, (int)Math.Round(Math.Max(0, vv) * dim * (nRamp - 1)));
                Put(c, r, ramp[Math.Min(nRamp - 1, gi)], 0.2 + 0.8 * gi / (nRamp - 1.0));
            }
        }

        for (int k = 0; k <= 12; k++)
        {
            double yy = 3 - k;
            int rr = (int)Math.Round(by - yy * 0.5 * S);
            char ch = yy > 1 ? 'O' : yy > -2 ? '#' : yy > -8 ? '|' : '\'';
            Put((int)Math.Round(col), rr, ch, 0.85);
        }
    }

    // =====================================================================
    //  Матрица — порт matrix-rain.ts: колонны кода падают с разной скоростью,
    //  голова тяжёлая, хвост истончается; дальние потоки светлее.
    // =====================================================================

    private const string MxHead = "@#%&$";
    private const string MxCollar = "acdeghkmnorsuvxz";
    private const string MxBody = "0123456789ABCDEFHKMNPRSTXZ";
    private static readonly string[] MxThin = { "acdeghkmnorsuvxz=+*<>", ":;!|il^~", ".,'`" };
    private static readonly string[] MxFar = { "=+*<>|", ":;!|il", ":;!|il^~", ".,'`" };

    private void SceneMatrixRain(in Frame f)
    {
        ClearGrid();
        int tick = (int)Math.Floor(f.T * 20);
        for (int c = 0; c < f.Cols; c++)
        {
            bool near = (c & 1) == 0;
            double speed = near ? 9 + Hash01(c, 1, 0) * 9 : 4 + Hash01(c, 1, 0) * 2.5;
            double gap0 = near ? 0.15 : 1.1, gap1 = near ? 0.45 : 1.4;
            int baseLen = near ? 12 : 10, lenSpread = near ? 10 : 6;
            double phase = ((c * 0.618034 + Hash01(c, 3, 0) * 0.2) % 1) * f.Rows;
            double u = phase + f.T * speed;
            int pass = 0;
            double from = 0;
            for (int guard = 0; guard < 4000; guard++)
            {
                int lenHere = baseLen + (int)Math.Floor(Hash01(c, pass, 4) * lenSpread);
                double span = f.Rows + lenHere + f.Rows * (gap0 + Hash01(c, pass, 2) * gap1);
                if (u - from < span) break;
                from += span;
                pass++;
            }
            int len = baseLen + (int)Math.Floor(Hash01(c, pass, 4) * lenSpread);
            double head = Math.Floor(u - from);
            for (int d = 0; d < len; d++)
            {
                int r = (int)head - d;
                if (r < 0) break;
                if (r >= f.Rows) continue;
                double frac = d / (double)len;
                string set;
                if (near)
                {
                    if (frac > 0.5 && Hash01(c, r, pass * 31 + 7) < Math.Pow((frac - 0.5) / 0.5, 2) * 0.8) continue;
                    set = d == 0 ? MxHead : d < 3 ? MxCollar : frac < 0.5 ? MxBody : MxThin[frac < 0.7 ? 0 : frac < 0.86 ? 1 : 2];
                }
                else
                {
                    if (frac > 0.7 && Hash01(c, r, pass * 31 + 7) < (frac - 0.7) * 2) continue;
                    set = MxFar[d == 0 ? 0 : frac < 0.45 ? 1 : frac < 0.8 ? 2 : 3];
                }
                int when = d == 0 ? tick : (int)Math.Floor((f.T + Hash01(c, r, 5) * 9) * (0.4 + Hash01(c, r, 6) * 1.6));
                char glyph = set[(int)(Hash01(c, r, when) * set.Length) % set.Length];
                double lv = near ? (d == 0 ? 1.0 : 0.28 + 0.6 * (1 - frac)) : 0.16 + 0.3 * (1 - frac);
                Put(c, r, glyph, lv);
            }
        }
    }

    // =====================================================================
    //  Синтвейв — порт synthwave.ts: сеточный пол бежит на зрителя, за
    //  полосатым солнцем гребень гор, на небе звёзды.
    // =====================================================================

    private static void SynthSun(double c, double p, double s, double cols, double sunRow, double sunR,
        out int top, out int bot)
    {
        double dx = c + 0.5 - cols / 2.0;
        double dy = p + 0.5 - sunRow;
        top = 0;
        bot = 0;
        if (dx * dx + dy * dy > sunR * sunR) return;
        double k = p - (sunRow - 7);
        if (k < 0) { top = 1; bot = 1; return; }
        double bandA = 0.2 * (k + 1) + 0.3 * (k + 1) * (k + 1) / 26;
        double bandB = 0.2 * k + 0.3 * k * k / 26;
        bool lit = Math.Floor(bandA - s) == Math.Floor(bandB - s);
        if (lit) { top = 1; bot = 1; }
        else if (k < 0) top = 1;
    }

    private void SceneSynthwave(in Frame f)
    {
        ClearGrid();
        int HZ = (int)(f.Rows * 0.43);
        int FR = f.Rows - HZ;
        if (FR < 2) return;
        const int FAR = 5;
        const double S = 0.7, SPEED = 0.9;
        const int K = 24, RAILS = 6;
        double cx = f.Cols / 2.0;
        int mid = (int)Math.Floor(cx);
        double sunR = f.Cols * 0.2;
        double sunRow = 2.0 * (HZ - f.Rows * 0.10); // в «полустроках», как и у ascii.rest

        // Звёзды.
        for (int i = 0; i < 24; i++)
        {
            int c = Hash(i, 1, 5) % f.Cols;
            int r = Hash(i, 2, 7) % Math.Max(1, HZ - 3);
            double p = Hash01(i, 3, 9);
            double tw = Math.Sin(f.T * (0.8 + p) + p * 30);
            if (tw > 0.6) Put(c, r, p < 0.3 ? '+' : '.', 0.5);
            else if (tw > -0.4) Put(c, r, '.', 0.28);
        }

        // Солнце: две «полустроки» на клетку, нижние полосы пропадают.
        double spin = f.T * 0.6;
        for (int r = 0; r < HZ; r++)
        {
            for (int c = 0; c < f.Cols; c++)
            {
                SynthSun(c, 2.0 * r, spin, f.Cols, sunRow, sunR, out int top, out int bot);
                if (top == 0 && bot == 0) continue;
                char g = top != 0 && bot != 0 ? '#' : top != 0 ? '"' : '.';
                Put(c, r, g, 0.85);
            }
        }

        // Гребень гор: силуэт закрывает солнце, ниже — пусто.
        Span<double> ridge = stackalloc double[f.Cols + 1];
        const double maxRidge = 7;
        ridge[0] = 6;
        for (int c = 1; c <= f.Cols; c++)
        {
            double d = Math.Abs(c - cx) / Math.Max(1, cx);
            double want = 1 + 6 * (d - 0.25) + 1.5 * Math.Sin(c * 0.45);
            double h = ridge[c - 1];
            double rr = Hash01(c, 4, 11);
            int step = rr < 0.6 ? Math.Sign(Math.Round(want - h)) : rr < 0.8 ? 1 : -1;
            if (d < 0.25) step = h > 0 ? -1 : 0;
            else if (h + step < 0 || h + step > maxRidge) step = 0;
            ridge[c] = Math.Clamp(h + step, 0, maxRidge);
        }
        double scaleR = f.Rows * 0.25 / maxRidge;
        for (int c = 0; c < f.Cols; c++)
        {
            double a = ridge[c] * scaleR, b = ridge[c + 1] * scaleR;
            if (a <= 0 && b <= 0) continue;
            int topRow = Math.Max(0, HZ - 1 - (int)Math.Min(a, b));
            Put(c, topRow, b > a ? '/' : b < a ? '\\' : '_', 0.28);
            for (int r = topRow + 1; r < HZ; r++) Put(c, r, ' ', 0);
        }

        // Перекладины пола: считаем, сколько полос приходится на клетку.
        Span<int> count = stackalloc int[FR];
        Span<int> level = stackalloc int[FR];
        double n0 = f.T * SPEED % 1;
        for (int n = 1; n < 400; n++)
        {
            double e = K / (n - n0);
            if (e >= FR) continue;
            if (e < 1) break;
            int y = (int)Math.Floor(e);
            count[y]++;
            level[y] = Math.Min(2, (int)Math.Floor(e % 1 * 3));
        }
        for (int y = 0; y < FR; y++)
        {
            char kind = y == 0 ? '#' : y == 1 ? '=' : y < FAR ? '-' : count[y] > 1 ? '=' : count[y] > 0 ? level[y] == 0 ? '\'' : level[y] == 1 ? '-' : '.' : ' ';
            double lv = 0.35 + 0.3 * (1 - y / (double)FR);
            int row = HZ + y;
            for (int c = 0; c < f.Cols; c++) Put(c, row, kind, lv);
            if (y == 0) continue;
            Put(mid, row, kind == '-' ? '+' : kind == '=' ? '#' : '|', 0.75);
            int every = S * (y + 0.5) >= 2.4 ? 1 : 2 * S * (y + 0.5) >= 2.4 ? 2 : 4;
            for (int m = every; m <= RAILS; m += every)
            {
                double sl = m * S;
                double xt = cx + 0.5 - sl * y, xb = cx + 0.5 - sl * (y + 1);
                if (xt < 0) break;
                if (sl < 1.3)
                {
                    int c = (int)Math.Floor(cx + 0.5 - sl * (y + 0.5));
                    PutSym(row, c, '/', '\\');
                    continue;
                }
                int hi = (int)Math.Floor(xt - 1e-6);
                int lo = (int)Math.Floor(xb);
                if (kind == ' ' && y >= m)
                    for (int c = Math.Max(0, lo + 1); c < hi; c++) PutSym(row, c, '_', '_');
                PutSym(row, hi, '/', '\\');
            }
        }
    }

    private void PutSym(int row, int c, char left, char right)
    {
        if ((uint)c < (uint)_cols) Put(c, row, left, 0.7);
        int mirror = _cols - 1 - c;
        if ((uint)mirror < (uint)_cols) Put(mirror, row, right, 0.7);
    }

    // =====================================================================
    //  Doom fire — порт doom-fire.ts: огонь PSX, каждая клетка поднимается
    //  на строку, сносится вбок и остывает; языки стоят над белым ложем.
    //  Единственная сцена с настоящей симуляцией (шаг 24 Гц).
    // =====================================================================

    private const int DoomSx = 1, DoomSy = 2;
    private const double DoomMax = 36, DoomRate = 24, DoomBedShare = 0.72, DoomDrift = 34, DoomFloorLevel = 0.16;
    private const string DoomRamp = " .:;!+*#%@";

    private static readonly double[][] DoomTongues =
    {
        new[] { -0.66, 1.05, 11.0 }, new[] { -0.18, 2.1, 15.0 }, new[] { 0.3, 1.6, 13.0 }, new[] { 0.73, 0.95, 9.0 },
    };

    private void EnsureFire(int cols, int rows)
    {
        int w = cols * DoomSx, h = rows * DoomSy + 1;
        if (_fire is not null && _fireW == w && _fireH == h) return;
        _fireW = w;
        _fireH = h;
        _fireRows = rows;
        _fireN = 0;
        _fireAcc = 0;
        _fire = new float[w * h];
        _fireBed = new float[w];
        _fireTall = new float[w];
        _fireCool = new float[w];
        var bed = _fireBed;
        for (int x = 0; x < w; x++)
        {
            double d = Math.Abs((2 * x + 1.0) / w - 1) / DoomBedShare;
            bed[x] = (float)(d < 0.88 ? 1 : d < 1 ? Ease((1 - d) / 0.12) : 0);
        }
        var heat = _fire;
        int baseRow = (h - 1) * w;
        for (int x = 0; x < w; x++) heat[baseRow + x] = (float)(DoomMax * bed[x]);
        for (int i = 0; i < 90; i++) StepFire();
    }

    private void StepFire()
    {
        if (_fire is null || _fireBed is null || _fireTall is null || _fireCool is null) return;
        var heat = _fire;
        var bed = _fireBed;
        var tall = _fireTall;
        var cool = _fireCool;
        int w = _fireW, h = _fireH, rows = _fireRows;
        _fireN++;
        int n = _fireN;
        Array.Fill(tall, 0.28f);

        for (int i = 0; i < DoomTongues.Length; i++)
        {
            var t = DoomTongues[i];
            double lift = t[1] * (0.55 + 0.45 * (Noise(i * 7.3, n / DoomDrift, 17) * 0.7 + Noise(i * 3.1 + 40, n / (DoomDrift * 0.4), 19) * 0.3));
            double midc = w / 2.0 * (1 + t[0] * DoomBedShare) + 6 * (Noise(i * 5.7 + 90, n / (DoomDrift * 2), 23) - 0.5);
            int x0 = Math.Max(0, (int)Math.Floor(midc - t[2]));
            int x1 = Math.Min(w, (int)(midc + t[2]));
            for (int x = x0; x < x1; x++)
            {
                double d = (x + 0.5 - midc) / t[2];
                double val = lift * (1 - Math.Pow(Math.Abs(d), 1.3));
                if (val > tall[x]) tall[x] = (float)val;
            }
        }
        for (int x = 0; x < w; x++)
        {
            double t = tall[x] < 0.02 ? 0.02 : tall[x];
            cool[x] = (float)(DoomMax / (rows * DoomSy * t));
        }

        int baseRow = (h - 1) * w;
        for (int x = 0; x < w; x++) heat[baseRow + x] = (float)(DoomMax * bed[x]);

        for (int y = 1; y < h; y++)
        {
            int row = y * w;
            double up = 1 - y / (double)h;
            bool flip = ((y + n) & 1) != 0;
            for (int i = 0; i < w; i++)
            {
                int x = flip ? w - 1 - i : i;
                double rr = Hash01(x, n, 7);
                int to = x + (rr < 0.3 ? -1 : rr > 0.7 ? 1 : 0);
                if (to < 0 || to >= w) continue;
                double tear = 1 + 2.2 * up * up * Math.Max(0, Hash01(x, y + n, 31) - 0.45);
                double v = heat[row + x] - Hash01(x, n, 13) * 2 * cool[x] * tear;
                heat[row - w + to] = v > 0 ? (float)v : 0;
            }
        }
    }

    private void SceneDoomFire(in Frame f)
    {
        EnsureFire(f.Cols, f.Rows);
        ClearGrid();
        _fireAcc += (float)Math.Min(Math.Max(f.Dt, 0), 0.25);
        while (_fireAcc >= 1 / DoomRate - 1e-6)
        {
            StepFire();
            _fireAcc -= (float)(1 / DoomRate);
        }

        var heat = _fire!;
        int w = _fireW;
        int nRamp = DoomRamp.Length;
        for (int cy = 0; cy < f.Rows; cy++)
        {
            for (int cx = 0; cx < f.Cols; cx++)
            {
                double sum = 0;
                for (int j = 0; j < DoomSy; j++)
                {
                    int at = (cy * DoomSy + j) * w + cx * DoomSx;
                    for (int i = 0; i < DoomSx; i++) sum += heat[at + i];
                }
                double v = (sum / (DoomSx * DoomSy * DoomMax) - DoomFloorLevel) / (1 - DoomFloorLevel);
                int k = v <= 0 ? 0 : Math.Min(nRamp - 1, 1 + (int)(v * (nRamp - 1)));
                _scratch[cy * f.Cols + cx] = k;
            }
        }

        // Одинокие искры без огня рядом — убираем, чтобы вершины не сорили.
        for (int cy = 0; cy < f.Rows; cy++)
        {
            for (int cx = 0; cx < f.Cols; cx++)
            {
                int k = (int)_scratch[cy * f.Cols + cx];
                if (k > 0 && k < 5)
                {
                    int any = 0, under = 0;
                    for (int dy = -1; dy <= 1; dy++)
                        for (int dx = -1; dx <= 1; dx++)
                        {
                            if (dy == 0 && dx == 0) continue;
                            int y = cy + dy, x = cx + dx;
                            if ((uint)y >= (uint)f.Rows || (uint)x >= (uint)f.Cols) continue;
                            int o = (int)_scratch[y * f.Cols + x];
                            if (o > 0) any++;
                            if (dy >= 0 && o > under) under = o;
                        }
                    if (any < 2 || (k < 3 && under < 3)) k = 0;
                }
                if (k <= 0) continue;
                Put(cx, cy, DoomRamp[k], 0.25 + 0.75 * k / (nRamp - 1.0));
            }
        }
    }

    // =====================================================================
    //  Снег — порт snowfall.ts: три глубины снежинок на ветру, забор с
    //  шапками и наметённый сугроб; снежинки садятся в воздухе до земли.
    // =====================================================================

    private void SnowLayer(in Frame f, int count, double speed, double wind, double sway, char glyph, int li)
    {
        for (int i = 0; i < count; i++)
        {
            double bx = Hash01(i, li, 3) * f.Cols;
            double by = Hash01(i, li, 5) * f.Rows;
            double ph = Hash01(i, li, 7) * Math.Tau;
            double wgt = 0.8 + Hash01(i, li, 9) * 0.45;
            double y = ((by + f.T * speed * wgt) % f.Rows + f.Rows) % f.Rows;
            double x = ((bx + f.T * (wind + sway * Math.Cos(f.T * wgt * 1.3 + ph))) % f.Cols + f.Cols) % f.Cols;
            int c = (int)Math.Floor(x), r = (int)Math.Floor(y);
            if (r >= SnowGroundTop(in f, c)) continue;
            double lv = li == 0 ? 0.4 : li == 1 ? 0.65 : 0.95;
            if (li == 0) Put(c, r, glyph, lv);
            else PutIfEmpty(c, r, glyph, lv);
        }
    }

    private static double SnowGroundTop(in Frame f, int c)
    {
        double lee = 3.6 * SmoothStep(f.Cols * 0.56, f.Cols * 0.86, c) * (1 - SmoothStep(f.Cols * 0.86, f.Cols * 0.92, c));
        double ground = 1 + 0.55 * Math.Sin(c * 0.19 + 1.3) + 0.3 * Math.Sin(c * 0.47 + 0.4) + lee;
        return f.Rows - ground - 0.3;
    }

    private void SceneSnowfall(in Frame f)
    {
        ClearGrid();
        int topRow = (int)(f.Rows * 0.36);
        Span<int> posts = stackalloc int[4];
        posts[0] = (int)(f.Cols * 0.14);
        posts[1] = (int)(f.Cols * 0.31);
        posts[2] = (int)(f.Cols * 0.48);
        posts[3] = (int)(f.Cols * 0.66);
        Span<int> rails = stackalloc int[2];
        rails[0] = (int)(f.Rows * 0.40);
        rails[1] = (int)(f.Rows * 0.50);

        // Дальний снег.
        SnowLayer(in f, 44, 1.1, 0.6, 0.5, '.', 0);

        // Забор: столбы, перекладины, шапки снега.
        if (posts[3] < f.Cols && topRow > 0)
        {
            for (int p = 0; p < posts.Length; p++)
            {
                int c = posts[p];
                for (int r = topRow; r < f.Rows; r++) Put(c, r, '|', 0.45);
                Put(c, Math.Max(0, topRow - 1), '+', 0.8);
                Put(c, Math.Max(0, topRow - 2), '.', 0.6);
            }
            foreach (int r in rails)
            {
                if ((uint)r >= (uint)f.Rows) continue;
                for (int c = posts[0] + 1; c < posts[3]; c++)                {
                    if ((uint)c >= (uint)f.Cols) break;
                    Put(c, r, '=', 0.55);
                    if (Hash01(c, r, 5) > 0.75) Put(c, Math.Max(0, r - 1), '.', 0.7);
                }
            }
        }

        // Сугроб: под кромкой сплошной снег, на кромке — восьмые ступени.
        for (int c = 0; c < f.Cols; c++)
        {
            double top = SnowGroundTop(in f, c);
            int r0 = (int)Math.Floor(top);
            for (int r = r0 + 1; r < f.Rows; r++) Put(c, r, '#', 0.16 + (r - r0) * 0.03);
            if ((uint)r0 < (uint)f.Rows)
            {
                double frac = top - r0;
                char g = frac > 0.66 ? ':' : frac > 0.33 ? '=' : '#';
                Put(c, r0, g, 0.5);
            }
        }

        // Ближний снег — уже поверх забора.
        SnowLayer(in f, 30, 1.8, 1.1, 1.0, '+', 1);
        SnowLayer(in f, 13, 2.8, 1.8, 1.6, '*', 2);
    }

    // =====================================================================
    //  МЕЛАНХОЛИЯ
    //  Восемь сцен «хтонической печали»: медленные периоды 10–40 с,
    //  детерминированные формулы, приглушённые холодные палитры.
    // =====================================================================

    // =====================================================================
    //  Хтоническая печаль — подземная река в сине-фиолетовой тьме:
    //  тяжёлые медленные волны, щупальца из воды и с потолка, редкие
    //  бледные огоньки, падающий пепел, виньетка.
    // =====================================================================

    private void SceneChthonicSorrow(in Frame f)
    {
        ClearGrid();
        double t = f.T;
        int horizon = (int)(f.Rows * 0.56);
        if (horizon < 2) horizon = 2;
        if (horizon > f.Rows - 2) horizon = f.Rows - 2;

        // Дальняя стена пещеры: вертикальные потёки и холодная дымка.
        for (int r = 0; r < horizon; r++)
        {
            double depth = 1 - r / (double)horizon;
            for (int c = 0; c < f.Cols; c++)
            {
                double n = Noise(c * 0.33 + t * 0.03, r * 0.12 - t * 0.05, 71);
                double streak = 0.5 + 0.5 * Math.Sin(c * 0.9 + n * 3.0);
                double lv = 0.10 + 0.18 * n + 0.05 * streak * (1 - depth * 0.5);
                Put(c, r, n > 0.74 ? ';' : n > 0.5 ? ':' : '.', lv);
            }
        }

        // Подземная река: медленные тяжёлые волны и отражённый свет в центре.
        for (int r = horizon; r < f.Rows; r++)
        {
            double d = (r - horizon) / Math.Max(1.0, f.Rows - horizon);
            for (int c = 0; c < f.Cols; c++)
            {
                double x = c + 0.5;
                double w1 = Math.Sin(x * 0.16 + t * 0.30 + d * 1.7);
                double w2 = Math.Sin(x * 0.07 - t * 0.18 + d * 3.1);
                double w3 = Math.Sin(x * 0.31 + t * 0.55 - d * 2.2);
                double v = (w1 + 0.6 * w2 + 0.35 * w3) / 1.95;
                double crest = Math.Max(0, v);
                double reflect = Math.Exp(-Math.Pow((c + 0.5 - f.Cx) / (f.Cols * 0.16), 2)) * (0.30 + 0.45 * crest);
                double lv = 0.12 + 0.22 * d + 0.36 * crest * crest + 0.40 * reflect;
                char g = crest > 0.70 ? '~' : crest > 0.42 ? '-' : crest > 0.18 ? '.' : ' ';
                if (g == ' ') continue;
                Put(c, r, g, lv);
            }
        }

        // Кромка воды.
        for (int c = 0; c < f.Cols; c++)
        {
            if (Hash01(c, 3, 17) > 0.68) continue;
            Put(c, horizon, Math.Sin(c * 0.5 + t * 0.5) > 0 ? '_' : '~', 0.24 + 0.16 * Math.Sin(c * 0.23 + t));
        }

        // Щупальца: три поднимаются из реки, две свисают с потолка.
        for (int ti = 0; ti < 5; ti++)
        {
            bool fromTop = ti >= 3;
            double x0 = f.Cols * (0.14 + 0.70 * Hash01(ti, 1, 31));
            double len = f.Rows * (fromTop ? 0.30 : 0.40) * (0.7 + 0.5 * Hash01(ti, 2, 33));
            double phase = Hash01(ti, 3, 35) * Math.Tau;
            for (double s = 0; s <= len; s += 0.5)
            {
                double q = s / len;
                double bend = Math.Sin(q * 3.4 + t * 0.20 + phase) * (1.4 + 2.6 * q);
                double x = x0 + bend;
                double y = fromTop ? 1 + s : horizon - s;
                double w = (0.30 + 1.15 * Math.Sin(Math.PI * q)) * (0.85 + 0.25 * Math.Sin(t * 0.35 + phase));
                for (double dc = -w; dc <= w; dc += 0.5)
                {
                    double ed = Math.Abs(dc) / Math.Max(0.001, w);
                    double lv = 0.07 + 0.40 * ed * ed + 0.14 * q;
                    PutAt(x + dc, y, ed > 0.78 ? ':' : '.', lv);
                }
            }
        }

        // Три бледных огонька — редкие души над водой.
        for (int i = 0; i < 3; i++)
        {
            double ph = Hash01(i, 5, 41) * Math.Tau;
            double lx = f.Cx + f.Cols * 0.24 * Math.Sin(t * (0.028 + 0.010 * i) + ph);
            double ly = horizon - 1 - f.Rows * 0.22 * (0.35 + 0.30 * Hash01(i, 6, 43))
                * (0.6 + 0.4 * Math.Sin(t * 0.06 * (1 + i) + ph * 2));
            double pulse0 = 0.5 + 0.5 * Math.Sin(t * 0.8 + ph * 3);
            double lv = (0.50 + 0.45 * pulse0) * (1 + 0.25 * f.Pulse);
            PutAt(lx, ly, 'o', Math.Min(1, lv));
            PutAt(lx - 0.7, ly, '.', lv * 0.5);
            PutAt(lx, ly - 1, '.', lv * 0.35);
            for (int k = 1; k <= 4; k++)
                PutAt(lx + Math.Sin(t * 0.5 + k) * 0.4, ly + k, '.', lv * 0.28 / k);
        }

        GlowPass(2.4, 0.62);

        // Падающий пепел.
        for (int i = 0; i < 80; i++)
        {
            double sp = 0.22 + 0.42 * Hash01(i, 7, 45);
            double y = ((Hash01(i, 8, 47) * f.Rows + t * sp) % f.Rows + f.Rows) % f.Rows;
            double x = ((Hash01(i, 9, 49) * f.Cols + Math.Sin(t * 0.16 + i) * 2.0 + t * 0.10) % f.Cols + f.Cols) % f.Cols;
            Put((int)x, (int)y, Hash(i, 10, 51) % 5 == 0 ? '*' : '.', 0.30 + 0.32 * Hash01(i, 11, 53));
        }

        Grade(in f, 0.52, 0.09, 0.13);
    }

    // =====================================================================
    //  Детерминированная грусть — часы, маятник и шестерни. Дождь падает
    //  строго по расписанию, все периоды делят 60-секундный цикл нацело,
    //  ни одного случайного числа на кадр: механизм возвращается в исходное.
    // =====================================================================

    private void SceneDeterministicSadness(in Frame f)
    {
        ClearGrid();
        const double YS = 2.0;
        double t = f.T;
        const double Cycle = 60.0;
        double ct = ((t % Cycle) + Cycle) % Cycle;
        double cx = f.Cx;
        double cyc = f.Rows * 0.40;
        double R = f.Rows * 0.34;

        // Фон: холодная дымка и точная техническая сетка.
        for (int r = 0; r < f.Rows; r++)
        {
            double edge = 1 - Math.Abs(r - f.Cy) / Math.Max(1.0, f.Cy) * 0.6;
            for (int c = 0; c < f.Cols; c++)
            {
                double n = Noise(c * 0.11, r * 0.17 - t * 0.015, 91);
                Put(c, r, '.', 0.06 + 0.08 * n + 0.03 * edge);
            }
        }
        for (int r = 3; r < f.Rows; r += 5)
            for (int c = 0; c < f.Cols; c++)
                if (Hash01(c, r, 93) > 0.42) Put(c, r, '-', 0.08);
        for (int c = 4; c < f.Cols; c += 9)
            for (int r = 0; r < f.Rows; r++)
                if (Hash01(c, r, 95) > 0.55) Put(c, r, '|', 0.10);

        // Дождь по расписанию: каждая капля знает свой момент и место.
        for (int li = 0; li < 3; li++)
        {
            int count = 40 - li * 10;
            double speed = 22 + li * 11;
            int len = 2 + li;
            char g = li == 0 ? '.' : li == 1 ? '/' : '|';
            double cycleLen = (f.Rows + len) / speed;
            for (int i = 0; i < count; i++)
            {
                double x = Hash01(i, li, 97) * f.Cols;
                double phase = Hash01(i, li, 99);
                double u2 = ((ct / cycleLen + phase) % 1) * (f.Rows + len);
                int head = (int)Math.Floor(u2) - len;
                for (int k = 0; k < len; k++)
                {
                    int r = head - k;
                    if ((uint)r >= (uint)f.Rows) continue;
                    int c = (int)Math.Floor(x);
                    if ((uint)c >= (uint)f.Cols) continue;
                    Put(c, r, k == 0 ? g : '.', (0.26 + 0.20 * li) * (1 - k / (double)len));
                }
            }
        }

        // Циферблат: обод, деления и стрелки.
        for (int r = 0; r < f.Rows; r++)
        {
            double py = (r + 0.5 - cyc) * YS;
            for (int c = 0; c < f.Cols; c++)
            {
                double px = c + 0.5 - cx;
                double rd = Math.Sqrt(px * px + py * py);
                double dr = Math.Abs(rd - R);
                if (dr < 0.55) { Put(c, r, '#', 0.58); continue; }
                if (dr < 1.15) { Put(c, r, '-', 0.32); continue; }
                if (rd < R - 2.0)
                {
                    double face = 0.08 + 0.05 * (1 - rd / R) + 0.03 * (0.5 + 0.5 * Math.Sin(rd * 2.3 - t * 0.5));
                    Put(c, r, '.', face);
                }
            }
        }
        for (int k = 0; k < 12; k++)
        {
            double a = -Math.PI / 2 + k * Math.Tau / 12;
            for (double rr = R - 2.0; rr <= R - 0.2; rr += 0.5)
                PutAt(cx + Math.Cos(a) * rr, cyc + Math.Sin(a) * rr / YS, k % 3 == 0 ? '#' : '+', k % 3 == 0 ? 0.78 : 0.46);
        }
        for (int k = 0; k < 60; k += 5)
        {
            double a = -Math.PI / 2 + k * Math.Tau / 60;
            PutAt(cx + Math.Cos(a) * (R - 3.4), cyc + Math.Sin(a) * (R - 3.4) / YS, '.', 0.34);
        }
        // Минутная стрелка делает ровно оборот за цикл, часовая шагает каждые 5 с.
        double minA = -Math.PI / 2 + ct / Cycle * Math.Tau;
        double hourA = -Math.PI / 2 + Math.Floor(ct / 5.0) * (Math.Tau / 12);
        StrokeLine(cx, cyc, cx + Math.Cos(minA) * (R - 2.2), cyc + Math.Sin(minA) * (R - 2.2) / YS, 0.95);
        StrokeLine(cx, cyc, cx + Math.Cos(hourA) * (R * 0.52), cyc + Math.Sin(hourA) * (R * 0.52) / YS, 0.80);
        PutAt(cx, cyc, 'O', 0.95);

        // Шестерни: чистый обод, зубья и ступица; периоды делят цикл нацело.
        for (int gi = 0; gi < 3; gi++)
        {
            double gx = f.Cols * (gi == 0 ? 0.14 : gi == 1 ? 0.84 : 0.20);
            double gy = f.Rows * (gi == 0 ? 0.78 : gi == 1 ? 0.72 : 0.42);
            double gr = Math.Max(2.6, f.Rows * (gi == 0 ? 0.11 : gi == 1 ? 0.09 : 0.07));
            double period = gi == 0 ? 20 : gi == 1 ? 30 : 15;
            double ga = ct / period * Math.Tau * (gi == 1 ? -1 : 1);
            int teeth = 8 + gi * 2;
            for (int k = 0; k < teeth; k++)
            {
                double a = ga + k * Math.Tau / teeth;
                double ax = gx + Math.Cos(a) * gr, ay = gy + Math.Sin(a) * gr / YS;
                double bx = gx + Math.Cos(a) * (gr + 1.3), by = gy + Math.Sin(a) * (gr + 1.3) / YS;
                PutAt(ax, ay, '+', 0.62);
                PutAt(bx, by, '+', 0.62);
                PutAt((ax + bx) * 0.5, (ay + by) * 0.5, '|', 0.40);
            }
            for (int s = 0; s < 36; s++)
            {
                double a = s / 36.0 * Math.Tau;
                double ax = gx + Math.Cos(a) * gr, ay = gy + Math.Sin(a) * gr / YS;
                char g = Math.Abs(Math.Cos(a)) > 0.6 ? '|' : Math.Abs(Math.Sin(a)) > 0.5 ? '-' : '.';
                PutAt(ax, ay, g, 0.38);
            }
            for (int k = 0; k < 3; k++)
            {
                double a = ga + k * Math.Tau / 3;
                PutAt(gx + Math.Cos(a) * gr * 0.55, gy + Math.Sin(a) * gr * 0.55 / YS, '-', 0.30);
            }
            PutAt(gx, gy, 'O', 0.72);
        }

        // Маятник слева: период 7.5 с, ровно восемь взмахов за цикл.
        double pivX = f.Cols * 0.12, pivY = f.Rows * 0.06;
        double swing = 0.40 * Math.Sin(ct / 7.5 * Math.Tau);
        double plen = f.Rows * 0.66;
        double bobX = pivX + Math.Sin(swing) * plen * 0.55;
        double bobY = pivY + Math.Cos(swing) * plen;
        DottedStroke(pivX, pivY, bobX, bobY, '.', 0.24, 0.85, 101, false);
        PutAt(bobX, bobY, 'O', 0.72);
        PutAt(bobX - 0.6, bobY, '.', 0.4);
        PutAt(bobX + 0.6, bobY, '.', 0.4);

        // Индикатор цикла внизу: ровно 60 секунд и ни секундой больше.
        int barW = Math.Min(24, Math.Max(4, f.Cols - 4));
        int barX = (f.Cols - barW) / 2;
        int barY = f.Rows - 2;
        int filled = (int)Math.Round(ct / Cycle * barW);
        for (int k = 0; k < barW; k++)
            Put(barX + k, barY, k < filled ? '=' : '-', k < filled ? 0.55 : 0.16);

        GlowPass(1.6, 0.42);
        Grade(in f, 0.55, 0.10, 0.08);
    }

    // =====================================================================
    //  Пепельное солнце — тусклый умирающий диск за дымом и пеплом;
    //  монохром, очень медленный дрейф, пепел падает без спешки.
    // =====================================================================

    private void SceneAshenSun(in Frame f)
    {
        ClearGrid();
        const double YS = 2.0;
        double t = f.T;
        double cx = f.Cx + Math.Sin(t * 0.030) * f.Cols * 0.03;
        double cy = f.Cy * 0.92 + Math.Sin(t * 0.021 + 1) * f.Rows * 0.02;
        double R = f.Rows * 0.24;

        // Небо: пепельная дымка слоями.
        for (int r = 0; r < f.Rows; r++)
        {
            for (int c = 0; c < f.Cols; c++)
            {
                double n = Noise(c * 0.08 + t * 0.01, r * 0.13, 111);
                double band = 0.5 + 0.5 * Math.Sin(r * 0.23 + n * 3.4);
                double lv = 0.10 + 0.10 * n + 0.05 * band * band;
                Put(c, r, band > 0.72 ? ':' : '.', lv);
            }
        }

        // Умирающее солнце: мутный диск и неровная корона из пепла.
        for (int r = 0; r < f.Rows; r++)
        {
            double py = (r + 0.5 - cy) * YS;
            for (int c = 0; c < f.Cols; c++)
            {
                double px = c + 0.5 - cx;
                double rd = Math.Sqrt(px * px + py * py);
                if (rd > R * 1.9) continue;
                double ang = Math.Atan2(py, px);
                if (rd <= R)
                {
                    double fall = 1 - rd / R;
                    double mott = Noise(c * 0.4 + t * 0.02, r * 0.5, 113);
                    double lv = 0.30 + 0.55 * Math.Pow(fall, 0.6) + 0.16 * (mott - 0.5);
                    double flick = 1 + 0.10 * Math.Sin(t * 0.7 + ang * 3);
                    char g = RampGlyph(" .:-=+*#%@", lv * flick);
                    Put(c, r, g, Math.Min(0.95, lv * flick));
                }
                else
                {
                    double rr = rd - R;
                    double flame = Math.Exp(-Math.Pow(rr / (R * 0.16), 2));
                    double spike = 0.5 + 0.5 * Math.Sin(ang * 9 + t * 0.15 + Noise(ang * 2.3, t * 0.05, 115) * 6);
                    double lv = flame * (0.25 + 0.60 * spike) * Math.Exp(-rr / (R * 0.35));
                    if (lv < 0.04) continue;
                    Put(c, r, lv > 0.28 ? ':' : '.', lv);
                }
            }
        }

        // Дым перед солнцем — редкие медленные полосы.
        for (int k = 0; k < 3; k++)
        {
            double baseY = cy - R * 0.6 + k * R * 0.5 + Math.Sin(t * 0.05 + k * 1.7) * 1.8;
            double thick = 1.0 + 0.8 * Hash01(k, 1, 117);
            for (int c = 0; c < f.Cols; c++)
            {
                if (Hash01(c, k, 119) < 0.45) continue;
                double wob = Math.Sin(c * 0.17 + t * 0.09 + k * 2.1) * 1.9 + Math.Sin(c * 0.37 - t * 0.06) * 0.8;
                int r0 = (int)Math.Floor(baseY + wob);
                for (int d = 0; d < (int)Math.Ceiling(thick); d++)
                {
                    int r = r0 + d;
                    if ((uint)r >= (uint)f.Rows) continue;
                    double a = 1 - Math.Abs((r - baseY - wob) / (thick + 0.4));
                    if (a <= 0) continue;
                    double px = c + 0.5 - cx, py = (r + 0.5 - cy) * YS;
                    double rd = Math.Sqrt(px * px + py * py);
                    if (rd > R * 2.2) continue;
                    Put(c, r, a > 0.55 ? '~' : '-', 0.13 + 0.15 * a);
                }
            }
        }

        // Пепел: медленно падает, закручиваясь.
        for (int i = 0; i < 90; i++)
        {
            double sp = 0.25 + 0.50 * Hash01(i, 2, 119);
            double y = ((Hash01(i, 3, 121) * f.Rows + t * sp) % f.Rows + f.Rows) % f.Rows;
            double x = ((Hash01(i, 4, 123) * f.Cols + Math.Sin(t * 0.13 + i) * 2.2 + t * 0.15) % f.Cols + f.Cols) % f.Cols;
            Put((int)x, (int)y, Hash(i, 5, 125) % 4 == 0 ? '*' : '.', 0.25 + 0.30 * Hash01(i, 6, 127));
        }

        // Нижний силуэт: выжженная земля.
        int ground = (int)(f.Rows * 0.90);
        for (int c = 0; c < f.Cols; c++)
        {
            double h = 0.6 + 0.5 * Math.Sin(c * 0.21 + 1.3) + 0.3 * Math.Sin(c * 0.53);
            int top = ground - (int)Math.Max(0, h);
            if (top < 0) top = 0;
            for (int r = top; r < f.Rows; r++)
                Put(c, r, r == top ? '#' : '.', r == top ? 0.30 : 0.09);
        }

        GlowPass(2.2, 0.50);
        Grade(in f, 0.52, 0.09, 0.13);
    }

    // =====================================================================
    //  Утонувший — фигура медленно уходит в чёрную воду: лучи света сверху
    //  гаснут с глубиной, вокруг поднимаются пузыри, всё тонет тихо.
    // =====================================================================

    private void SceneDrowned(in Frame f)
    {
        ClearGrid();
        const double YS = 2.0;
        double t = f.T;
        double phase = ((t / 34.0) % 1 + 1) % 1;
        int surface = (int)Math.Max(1, f.Rows * 0.06);

        // Глубина: вертикальный градиент и муть.
        for (int r = 0; r < f.Rows; r++)
        {
            double d = r / (double)Math.Max(1, f.Rows - 1);
            for (int c = 0; c < f.Cols; c++)
            {
                double n = Noise(c * 0.10, r * 0.15 + t * 0.03, 131);
                double lv = 0.07 + 0.30 * (1 - d) + 0.08 * n;
                Put(c, r, n > 0.66 ? ':' : '.', lv);
            }
        }

        // Лучи сверху: медленно качаются и гаснут с глубиной.
        for (int k = 0; k < 5; k++)
        {
            double x0 = f.Cols * (0.12 + 0.2 * k) + Math.Sin(t * 0.07 + k * 1.3) * 3.0;
            double slant = 0.35 + 0.35 * Hash01(k, 1, 133);
            for (int r = surface; r < f.Rows; r++)
            {
                double q = (r - surface) / (double)Math.Max(1, f.Rows - surface);
                double x = x0 + (r - surface) * slant + Math.Sin(t * 0.12 + r * 0.08 + k) * 1.2;
                double w = (1.8 + 5.0 * q) * (0.6 + 0.4 * Hash01(k, 2, 135));
                double lv = (0.55 * Math.Exp(-q / 0.60)) * (0.6 + 0.4 * Math.Sin(t * 0.2 + k));
                for (double dc = -w; dc <= w; dc += 1.0)
                {
                    double ed = Math.Abs(dc) / w;
                    if (ed > 1) continue;
                    PutAt(x + dc, r, ed > 0.6 ? '.' : ':', lv * (1 - ed * 0.7));
                }
            }
        }

        // Кромка воды: рябь от капель.
        for (int c = 0; c < f.Cols; c++)
        {
            double v = Math.Sin(c * 0.31 + t * 0.5) * Math.Sin(c * 0.11 - t * 0.2);
            Put(c, surface, v > 0.35 ? '~' : v > -0.2 ? '-' : '.', 0.45 + 0.25 * v);
        }

        // Фигура: голова, тело, руки, тянущиеся к свету.
        double fy = f.Rows * 0.18 + phase * (f.Rows * 0.62);
        double fx = f.Cx + Math.Sin(t * 0.09) * 1.5;
        double alpha = 0.85 - 0.55 * phase;
        double hr = 1.6;
        for (int r = (int)(fy - hr * 2); r <= (int)(fy + hr * 2); r++)
        {
            if ((uint)r >= (uint)f.Rows) continue;
            double py = (r + 0.5 - fy) * YS;
            for (int c = (int)(fx - hr); c <= (int)(fx + hr); c++)
            {
                double px = c + 0.5 - fx;
                double d = Math.Sqrt(px * px + py * py);
                if (d > hr) continue;
                if (d > hr - 0.9) Put(c, r, d > hr - 0.45 ? ':' : '.', 0.35 + 0.45 * alpha);
                else Put(c, r, '.', 0.02);
            }
        }
        double bodyTop = fy + hr * 1.6;
        double bodyLen = f.Rows * 0.16;
        for (double s = 0; s <= bodyLen; s += 0.5)
        {
            double q = s / bodyLen;
            double sway = Math.Sin(t * 0.35 + q * 2.4) * (0.4 + 1.1 * q);
            double bx = fx + sway;
            int r = (int)(bodyTop + s);
            if ((uint)r >= (uint)f.Rows) continue;
            PutAt(bx - 1.4 * (1 + 0.3 * Math.Sin(s * 0.7 + t * 0.5)), r, '.', 0.05 + 0.05 * alpha);
            PutAt(bx + 1.4 * (1 + 0.3 * Math.Sin(s * 0.7 + t * 0.5 + 2)), r, '.', 0.05 + 0.05 * alpha);
            PutAt(bx, r, '|', 0.05 * alpha);
        }
        for (int side = -1; side <= 1; side += 2)
        {
            double ax0 = fx + side * 1.6, ay0 = bodyTop + 0.6;
            double ax1 = fx + side * (3.2 + 0.6 * Math.Sin(t * 0.4)), ay1 = bodyTop - f.Rows * 0.07;
            DottedStroke(ax0, ay0, ax1, ay1, '.', 0.07, 0.7, 137 + side);
        }

        GlowPass(2.0, 0.55);

        // Пузыри поднимаются к поверхности.
        for (int i = 0; i < 46; i++)
        {
            double sp = 3.5 + 5.0 * Hash01(i, 3, 141);
            double y0 = f.Rows * (0.25 + 0.75 * Hash01(i, 4, 143));
            double y = y0 - ((t * sp + Hash01(i, 5, 145) * f.Rows) % (f.Rows * 0.95));
            double x = Hash01(i, 6, 147) * f.Cols + Math.Sin(t * 0.8 + i) * 0.8;
            int c = (int)x, r = (int)y;
            if ((uint)r >= (uint)f.Rows) continue;
            Put(c, r, Hash(i, 7, 149) % 5 == 0 ? 'o' : '.', 0.45 + 0.45 * Hash01(i, 8, 151));
        }

        Grade(in f, 0.44, 0.10, 0.10);
    }

    // =====================================================================
    //  Увядание — цветок из глифов: рост, цветение, медленный наклон,
    //  распад в пыль и тихий сбор обратно. Цикл 38 с, всё по формулам.
    // =====================================================================

    private void SceneWilt(in Frame f)
    {
        ClearGrid();
        const double YS = 2.0;
        double t = f.T;
        const double Period = 38.0;
        double u = ((t % Period) + Period) % Period / Period;

        double grow = SmoothStep(0.02, 0.18, u) * (1 - 0.6 * SmoothStep(0.55, 0.80, u));
        double droop = SmoothStep(0.30, 0.62, u);
        double lost = SmoothStep(0.60, 0.82, u);
        double found = SmoothStep(0.88, 1.0, u);
        double visible = 1 - lost * (1 - found);
        double fall = lost * (1 - found);

        // Фон: тёмная бордовая мгла с вертикальным градиентом.
        for (int r = 0; r < f.Rows; r++)
        {
            double d = r / (double)Math.Max(1, f.Rows - 1);
            for (int c = 0; c < f.Cols; c++)
            {
                double n = Noise(c * 0.11 + t * 0.01, r * 0.16, 173);
                Put(c, r, n > 0.7 ? ':' : '.', 0.025 + 0.07 * n * (0.5 + 0.5 * d));
            }
        }

        double soil = f.Rows * 0.86;
        double sx = f.Cx + Math.Sin(t * 0.05) * 0.6;
        double stemLen = f.Rows * (0.12 + 0.28 * grow);
        double bend = droop * 0.85;
        double headX = sx + bend * stemLen * 0.40;
        double headY = soil - stemLen * Math.Cos(bend * 0.6);

        // Стебель.
        for (double s = 0; s <= stemLen; s += 0.5)
        {
            double q = s / Math.Max(0.001, stemLen);
            double x = sx + bend * stemLen * 0.40 * q * q;
            double nx2 = sx + bend * stemLen * 0.40 * (q + 0.06) * (q + 0.06);
            double dx2 = nx2 - x;
            char g = Math.Abs(dx2) < 0.3 ? '|' : dx2 > 0 ? '\\' : '/';
            PutAt(x, soil - s, g, 0.32 + 0.28 * grow);
        }

        // Листья.
        for (int lf = 0; lf < 2; lf++)
        {
            double q = lf == 0 ? 0.62 : 0.38;
            double lx = sx + bend * stemLen * 0.40 * q * q;
            double ly = soil - stemLen * q;
            double dir = lf == 0 ? 1 : -1;
            double tipX = lx + dir * (2.4 + 2.0 * grow) * (1 - 0.4 * droop);
            double tipY = ly + 0.8 + 1.6 * droop;
            DottedStroke(lx, ly, tipX, tipY, '~', (0.34 + 0.22 * grow) * visible, 0.8, 169 + lf);
        }

        // Цветок: лепестки глифами, при увядании опускаются и гаснут.
        int petals = 12;
        double petalR = (3.4 + 5.2 * grow) * (1 - 0.25 * droop);
        PutAt(headX, headY, '*', 0.90 * visible + 0.05);
        for (int i = 0; i < petals; i++)
        {
            double a = i / (double)petals * Math.Tau + t * 0.03;
            double rx = Math.Cos(a), ry = Math.Sin(a);
            double sag = droop * (0.5 + 0.5 * ry) * 2.4;
            for (double rr = 0.6; rr <= petalR; rr += 0.55)
            {
                double px2 = headX + rx * rr * (1 - 0.28 * droop);
                double py2 = headY + (ry * rr + sag * rr * (rr / Math.Max(0.001, petalR))) / YS;
                double q = rr / Math.Max(0.001, petalR);
                char g = q > 0.82 ? (rx > 0 ? ')' : '(') : q > 0.5 ? ':' : '.';
                PutAt(px2, py2, g, (0.45 + 0.55 * (1 - q)) * visible);
                if (q > 0.35 && q < 0.7) PutAt(px2 + 0.4, py2, '.', 0.30 * visible);
            }
        }

        // Осыпающаяся пыль: падает на землю и собирается обратно.
        for (int i = 0; i < 26; i++)
        {
            double a = Hash01(i, 1, 161) * Math.Tau;
            double rr = 0.8 + 2.8 * Hash01(i, 2, 163);
            double fx0 = headX + Math.Cos(a) * rr;
            double fy0 = headY + Math.Sin(a) * rr / YS;
            double gx = headX + (Hash01(i, 3, 165) - 0.5) * 12;
            double gy = soil + 1 + Hash01(i, 4, 167) * Math.Max(1.0, f.Rows - soil - 1) * 0.9;
            double px2 = fx0 + (gx - fx0) * fall;
            double py2 = fy0 + (gy - fy0) * fall * fall;
            if (fall <= 0.02 || fall >= 0.995) continue;
            PutAt(px2, py2, fall > 0.6 ? '.' : ':', 0.42 + 0.18 * Math.Sin(t * 0.7 + i));
        }

        // Земля: тёмная почва с редкими крупинками.
        for (int r = (int)soil; r < f.Rows; r++)
        {
            double d = (r - soil) / Math.Max(1.0, f.Rows - soil);
            for (int c = 0; c < f.Cols; c++)
            {
                double h = Hash01(c, r, 171);
                Put(c, r, h > 0.5 ? '.' : ',', 0.04 + 0.05 * h + 0.03 * (1 - d));
            }
        }

        GlowPass(2.0, 0.45);
        Grade(in f, 0.58, 0.09, 0.12);
    }

    // =====================================================================
    //  Похоронный дождь — силуэты под дождём, свечи и фонари; чёрный фон,
    //  холодный серый, всё медленное и тихое.
    // =====================================================================

    private void SceneFuneralRain(in Frame f)
    {
        ClearGrid();
        double t = f.T;
        int ground = (int)(f.Rows * 0.86);
        if (ground < 4) ground = 4;
        if (ground > f.Rows - 1) ground = f.Rows - 1;

        // Фон: холодный туман, чуть светлее у земли.
        for (int r = 0; r < f.Rows; r++)
        {
            double d = r / (double)Math.Max(1, f.Rows - 1);
            for (int c = 0; c < f.Cols; c++)
            {
                double n = Noise(c * 0.09 + t * 0.01, r * 0.16, 181);
                double lv = 0.07 + 0.18 * Math.Pow(d, 2.0) + 0.08 * n;
                Put(c, r, n > 0.7 ? ':' : '.', lv);
            }
        }

        // Силуэты фигур: тёмные, еле различимые в тумане.
        for (int i = 0; i < 7; i++)
        {
            double x = f.Cols * (0.08 + 0.84 * Hash01(i, 1, 183));
            double scale = 0.7 + 0.6 * Hash01(i, 2, 185);
            int h = (int)(f.Rows * 0.16 * scale + 3);
            int headR = ground - h;
            int c = (int)Math.Round(x);
            double dark = 0.015 + 0.02 * Hash01(i, 3, 187);
            for (int r = headR; r <= ground; r++)
            {
                Put(c, r, r == ground ? '_' : '|', dark);
                if (r < ground - 1) { Put(c - 1, r, '.', dark * 0.7); Put(c + 1, r, '.', dark * 0.7); }
            }
            for (int dr = -3; dr <= -1; dr++)
                Put(c, headR + dr, dr == -3 ? '_' : '(', dark * 1.4);
            if (Hash01(i, 4, 189) > 0.55)
            {
                for (int dc = -2; dc <= 2; dc++) Put(c + dc, headR - 5, '-', 0.10);
                Put(c - 2, headR - 4, '\\', 0.09);
                Put(c + 2, headR - 4, '/', 0.09);
                Put(c, headR - 4, '|', 0.09);
            }
        }

        // Свечи на земле; пламя медленно дышит.
        for (int i = 0; i < 4; i++)
        {
            int c = (int)(f.Cols * (0.12 + 0.24 * i) + Math.Sin(t * 0.10 + i) * 0.8);
            int r = ground - 1;
            double flick = 0.6 + 0.4 * Math.Sin(t * 3.1 + i * 2.3) * Math.Sin(t * 1.7 + i);
            for (int k = 1; k <= 3; k++) Put(c, r - k, '|', 0.35 + 0.08 * k);
            Put(c, r - 4, flick > 0.7 ? '*' : '^', 0.80 + 0.20 * flick);
            Put(c, r - 5, '.', 0.50 * flick);
            Put(c, r - 6, '.', 0.25 * flick);
            for (int k = 1; k <= 3; k++) Put(c + k, ground, '.', 0.14 * flick);
            for (int k = 1; k <= 3; k++) Put(c - k, ground, '.', 0.14 * flick);
        }

        // Фонари на цепочках сверху.
        for (int i = 0; i < 2; i++)
        {
            int c = (int)(f.Cols * (0.30 + 0.42 * i));
            int top = (int)(f.Rows * 0.04);
            int bottom = (int)(f.Rows * 0.22);
            for (int r = top; r < bottom; r += 2) Put(c, r, '.', 0.16);
            Put(c, bottom, '[', 0.45);
            Put(c + 1, bottom, '.', 0.55);
            Put(c + 2, bottom, ']', 0.45);
            Put(c + 1, bottom + 1, '|', 0.28);
            Put(c + 1, bottom - 1, '-', 0.30);
            Put(c, bottom + 1, '[', 0.42);
            Put(c + 2, bottom + 1, ']', 0.42);
            Put(c + 1, bottom + 2, '*', 0.55 + 0.2 * Math.Sin(t * 1.9 + i));
        }

        // Дождь в три слоя — холодный, ровный.
        for (int li = 0; li < 3; li++)
        {
            int count = 46 - li * 12;
            double speed = 14 + li * 9;
            int len = 3 + li * 2;
            char g = li == 0 ? '.' : li == 1 ? '/' : '|';
            double cycleLen = (f.Rows + len) / speed;
            for (int i = 0; i < count; i++)
            {
                double x = Hash01(i, li, 191) * (f.Cols + 2) - 1;
                double phase = Hash01(i, li, 193);
                double u2 = (((t / cycleLen) + phase) % 1 + 1) % 1;
                int head = (int)Math.Floor(u2 * (f.Rows + len)) - len;
                for (int k = 0; k < len; k++)
                {
                    int r = head - k;
                    if ((uint)r >= (uint)f.Rows) continue;
                    int c = (int)Math.Floor(x);
                    if ((uint)c >= (uint)f.Cols) continue;
                    Put(c, r, k == 0 ? g : '.', (0.26 + 0.14 * li) * (1 - k / (double)len));
                }
            }
        }

        // Мокрый холодный пол: линия земли и редкие отблески.
        for (int c = 0; c < f.Cols; c++)
        {
            Put(c, ground, '_', 0.24 + 0.06 * Hash01(c, 1, 195));
            if (Hash01(c, 2, 197) > 0.82) Put(c, ground + 1, '.', 0.14);
        }

        GlowPass(2.2, 0.62);
        Grade(in f, 0.46, 0.10, 0.10);
    }

    // =====================================================================
    //  Энтропия — упорядоченная решётка частиц детерминированно расползается,
    //  энтропия растёт по формуле, затем короткий сброс и всё возвращается.
    // =====================================================================

    private void SceneEntropy(in Frame f)
    {
        ClearGrid();
        const double YS = 2.0;
        double t = f.T;
        const double Period = 30.0;
        double u = ((t % Period) + Period) % Period / Period;

        // Рост энтропии, короткая агония и мгновенный сброс цикла.
        double e = u < 0.86 ? Math.Pow(u / 0.86, 1.6) : u < 0.94 ? 1 : 1 - (u - 0.94) / 0.06;
        e = Clamp01(e);

        // Фон: холодная сталь и призрачная исходная решётка.
        for (int r = 0; r < f.Rows; r++)
        {
            for (int c = 0; c < f.Cols; c++)
            {
                double n = Noise(c * 0.13, r * 0.18 + t * 0.02, 209);
                Put(c, r, n > 0.7 ? ':' : '.', 0.06 + 0.08 * n);
            }
        }
        int gw = 14, gh = 8;
        double gx0 = f.Cols * 0.16, gy0 = f.Rows * 0.22;
        double gdx = f.Cols * 0.68 / (gw - 1), gdy = f.Rows * 0.55 / (gh - 1);
        for (int iy = 0; iy < gh; iy++)
            for (int ix = 0; ix < gw; ix++)
                PutAt(gx0 + ix * gdx, gy0 + iy * gdy, '.', 0.16 * (1 - e));

        // Частицы: из идеальной решётки — в детерминированный хаос.
        Span<double> px = stackalloc double[gw * gh];
        Span<double> py = stackalloc double[gw * gh];
        for (int iy = 0; iy < gh; iy++)
        {
            for (int ix = 0; ix < gw; ix++)
            {
                int id = iy * gw + ix;
                double ox = gx0 + ix * gdx, oy = gy0 + iy * gdy;
                double dirA = Hash01(id, 1, 211) * Math.Tau;
                double spread = (0.7 + 0.9 * Hash01(id, 2, 213)) * (4 + 14 * Hash01(id, 3, 215));
                double swirl = 1.7 + Hash01(id, 4, 217) * 2.2;
                double rad = spread * Math.Pow(e, 1.3);
                double a = dirA + e * swirl;
                double x = ox + Math.Cos(a) * rad + Math.Sin(t * 0.3 + id) * 0.5 * e;
                double y = oy + Math.Sin(a) * rad * YS * 0.5;
                px[id] = x;
                py[id] = y;
                char g = e < 0.18 ? '+' : e < 0.55 ? '*' : '.';
                PutAt(x, y, g, 0.95 * (1 - 0.25 * e) + 0.05);
                // Следы распада.
                if (e > 0.45 && Hash01(id, 5, 219) > 0.55)
                    PutAt(ox + (x - ox) * 0.6, oy + (y - oy) * 0.6, '.', 0.18);
            }
        }

        // Провода решётки: натягиваются, бледнеют и рвутся.
        for (int iy = 0; iy < gh; iy++)
        {
            for (int ix = 0; ix < gw; ix++)
            {
                int id = iy * gw + ix;
                double lv = 0.36 * (1 - e) * (1 - 0.4 * e);
                if (lv < 0.02) continue;
                if (ix + 1 < gw)
                    DottedStroke(px[id], py[id], px[id + 1], py[id + 1], '-', lv, 0.7, 221, false);
                if (iy + 1 < gh)
                    DottedStroke(px[id], py[id], px[id + gw], py[id + gw], '|', lv, 0.7, 223, false);
            }
        }

        // Шкала энтропии внизу.
        int barW = Math.Min(22, Math.Max(4, f.Cols - 6));
        int barX = (f.Cols - barW) / 2;
        int barY = f.Rows - 2;
        int filled = (int)Math.Round(e * barW);
        Put(barX - 2, barY, 'S', 0.4);
        for (int k = 0; k < barW; k++)
            Put(barX + k, barY, k < filled ? '#' : '-', k < filled ? 0.6 : 0.16);

        GlowPass(1.8, 0.50);
        Grade(in f, 0.45, 0.10, 0.10);
    }

    // =====================================================================
    //  Одинокое окно — тёмная комната, окно с дождём, пустой свет на полу,
    //  одинокое кресло. Минимум цвета, почти неподвижно.
    // =====================================================================

    private void SceneLonelyWindow(in Frame f)
    {
        ClearGrid();
        double t = f.T;
        int wx0 = (int)(f.Cols * 0.16), wx1 = (int)(f.Cols * 0.56);
        int wy0 = (int)(f.Rows * 0.10), wy1 = (int)(f.Rows * 0.60);
        if (wx1 - wx0 < 8) return;
        if (wy1 - wy0 < 6) return;
        int mx = (wx0 + wx1) / 2;
        int my = wy0 + (int)((wy1 - wy0) * 0.42);

        // Тёмная комната: стены, пол, пыль в воздухе.
        for (int r = 0; r < f.Rows; r++)
        {
            double d = r / (double)Math.Max(1, f.Rows - 1);
            for (int c = 0; c < f.Cols; c++)
            {
                double n = Noise(c * 0.12, r * 0.20, 201);
                Put(c, r, n > 0.7 ? ':' : '.', 0.04 + 0.06 * n + 0.015 * d);
            }
        }
        // Обои: едва проступающие вертикальные полосы.
        for (int c = 3; c < f.Cols; c += 6)
            for (int r = 0; r < (int)(f.Rows * 0.82); r += 2)
                if (Hash01(c, r, 203) > 0.45) Put(c, r, '|', 0.07);

        // Окно: холодный свет за стеклом.
        for (int r = wy0 + 1; r < wy1; r++)
        {
            double q = (r - wy0) / (double)Math.Max(1, wy1 - wy0);
            for (int c = wx0 + 1; c < wx1; c++)
            {
                double px = (c + 0.5 - mx) / Math.Max(1.0, (wx1 - wx0) * 0.5);
                double lv = (0.55 + 0.30 * Math.Exp(-px * px * 4.0)) * (1 - 0.30 * q) * (0.65 + 0.35 * Math.Sin(t * 0.15));
                double n = Noise(c * 0.45, r * 0.65 + t * 0.05, 205);
                Put(c, r, lv > 0.55 ? '#' : lv > 0.42 ? ':' : '.', lv * (0.85 + 0.30 * n));
            }
        }
        // Луна за стеклом — бледный диск.
        double moonX = wx0 + (wx1 - wx0) * 0.70;
        double moonY = wy0 + (wy1 - wy0) * 0.30;
        double moonR = Math.Max(1.5, (wx1 - wx0) * 0.11);
        for (int r = wy0 + 1; r < wy1; r++)
        {
            double py = (r + 0.5 - moonY) * 2.0;
            for (int c = wx0 + 1; c < wx1; c++)
            {
                double px = c + 0.5 - moonX;
                double dd = Math.Sqrt(px * px + py * py);
                if (dd > moonR) continue;
                double q = 1 - dd / moonR;
                Put(c, r, q > 0.7 ? '@' : q > 0.4 ? '#' : '.', 0.65 + 0.35 * q);
            }
        }
        // Дождь по стеклу: дорожки медленно ползут вниз.
        for (int i = 0; i < 16; i++)
        {
            int c = wx0 + 1 + Hash(i, 1, 207) % Math.Max(1, wx1 - wx0 - 1);
            if (c == mx) continue;
            double speed = 1.0 + 1.8 * Hash01(i, 2, 209);
            double y = wy0 + 1 + ((Hash01(i, 3, 211) * (wy1 - wy0) + t * speed) % Math.Max(1.0, wy1 - wy0 - 1.0));
            for (int k = 0; k < 6; k++)
            {
                int r = (int)y - k;
                if (r <= wy0 || r >= wy1) break;
                Put(c, r, k == 0 ? 'o' : k < 3 ? '|' : ':', 0.45 + 0.10 * (5 - k));
            }
        }
        // Рама и переплёт.
        for (int c = wx0; c <= wx1; c++) { Put(c, wy0, '#', 0.55); Put(c, wy1, '#', 0.62); }
        for (int r = wy0; r <= wy1; r++) { Put(wx0, r, '|', 0.52); Put(wx1, r, '|', 0.55); }
        for (int r = wy0 + 1; r < wy1; r++) Put(mx, r, '|', 0.45);
        for (int c = wx0 + 1; c < wx1; c++) Put(c, my, '-', 0.42);
        Put(mx, my, '+', 0.55);
        for (int c = wx0 - 1; c <= wx1 + 1; c++) Put(c, wy1 + 1, '=', 0.35);

        // Пустой свет на полу.
        int floorY = (int)(f.Rows * 0.82);
        for (int c = 0; c < f.Cols; c++) Put(c, floorY, '-', 0.20);
        for (int r = wy1 + 2; r < f.Rows; r++)
        {
            double q = (r - wy1) / (double)Math.Max(1, f.Rows - wy1);
            double left = wx0 - q * f.Cols * 0.10;
            double right = wx1 + q * f.Cols * 0.05;
            for (int c = (int)left; c <= (int)right; c++)
            {
                if ((uint)c >= (uint)f.Cols) continue;
                double edge = Math.Min((c - left) / 3.0, (right - c) / 3.0);
                if (edge < 0) continue;
                Put(c, r, edge > 1 ? '.' : ':', 0.16 + 0.16 * Math.Min(1, edge));
            }
        }

        // Одинокое кресло справа, спиной к нам.
        int chx = (int)(f.Cols * 0.78);
        int chTop = (int)(f.Rows * 0.55);
        int chBase = (int)(f.Rows * 0.82);
        for (int r = chTop; r <= chBase; r++)
        {
            double q = (r - chTop) / (double)Math.Max(1, chBase - chTop);
            double half = q < 0.55 ? 4 : 5;
            PutAt(chx - half, r, '|', 0.24);
            PutAt(chx + half, r, '|', 0.24);
            PutAt(chx - half + 1, r, '.', 0.09);
            PutAt(chx + half - 1, r, '.', 0.09);
            if (r > chBase - 3)
                for (int c = (int)(chx - half); c <= (int)(chx + half); c++) Put(c, r, '_', 0.20);
        }
        for (int c = chx - 5; c <= chx + 5; c++) Put(c, chTop, '-', 0.30);
        Put(chx - 5, chTop - 1, '.', 0.12);
        Put(chx + 5, chTop - 1, '.', 0.12);

        // Пылинки в луче окна.
        for (int i = 0; i < 26; i++)
        {
            double x = wx0 + 1 + Hash01(i, 4, 213) * (wx1 - wx0 - 1);
            double y = wy0 + 2 + ((Hash01(i, 5, 215) * (wy1 - wy0) + t * (0.25 + 0.3 * Hash01(i, 6, 217))) % Math.Max(1.0, wy1 - wy0 - 2.0));
            if (Hash01(i, 7, 219) < 0.45) continue;
            PutAt(x + Math.Sin(t * 0.3 + i) * 0.6, y, '.', 0.26 + 0.18 * Hash01(i, 8, 221));
        }

        GlowPass(2.2, 0.55);
        Grade(in f, 0.58, 0.06, 0.08);
    }

    // =====================================================================
    //  УМИРОТВОРЕНИЕ
    //  Шесть тихих сцен: медленные периоды 10–30 с, мягкие пастельные
    //  палитры, никакого глитча, крика и резких движений.
    // =====================================================================

    // =====================================================================
    //  Тихий снег — мягкий снег над тёмным лесом, приглушённые сине-серые
    //  тона; всё движется медленно, без порывов.
    // =====================================================================

    private void SceneQuietSnow(in Frame f)
    {
        ClearGrid();
        double t = f.T;
        int far = (int)(f.Rows * 0.66);
        int near = (int)(f.Rows * 0.80);
        if (far < 6) far = 6;

        // Небо: приглушённый сине-серый градиент.
        for (int r = 0; r < f.Rows; r++)
        {
            double d = r / (double)Math.Max(1, f.Rows - 1);
            for (int c = 0; c < f.Cols; c++)
            {
                double n = Noise(c * 0.10 + t * 0.01, r * 0.14, 301);
                double lv = 0.10 + 0.12 * n + 0.08 * Math.Pow(d, 1.6);
                Put(c, r, n > 0.68 ? ':' : '.', lv);
            }
        }
        // Дальний лес: мягкий частокол елей.
        for (int c = 0; c < f.Cols; c += 2)
        {
            int h = 3 + Hash(c, 1, 303) % 5;
            int top = far - h;
            for (int k = 0; k <= h; k++)
            {
                int r = top + k;
                int half = 1 + k / 3;
                for (int dc = -half; dc <= half; dc += 2)
                    PutAt(c + dc, r, dc == 0 ? '|' : (dc < 0 ? '/' : '\\'), 0.18 + 0.02 * k);
            }
        }
        // Ближний лес: темнее и крупнее.
        for (int c = 3; c < f.Cols; c += 5)
        {
            int h = 5 + Hash(c, 2, 305) % 7;
            int top = near - h;
            for (int k = 0; k <= h; k++)
            {
                int r = top + k;
                double half = 1 + k * 0.42;
                for (double dc = -half; dc <= half; dc += 1)
                {
                    if (Hash01(c + (int)dc, r, 307) < 0.45) continue;
                    PutAt(c + dc, r, Math.Abs(dc) > half - 0.6 ? (dc < 0 ? '/' : '\\') : '.', 0.12 + 0.015 * k);
                }
            }
            for (int r = near; r < Math.Min(f.Rows, near + 4); r++) Put(c, r, '|', 0.10);
        }

        // Снежный наст.
        for (int c = 0; c < f.Cols; c++)
        {
            double top2 = f.Rows - 2.2 - 1.4 * Math.Sin(c * 0.09 + 0.6) - 0.8 * Math.Sin(c * 0.21);
            int r0 = (int)Math.Floor(top2);
            for (int r = r0; r < f.Rows; r++)
                Put(c, r, r == r0 ? '~' : ':', 0.18 + 0.03 * (r - r0));
        }

        // Снег в три слоя: тихий, ровный, без ветра.
        for (int li = 0; li < 3; li++)
        {
            int count = li == 0 ? 70 : li == 1 ? 42 : 22;
            double speed = li == 0 ? 1.0 : li == 1 ? 1.7 : 2.5;
            char g = li == 2 ? '*' : '.';
            for (int i = 0; i < count; i++)
            {
                double sp = speed * (0.70 + 0.50 * Hash01(i, li, 311));
                double y = ((Hash01(i, li, 313) * f.Rows + t * sp) % f.Rows + f.Rows) % f.Rows;
                double x = ((Hash01(i, li, 315) * f.Cols + Math.Sin(t * 0.10 + i * 0.7 + li) * 1.2) % f.Cols + f.Cols) % f.Cols;
                double lv = li == 0 ? 0.45 : li == 1 ? 0.65 : 0.85;
                Put((int)x, (int)y, g, lv);
            }
        }

        Grade(in f, 0.42, 0.04, 0.09);
    }

    // =====================================================================
    //  Тихая вода — почти неподвижная гладь, редкие круги от капель,
    //  отражения и пастельный сине-зелёный покой.
    // =====================================================================

    private void SceneStillWater(in Frame f)
    {
        ClearGrid();
        double t = f.T;
        int horizon = (int)(f.Rows * 0.38);
        if (horizon < 3) horizon = 3;
        if (horizon > f.Rows - 4) horizon = f.Rows - 4;

        // Небо: бледная пастельная дымка.
        for (int r = 0; r < horizon; r++)
        {
            double q = r / (double)horizon;
            for (int c = 0; c < f.Cols; c++)
            {
                double n = Noise(c * 0.08 + t * 0.005, r * 0.10, 321);
                double lv = 0.42 + 0.22 * q + 0.14 * n;
                Put(c, r, n > 0.6 ? ':' : '.', lv);
            }
        }
        // Дальний берег: тонкая полоса и редкие деревца.
        for (int c = 0; c < f.Cols; c++)
            Put(c, horizon, Hash01(c, 1, 323) > 0.3 ? '_' : '~', 0.32);
        for (int i = 0; i < 9; i++)
        {
            int c = Hash(i, 2, 325) % f.Cols;
            int h = 1 + Hash(i, 3, 327) % 3;
            for (int k = 1; k <= h; k++) Put(c, horizon - k, k == h ? '.' : '|', 0.18);
        }

        // Вода: почти неподвижные полосы, отражение неба.
        for (int r = horizon + 1; r < f.Rows; r++)
        {
            double q = (r - horizon) / (double)Math.Max(1, f.Rows - horizon);
            for (int c = 0; c < f.Cols; c++)
            {
                double ripple = Math.Sin(c * 0.14 + t * 0.10 + q * 4.0) * Math.Sin(c * 0.05 - t * 0.07);
                double mirror = 0.40 * (1 - q) * (0.7 + 0.3 * Math.Sin(c * 0.09 + t * 0.04));
                double lv = 0.12 + 0.18 * ripple + mirror + 0.06 * q;
                char g = ripple > 0.55 ? '~' : ripple > 0.25 ? '-' : '.';
                Put(c, r, g, lv);
            }
        }
        // Вертикальные отражения берега.
        for (int i = 0; i < 9; i++)
        {
            int c = Hash(i, 2, 325) % f.Cols;
            for (int r = horizon + 1; r < Math.Min(f.Rows, horizon + 5); r++)
                if (Hash01(c, r, 329) > 0.55) PutAt(c + Math.Sin(t * 0.2 + r) * 0.3, r, '.', 0.14);
        }

        // Редкие круги от капель: у каждой капли свой медленный период.
        for (int d = 0; d < 5; d++)
        {
            double period = 9.0 + 5.0 * Hash01(d, 1, 331);
            double phase = Hash01(d, 2, 333) * period;
            double tau = ((t + phase) % period + period) % period;
            double fade = 1 - tau / (period * 0.7);
            if (fade <= 0) continue;
            double dr = tau * 1.6 + 0.8;
            double dcx = f.Cols * (0.16 + 0.68 * Hash01(d, 3, 335));
            double dcy = horizon + 2 + (f.Rows - horizon - 4) * Hash01(d, 4, 337);
            for (int r = horizon + 1; r < f.Rows; r++)
            {
                double py = (r + 0.5 - dcy) * 1.8;
                for (int c = 0; c < f.Cols; c++)
                {
                    double px = c + 0.5 - dcx;
                    double rr = Math.Sqrt(px * px + py * py);
                    if (Math.Abs(rr - dr) > 0.55) continue;
                    double lv = 0.65 * fade;
                    Put(c, r, rr > dr ? '~' : '.', lv);
                }
            }
            if (tau < 0.5 && (uint)(int)dcy < (uint)f.Rows) Put((int)dcx, (int)dcy, '*', 0.45 * (1 - tau / 0.5));
        }

        Grade(in f, 0.36, 0.04, 0.08);
    }

    // =====================================================================
    //  Медленное дыхание — минимализм: мягкие волны и частицы, синхронные
    //  с дыханием 5.2 с, тёплый тусклый свет в центре.
    // =====================================================================

    private void SceneSlowBreath(in Frame f)
    {
        ClearGrid();
        const double YS = 2.0;
        double t = f.T;
        const double Period = 5.2;
        double bp = ((t % Period) + Period) % Period / Period;
        double breath = 0.5 - 0.5 * Math.Cos(bp * Math.Tau);
        breath = Ease(breath);

        // Фон: тёплая тьма с мягким свечением в центре.
        for (int r = 0; r < f.Rows; r++)
        {
            double py = (r + 0.5 - f.Cy) * YS;
            for (int c = 0; c < f.Cols; c++)
            {
                double px = c + 0.5 - f.Cx;
                double rd = Math.Sqrt(px * px + py * py);
                double glow = Math.Exp(-rd / Math.Max(3.0, f.Rows * 0.35));
                double lv = 0.08 + 0.22 * glow * (0.55 + 0.45 * breath) + 0.05 * Noise(c * 0.12, r * 0.18, 341);
                Put(c, r, glow > 0.45 ? ':' : '.', lv);
            }
        }
        // Мягкие волны: медленные кольца, дышат вместе с центром.
        for (int k = 0; k < 4; k++)
        {
            double phase = ((t / 16.0 + k * 0.25) % 1 + 1) % 1;
            double rr0 = phase * f.Cols * 0.55 + 2;
            double fade = (1 - phase) * (0.35 + 0.65 * breath);
            for (int r = 0; r < f.Rows; r++)
            {
                double py = (r + 0.5 - f.Cy) * YS;
                for (int c = 0; c < f.Cols; c++)
                {
                    double px = c + 0.5 - f.Cx;
                    double rd = Math.Sqrt(px * px + py * py);
                    if (Math.Abs(rd - rr0) > 0.7) continue;
                    Put(c, r, '.', 0.50 * fade);
                }
            }
        }
        // Частицы: медленно дышат внутрь и наружу.
        for (int i = 0; i < 56; i++)
        {
            double a = Hash01(i, 1, 343) * Math.Tau;
            double rad0 = (0.15 + 0.35 * Hash01(i, 2, 345)) * f.Cols;
            double rad = rad0 * (0.86 + 0.22 * breath) + Math.Sin(t * 0.12 + i) * 0.4;
            double x = f.Cx + Math.Cos(a + t * 0.02) * rad;
            double y = f.Cy + Math.Sin(a + t * 0.02) * rad * 0.55;
            double lv = 0.55 + 0.40 * breath * (0.6 + 0.4 * Hash01(i, 3, 347));
            PutAt(x, y, Hash(i, 4, 349) % 6 == 0 ? '*' : '.', lv);
        }

        GlowPass(2.8, 0.60);
        Grade(in f, 0.34, 0.03, 0.07);
    }

    // =====================================================================
    //  Свеча — одна свеча в темноте: тихое пламя, мягкий ореол, без драмы.
    // =====================================================================

    private void SceneCandlelight(in Frame f)
    {
        ClearGrid();
        double t = f.T;
        int table = (int)(f.Rows * 0.86);
        if (table < 5) table = 5;
        if (table > f.Rows - 1) table = f.Rows - 1;
        double cx = f.Cx + Math.Sin(t * 0.17) * 0.35;
        int candleTop = table - (int)(f.Rows * 0.30);

        // Фон: тёплая почти-тьма.
        for (int r = 0; r < f.Rows; r++)
        {
            double d = r / (double)Math.Max(1, f.Rows - 1);
            for (int c = 0; c < f.Cols; c++)
            {
                double n = Noise(c * 0.11 + t * 0.01, r * 0.16, 351);
                Put(c, r, n > 0.72 ? ':' : '.', 0.05 + 0.07 * n + 0.03 * Math.Pow(d, 2));
            }
        }
        // Стол: тёплый отсвет у свечи.
        for (int c = (int)cx - 9; c <= (int)cx + 9; c++)
        {
            if ((uint)c >= (uint)f.Cols) continue;
            double near2 = 1 - Math.Abs(c - cx) / 9.0;
            Put(c, table, Hash01(c, 1, 353) > 0.3 ? '-' : '_', 0.18 + 0.20 * near2);
        }

        // Свеча: тело с потёками воска.
        for (int r = candleTop; r < table; r++)
        {
            PutAt(cx - 1.6, r, '|', 0.62);
            PutAt(cx + 1.6, r, '|', 0.62);
            PutAt(cx - 0.6, r, '.', 0.38);
            PutAt(cx + 0.6, r, '.', 0.38);
            PutAt(cx, r, ':', 0.45);
            if (Hash01((int)cx, r, 355) > 0.84) PutAt(cx - 2.0, r, ':', 0.48);
        }
        PutAt(cx - 1.6, candleTop - 1, '(', 0.70);
        PutAt(cx + 1.6, candleTop - 1, ')', 0.70);
        for (double dc = -1.2; dc <= 1.2; dc += 0.6) PutAt(cx + dc, candleTop - 1, '=', 0.55);
        PutAt(cx, candleTop - 2, '|', 0.85);

        // Пламя: медленно и тихо колеблется.
        double flick = 0.82 + 0.12 * Math.Sin(t * 1.6) + 0.06 * Math.Sin(t * 2.9 + 1.3);
        double wob = Math.Sin(t * 1.1) * 0.25;
        for (int k = 0; k < 6; k++)
        {
            double yy = candleTop - 3 - k;
            double w = (1.55 - k * 0.22) * (0.85 + 0.25 * flick);
            if (w <= 0) break;
            for (double dc = -w; dc <= w; dc += 0.5)
            {
                double ed = Math.Abs(dc) / w;
                double lv = (0.70 + 0.30 * (1 - ed)) * flick * (1 - 0.04 * k);
                char g = ed < 0.35 ? '@' : ed < 0.70 ? '*' : '.';
                PutAt(cx + dc + wob * k * 0.3, yy, g, lv);
            }
        }
        PutAt(cx + wob, candleTop - 3, '+', 0.95 * flick);

        // Тёплый ореол.
        GlowPass(4.0, 0.70);
        Grade(in f, 0.50, 0.05, 0.08);
    }

    // =====================================================================
    //  Рассветный туман — бледный туманный рассвет, силуэты холмов и
    //  деревьев, очень медленный дрейф, розово-серая палитра.
    // =====================================================================

    private void SceneDawnMist(in Frame f)
    {
        ClearGrid();
        double t = f.T;
        int horizon = (int)(f.Rows * 0.62);
        if (horizon < 6) horizon = 6;
        if (horizon > f.Rows - 3) horizon = f.Rows - 3;

        // Небо: рассветный градиент, светлее у горизонта.
        for (int r = 0; r < f.Rows; r++)
        {
            double q = r / (double)Math.Max(1, f.Rows - 1);
            for (int c = 0; c < f.Cols; c++)
            {
                double n = Noise(c * 0.07 + t * 0.008, r * 0.12, 361);
                double lv = 0.16 + 0.22 * q + 0.12 * n;
                if (q > 0.5) lv += 0.08 * (1 - Math.Abs(c - f.Cx) / Math.Max(1.0, f.Cx));
                Put(c, r, n > 0.65 ? ':' : '.', lv);
            }
        }
        // Бледное солнце в дымке.
        double sunX = f.Cx, sunY = horizon - f.Rows * 0.16;
        double sunR = Math.Max(1.8, f.Rows * 0.10);
        for (int r = 0; r < horizon; r++)
        {
            double py = (r + 0.5 - sunY) * 2.0;
            for (int c = 0; c < f.Cols; c++)
            {
                double px = c + 0.5 - sunX;
                double dd = Math.Sqrt(px * px + py * py);
                if (dd > sunR * 1.6) continue;
                double lv = Math.Max(0, 1 - dd / (sunR * 1.6));
                Put(c, r, lv > 0.45 ? '#' : '.', 0.42 + 0.38 * lv);
            }
        }

        // Холмы: три плана, всё бледнее к дали.
        for (int layer = 0; layer < 3; layer++)
        {
            double baseY = horizon + layer * f.Rows * 0.075;
            double amp = f.Rows * (0.055 - layer * 0.008);
            double tone = 0.13 - layer * 0.03;
            for (int c = 0; c < f.Cols; c++)
            {
                double top = baseY - amp * Math.Sin(c * 0.035 + layer * 2.1 + t * 0.004)
                    - amp * 0.4 * Math.Sin(c * 0.11 + layer);
                int r0 = (int)Math.Floor(top);
                for (int r = r0; r < f.Rows; r++)
                {
                    if ((uint)r >= (uint)f.Rows) break;
                    Put(c, r, r == r0 ? '~' : '.', tone + (r - r0) * 0.004);
                }
            }
        }
        // Деревья на ближнем холме.
        for (int i = 0; i < 7; i++)
        {
            int c = (int)(f.Cols * (0.08 + 0.84 * Hash01(i, 1, 363)));
            int baseR = horizon + (int)(f.Rows * 0.14);
            int h = 4 + Hash(i, 2, 365) % 4;
            for (int k = 0; k <= h; k++)
            {
                double half = 0.6 + k * 0.42;
                int r = baseR - k;
                if ((uint)r >= (uint)f.Rows) continue;
                for (double dc = -half; dc <= half; dc += 1)
                    if (Hash01(c + (int)dc, r, 367) > 0.4) PutAt(c + dc, r, Math.Abs(dc) > half - 0.6 ? (dc < 0 ? '/' : '\\') : '.', 0.11);
            }
        }

        // Туманные полосы: медленно плывут и тают.
        for (int k = 0; k < 4; k++)
        {
            double bandY = horizon - f.Rows * 0.10 + k * f.Rows * 0.055;
            for (int c = 0; c < f.Cols; c++)
            {
                double wob = Math.Sin(c * 0.06 + t * 0.05 + k * 1.7) * 1.5;
                int r = (int)Math.Floor(bandY + wob);
                if ((uint)r >= (uint)f.Rows) continue;
                double lv = 0.16 + 0.08 * Math.Sin(c * 0.13 + t * 0.03 + k);
                Put(c, r, '~', lv);
            }
        }

        Grade(in f, 0.42, 0.04, 0.09);
    }

    // =====================================================================
    //  Сад после дождя — капли на листьях и траве, спокойный зелёный,
    //  лёгкое покачивание, тихий свет после дождя.
    // =====================================================================

    private void SceneGardenAfterRain(in Frame f)
    {
        ClearGrid();
        double t = f.T;
        int ground = (int)(f.Rows * 0.88);
        if (ground < 6) ground = 6;
        if (ground > f.Rows - 1) ground = f.Rows - 1;

        // Фон: зелёно-серая дымка после дождя.
        for (int r = 0; r < f.Rows; r++)
        {
            double d = r / (double)Math.Max(1, f.Rows - 1);
            for (int c = 0; c < f.Cols; c++)
            {
                double n = Noise(c * 0.10 + t * 0.01, r * 0.15, 371);
                double lv = 0.04 + 0.10 * n + 0.05 * Math.Pow(d, 1.4);
                Put(c, r, n > 0.68 ? ':' : '.', lv);
            }
        }

        // Трава: длинные травинки, тихо качаются.
        for (int c = 0; c < f.Cols; c += 2)
        {
            double ph = Hash01(c, 1, 373) * Math.Tau;
            double sway = 0.55 * Math.Sin(t * 0.16 + ph);
            double h = 3 + Hash(c, 2, 375) % 6;
            double px = c + 0.5;
            for (int k = 0; k < h; k++)
            {
                double x = c + 0.5 + sway * Math.Pow(k / (double)h, 2);
                int r = ground - k;
                if ((uint)r >= (uint)f.Rows) continue;
                double dx = x - px;
                char g = Math.Abs(dx) < 0.35 ? '|' : dx > 0 ? '/' : '\\';
                PutAt(x, r, g, 0.22 + 0.02 * k);
                px = x;
            }
        }

        // Листья с каплями: тёмные пятна и блики.
        for (int i = 0; i < 5; i++)
        {
            double lx = f.Cols * (0.12 + 0.76 * Hash01(i, 3, 377));
            double ly = ground - f.Rows * (0.16 + 0.16 * Hash01(i, 4, 379));
            double rr = Math.Max(2.0, f.Rows * 0.055);
            double sway = 0.3 * Math.Sin(t * 0.12 + i);
            for (int r = (int)(ly - rr * 2); r <= (int)(ly + rr * 2); r++)
            {
                if ((uint)r >= (uint)f.Rows) continue;
                double py = (r + 0.5 - ly) * 0.9;
                for (int c = (int)(lx - rr); c <= (int)(lx + rr); c++)
                {
                    double px = c + 0.5 - lx - sway;
                    double d = Math.Sqrt(px * px + py * py);
                    if (d > rr) continue;
                    double lv = 0.18 + 0.14 * (1 - d / rr) + 0.06 * Hash01(c, r, 381);
                    char lg = d > rr - 0.6 ? (px > 0 ? ')' : '(') : Math.Abs(py) < 0.5 ? '~' : '.';
                    Put(c, r, lg, lv * (d > rr - 0.6 ? 1.0 : 0.75));
                }
            }
            // Капля на кончике листа и её медленная дорожка.
            double drop = Hash01(i, 5, 383);
            double dy = 1.5 + drop * 2.0;
            PutAt(lx + rr * 0.6, ly + dy, 'o', 0.85);
            PutAt(lx + rr * 0.6, ly + dy - 1, '.', 0.35);
        }

        // Земля: мокрая почва.
        for (int r = ground; r < f.Rows; r++)
            for (int c = 0; c < f.Cols; c++)
                Put(c, r, Hash01(c, r, 385) > 0.4 ? '.' : ',', 0.07 + 0.04 * Hash01(c, r, 387));

        // Редкие капли с листьев — раз в несколько секунд.
        for (int i = 0; i < 3; i++)
        {
            double period = 8.0 + 6.0 * Hash01(i, 6, 389);
            double tau = ((t + Hash01(i, 7, 391) * period) % period + period) % period;
            double fall = Clamp01((tau - (period - 1.4)) / 1.4);
            if (fall <= 0) continue;
            double x = f.Cols * (0.18 + 0.62 * Hash01(i, 8, 393));
            double y = ground - f.Rows * 0.20 + fall * f.Rows * 0.20;
            PutAt(x, y, 'o', 0.70 * (1 - fall * 0.5));
        }

        GlowPass(1.8, 0.45);
        Grade(in f, 0.42, 0.05, 0.09);
    }

    // =====================================================================
    //  АТМОСФЕРНЫЕ СЦЕНЫ ПО РЕФЕРЕНСАМ
    //  Оригинальные реализации: золотые кои, чёрная дыра, глитч-лицо,
    //  багровый глаз, неоновый паук, нейросеть. Палитры и свечение — наши,
    //  нижеперечисленные глифы и маски — тоже.
    // =====================================================================

    // =====================================================================
    //  Золотые кои — две рыбы из мелких глифов плывут по чёрной воде:
    //  S-тела, веера плавников, блики, редкая рябь и взвесь.
    // =====================================================================

    private void SceneKoi(in Frame f)
    {
        ClearGrid();
        const double YS = 1.8;
        double t = f.T;
        double beat = 4.6 + 2.0 * f.Pulse + (f.Bpm > 30 ? Math.Min(3.0, f.Bpm / 120.0) : 0.0);

        for (int fi = 0; fi < 2; fi++)
        {
            double ph = fi * 2.1 + 0.7;
            double scale = fi == 0 ? 1.0 : 0.72;
            double ax = (fi == 0 ? 0.30 : 0.23) * f.Cols;
            double ay = (fi == 0 ? 0.20 : 0.15) * f.Rows;
            double wx = fi == 0 ? 0.19 : 0.27;
            double wy = fi == 0 ? 0.24 : 0.17;
            double fx = f.Cx + ax * Math.Sin(t * wx + ph);
            double fy = f.Cy + ay * Math.Sin(t * wy + ph * 1.6 + 1.1);
            double vx = ax * wx * Math.Cos(t * wx + ph);
            double vy = ay * wy * Math.Cos(t * wy + ph * 1.6 + 1.1) * YS;
            double ang = Math.Atan2(vy, vx) + 0.06 * Math.Sin(t * 0.4 + fi);
            double ca = Math.Cos(ang), sa = Math.Sin(ang);
            double len = (fi == 0 ? 10.5 : 8.8) * scale;
            double wid = (fi == 0 ? 4.6 : 3.8) * scale;
            double ph2 = ph * 1.7;

            void LocalPut(double lu, double lv, char lg, double ll)
            {
                double lx = lu * len, ly = lv * wid;
                double sx = fx + lx * ca - ly * sa;
                double sy = fy + (lx * sa + ly * ca) / YS;
                PutAt(sx, sy, lg, ll);
            }

            int reach = (int)(len * 1.9 + wid * 2.5) + 2;
            int c0 = (int)fx, r0 = (int)fy;
            for (int r = r0 - reach; r <= r0 + reach; r++)
            {
                if ((uint)r >= (uint)f.Rows) continue;
                double py = (r + 0.5 - fy) * YS;
                for (int c = c0 - reach; c <= c0 + reach; c++)
                {
                    if ((uint)c >= (uint)f.Cols) continue;
                    double px = c + 0.5 - fx;
                    double u = (px * ca + py * sa) / len;
                    double v = (-px * sa + py * ca) / wid;
                    double sway = 0.20 * Math.Sin(u * 4.6 - t * beat + ph2) * (0.35 + 0.65 * Clamp01((1.15 - u) * 0.5));
                    double vv = v - sway;

                    if (u >= -0.86 && u <= 0.92)
                    {
                        double ss = (0.92 - u) / 1.78;
                        double hb = 0.80 * Math.Pow(Math.Max(0, Math.Sin(Math.PI * (0.06 + 0.94 * Clamp01(ss)))), 0.62);
                        if (hb < 0.03) continue;
                        double d = Math.Abs(vv) / hb;
                        if (d > 1) continue;
                        double patch = Noise(u * 2.6 + fi * 4.1, vv * 2.4, 47 + fi);
                        double scales = 0.5 + 0.5 * Math.Sin(u * 15 + Math.Sin(vv * 5.5 + t * 2.4) * 1.6 + t * 1.2);
                        double lv = 0.55 + 0.35 * (1 - d * d) + 0.10 * scales * (1 - d) + 0.16 * (patch > 0.58 ? 1 : 0);
                        if (d > 0.88) lv -= 0.20;
                        lv += 0.14 * f.Pulse * (1 - d);
                        char g = d < 0.30 ? '#' : d < 0.58 ? '*' : d < 0.76 ? '+' : d < 0.92 ? ':' : d < 0.97 ? ';' : '.';
                        Put(c, r, g, lv);
                    }
                    else if (u < -0.86 && u > -1.32)
                    {
                        double ft = Clamp01((-0.86 - u) / 0.46);
                        double tailW = 0.24 + 0.95 * ft;
                        if (u < -1.12 && Math.Abs(vv) < 0.32 * ((-1.12 - u) / 0.20)) continue;
                        if (Math.Abs(vv) > tailW) continue;
                        double d = Math.Abs(vv) / tailW;
                        double lv = (0.38 + 0.34 * (1 - d)) * (1 - 0.30 * ft) + 0.10 * f.Pulse;
                        char g = d > 0.85 ? '.' : ft > 0.65 ? ':' : '~';
                        Put(c, r, g, lv);
                    }
                }
            }
            // Плавники: два грудных веера.
            for (int side = -1; side <= 1; side += 2)
            {
                double finPh = Math.Sin(t * beat * 0.7 + fi * 1.3 + (side > 0 ? 1.7 : 0));
                for (int k = 0; k <= 6; k++)
                {
                    double q = k / 6.0;
                    double fu = 0.34 - 0.55 * q;
                    double fv = side * (0.42 + 0.55 * q + 0.10 * finPh * q);
                    if (Hash01(k, side + 3, 53 + fi) < 0.25) continue;
                    LocalPut(fu, fv, q > 0.7 ? '.' : '~', 0.30 + 0.28 * (1 - q));
                }
            }
            // Блик на спине и глаза.
            for (int k = 0; k < 3; k++)
            {
                double gl = 0.5 + 0.5 * Math.Sin(t * 1.1 + k * 2.1 + fi);
                LocalPut(0.52 - k * 0.28, k == 1 ? 0.20 : -0.18, gl > 0.75 ? '@' : '*', 0.80 + 0.18 * gl);
            }
            LocalPut(0.74, 0.20, 'o', 0.85);
            LocalPut(0.74, -0.20, 'o', 0.85);
        }

        GlowPass(2.6, 0.60);

        // Рябь на воде — редкие расходящиеся кольца.
        for (int r = 0; r < f.Rows; r++)
        {
            double py = (r + 0.5 - f.Cy) * YS;
            for (int c = 0; c < f.Cols; c++)
            {
                double px = c + 0.5 - f.Cx;
                double rd = Math.Sqrt(px * px + py * py);
                double phase = Frac(rd * 0.055 - f.T * 0.06);
                if (phase > 0.02) continue;
                double lv = 0.28 * Clamp01(1 - rd / (f.Cols * 0.7)) * (0.55 + 0.45 * Math.Sin(f.T * 0.5));
                PutIfEmpty(c, r, '.', lv);
            }
        }
        // Частицы взвеси.
        for (int i = 0; i < 40; i++)
        {
            double sp = 0.12 + 0.25 * Hash01(i, 1, 55);
            double y = ((Hash01(i, 2, 57) * f.Rows + t * sp) % f.Rows + f.Rows) % f.Rows;
            double x = ((Hash01(i, 3, 59) * f.Cols + Math.Sin(t * 0.2 + i) * 1.5) % f.Cols + f.Cols) % f.Cols;
            PutIfEmpty((int)x, (int)y, '.', 0.18 + 0.16 * Hash01(i, 4, 61));
        }

        Backdrop(in f, 0.02, 0.05, 63);
        Grade(in f, 0.48, 0.09, 0.11);
    }

    // =====================================================================
    //  Чёрная дыра — чёрный горизонт событий, наклонённый аккреционный диск
    //  из оранжево-белых колец, фотонное кольцо, яркая доплеровская сторона
    //  и звёзды; диск вращается и «дышит» от пульса.
    // =====================================================================

    private void SceneBlackHole(in Frame f)
    {
        ClearGrid();
        const double YS = 2.0;
        double t = f.T;
        double pulse = f.Pulse;
        double cx = f.Cx, cy = f.Cy;
        double rh = Math.Min(f.Cols * 0.20, f.Rows * 0.55);
        double outer = rh * 3.3;
        double breathe = 1 + 0.05 * Math.Sin(t * (0.35 + 0.6 * pulse)) + 0.05 * pulse;
        double spin = t * (0.16 + 0.20 * pulse);

        // Фон: тусклый багровый сумрак.
        Backdrop(in f, 0.02, 0.04, 221);

        // Звёзды далеко от диска.
        for (int i = 0; i < 80; i++)
        {
            int c = Hash(i, 1, 223) % f.Cols;
            int r = Hash(i, 2, 225) % f.Rows;
            double tw = 0.5 + 0.5 * Math.Sin(t * (0.3 + Hash01(i, 3, 227) * 1.5) + i);
            if (tw < 0.25) continue;
            Put(c, r, Hash(i, 4, 229) % 7 == 0 ? '+' : '.', 0.22 + 0.50 * tw);
        }

        // Аккреционный диск.
        for (int r = 0; r < f.Rows; r++)
        {
            double py = (r + 0.5 - cy) * YS;
            for (int c = 0; c < f.Cols; c++)
            {
                double px = c + 0.5 - cx;
                double horizon = Math.Sqrt(px * px + py * py);
                if (horizon < rh * 0.98) continue;   // горизонт останется чёрным
                double py2 = py / 0.30;
                double rd = Math.Sqrt(px * px + py2 * py2);
                double lv = 0;
                double ringD = Math.Abs(horizon - rh * 1.06 * breathe);
                if (ringD < rh * 0.06)
                    lv = (1 - ringD / (rh * 0.06)) * 0.95;
                if (rd > rh * 1.12 && rd < outer)
                {
                    double k = (rd - rh * 1.12) / (outer - rh * 1.12);
                    double env = SmoothStep(0, 0.10, k) * (1 - SmoothStep(0.72, 1, k));
                    double ang = Math.Atan2(py2, px);
                    double swirl = ang * 2 + Math.Log(Math.Max(1e-3, rd / rh)) * 3.2 - spin * 2.6;
                    double arms = 0.5 + 0.5 * Math.Sin(swirl * 2.0);
                    double bands = 0.5 + 0.5 * Math.Sin(rd * 1.15 - t * 0.9 + Math.Sin(ang * 3 + spin) * 0.8);
                    double doppler = 0.55 + 0.85 * Clamp01(0.5 - 0.5 * px / Math.Max(1e-3, rd));
                    double heat = 1 - k;
                    double dl = env * (0.45 + 0.65 * bands) * (0.55 + 0.55 * arms) * doppler * (0.65 + 0.45 * heat) * breathe;
                    if (k < 0.16) dl = Math.Max(dl, 0.95 * (1 - k / 0.16));
                    if (dl > lv) lv = dl;
                }
                if (lv < 0.05) continue;
                Put(c, r, RampGlyph(" .:-=+*#%@", lv), Math.Min(0.98, lv));
            }
        }

        // Чёрный горизонт событий — прозрачная пустота.
        for (int r = 0; r < f.Rows; r++)
        {
            double py = (r + 0.5 - cy) * YS;
            for (int c = 0; c < f.Cols; c++)
            {
                double px = c + 0.5 - cx;
                if (Math.Sqrt(px * px + py * py) < rh * 0.96) Put(c, r, ' ', 0);
            }
        }

        GlowPass(2.2, 0.55);
        Grade(in f, 0.52, 0.10, 0.12);
    }

    // =====================================================================
    //  Глитч-лицо — красно-оранжевое лицо из вертикальных ASCII-колонок на
    //  тёмно-фиолетовом фоне: глитч-полосы, RGB-сдвиг, сканлайны, мерцание.
    // =====================================================================

    private void SceneGlitchFace(in Frame f)
    {
        ClearGrid();
        double t = f.T;
        int tick = (int)(t * 12);
        double fl = 0.82 + 0.18 * Math.Sin(t * 2.7) * Math.Sin(t * 1.13 + 1.7);

        // Фон: тёмно-фиолетовая мгла.
        for (int r = 0; r < f.Rows; r++)
            for (int c = 0; c < f.Cols; c++)
            {
                double n = Noise(c * 0.13 + t * 0.02, r * 0.18, 231);
                Put(c, r, n > 0.7 ? ':' : '.', 0.04 + 0.08 * n);
            }

        int bandRow = (int)(f.Rows * 0.30) + (int)(Hash(tick, 1, 233) % Math.Max(1, (int)(f.Rows * 0.45)));
        int bandH = 1 + Hash(tick, 2, 235) % 3;
        int bandShift = Hash(tick, 3, 237) % 7 - 3;

        // RGB-сдвиг: две призрачные копии по бокам, основная поверх.
        DrawGlitchFaceLayer(in f, -2.0, fl * 0.34, tick, bandRow, bandH, bandShift);
        DrawGlitchFaceLayer(in f, 2.0, fl * 0.30, tick, bandRow, bandH, bandShift);
        DrawGlitchFaceLayer(in f, 0.0, fl, tick, bandRow, bandH, bandShift);

        // Шумовые разрывы.
        int noise = Math.Max(14, f.Cols * f.Rows / 70);
        const string gl = ".:;*+#%@<>/\\|";
        for (int i = 0; i < noise; i++)
        {
            int c = Hash(i, tick, 239) % f.Cols;
            int r = Hash(i, tick + 1, 241) % f.Rows;
            Put(c, r, gl[Hash(i, tick + 2, 243) % gl.Length], 0.65 + 0.35 * Hash01(i, tick + 3, 245));
        }

        Grade(in f, 0.48, 0.16, 0.20);
    }

    private void DrawGlitchFaceLayer(in Frame f, double ghostDx, double alpha, int tick,
        int bandRow, int bandH, int bandShift)
    {
        double cx = f.Cx + ghostDx;
        double cy = f.Rows * 0.46;
        double rx = Math.Min(f.Cols * 0.16, f.Rows * 0.34);
        double ry = f.Rows * 0.30;
        if (rx < 1.5 || ry < 2) return;
        for (int r = 0; r < f.Rows; r++)
        {
            double shiftX = 0;
            if (r >= bandRow && r < bandRow + bandH) shiftX = bandShift * 2.0;
            int hr = Hash(r, tick, 247);
            if (hr % 37 == 0) shiftX += (hr % 11) - 5;
            double py = (r + 0.5 - cy) / ry;
            for (int c = 0; c < f.Cols; c++)
            {
                double px = (c + 0.5 - cx - shiftX) / rx;
                double e = px * px + py * py;
                double lv = 0;
                if (e < 1)
                {
                    lv = (0.72 - 0.22 * px - 0.14 * py + 0.08 * Noise(px * 3.1, py * 3.1 + f.T * 0.3, 249))
                        * (0.85 + 0.15 * Math.Sin(c * 1.9 + f.T * 2.0));
                    // Глаза: тёмные впадины с ярким ободом.
                    double ex = px - 0.38, ey = py + 0.12;
                    double er = Math.Sqrt(ex * ex + ey * ey);
                    if (er < 0.14) { Put(c, r, ' ', 0); continue; }
                    if (er < 0.26) lv = 0.92;
                    double ex2 = px + 0.38;
                    double er2 = Math.Sqrt(ex2 * ex2 + ey * ey);
                    if (er2 < 0.14) { Put(c, r, ' ', 0); continue; }
                    if (er2 < 0.26) lv = 0.92;
                    // Нос.
                    if (Math.Abs(px) < 0.08 && py > 0.02 && py < 0.34) lv = 0.85;
                    // Рот: тёмная щель с яркой нижней губой.
                    if (Math.Abs(px) < 0.36 && py > 0.42 && py < 0.50) { Put(c, r, ' ', 0); continue; }
                    if (Math.Abs(px) < 0.38 && py >= 0.50 && py < 0.55) lv = 0.88;
                }
                else
                {
                    // Шея и плечи.
                    if (Math.Abs(px) < 0.34 && py >= 0.98 && py < 1.22) lv = 0.30;
                    if (py >= 1.22 && py < 1.95 && Math.Abs(px) < 0.34 + (py - 1.22) * 0.95) lv = 0.26 - 0.10 * (py - 1.22);
                }
                if (lv < 0.05) continue;
                lv *= alpha;
                if (lv < 0.05) continue;
                char g = lv > 0.80 ? 'I' : lv > 0.62 ? '|' : lv > 0.44 ? '!' : lv > 0.26 ? ':' : '.';
                Put(c, r, g, lv);
            }
        }
    }

    // =====================================================================
    //  Багровый глаз — детализированный красный глаз с бликом и сканлайнами;
    //  зрачок следит за взглядом и пульсирует, веко моргает.
    // =====================================================================

    private void SceneCrimsonEye(in Frame f)
    {
        ClearGrid();
        const double YS = 2.0;
        double t = f.T;
        double cx = f.Cx, cy = f.Cy;
        double A = Math.Min(f.Cols * 0.34, f.Rows * 1.15);
        double B = Math.Min(f.Rows * 0.34, A * 0.66);
        if (A < 3) return;
        double bp = ((t % 5.6) + 5.6) % 5.6;
        double blink = bp < 0.16 ? Math.Sin(bp / 0.16 * Math.PI) : 0;
        double open = 1 - 0.92 * blink;
        double gazeX = Math.Clamp(f.GazeX + 0.35 * Math.Sin(t * 0.23), -1, 1);
        double gazeY = Math.Clamp(f.GazeY + 0.30 * Math.Sin(t * 0.31 + 1.4), -1, 1);
        double pupilPulse = 1 + 0.16 * f.Pulse + 0.08 * Math.Sin(t * 2.1);

        // Фон: багровая тьма.
        for (int r = 0; r < f.Rows; r++)
            for (int c = 0; c < f.Cols; c++)
            {
                double n = Noise(c * 0.14 + t * 0.01, r * 0.19, 251);
                Put(c, r, n > 0.68 ? ':' : '.', 0.05 + 0.07 * n);
            }

        // Глаз: миндаль, верхнее веко круче нижнего.
        for (int r = 0; r < f.Rows; r++)
        {
            double py = (r + 0.5 - cy) * YS;
            for (int c = 0; c < f.Cols; c++)
            {
                double px = c + 0.5 - cx;
                double nx = px / A;
                if (Math.Abs(nx) >= 1.02) continue;
                double lid = Math.Sqrt(Math.Max(0, 1 - nx * nx));
                double top = -B * Math.Pow(lid, 0.72) * open;
                double bot = B * Math.Pow(lid, 1.25) * (0.55 + 0.45 * open);
                if (py < top || py > bot) continue;
                double ex = Math.Sqrt(nx * nx + Math.Pow(py / Math.Max(0.001, B), 2));
                double sclera = 0.20 + 0.12 * (1 - ex) + 0.08 * Noise(px * 0.6, py * 0.8, 253);
                if (Math.Abs(nx) > 0.62 && Hash01((int)px + 300, (int)py + 300, 255) > 0.86) sclera += 0.10;
                double ix = (px - gazeX * A * 0.20) / (B * 0.95);
                double iy = (py - gazeY * B * 0.22) / (B * 0.95);
                double ir2 = ix * ix + iy * iy;
                double lv;
                char g;
                if (ir2 < 1)
                {
                    double angI = Math.Atan2(iy, ix);
                    double stri = 0.5 + 0.5 * Math.Sin(angI * 26 + t * 0.6);
                    lv = 0.72 + 0.30 * stri + 0.08 * (1 - ir2);
                    if (ir2 > 0.88) lv = 0.92;
                    double pr = 0.42 * pupilPulse;
                    if (ir2 < pr * pr) { Put(c, r, ' ', 0); continue; }
                    g = lv > 0.80 ? '#' : lv > 0.62 ? '*' : ':';
                }
                else
                {
                    lv = sclera;
                    g = lv > 0.40 ? ':' : '.';
                }
                Put(c, r, g, lv);
            }
        }

        // Контур века: чёткая миндалина.
        for (int c = (int)(cx - A); c <= (int)(cx + A); c++)
        {
            if ((uint)c >= (uint)f.Cols) continue;
            double nx = (c + 0.5 - cx) / A;
            if (Math.Abs(nx) >= 1.0) continue;
            double lid = Math.Sqrt(Math.Max(0, 1 - nx * nx));
            double top = -B * Math.Pow(lid, 0.72) * open;
            double bot = B * Math.Pow(lid, 1.25) * (0.55 + 0.45 * open);
            int rt = (int)Math.Round(cy + top / YS);
            int rb = (int)Math.Round(cy + bot / YS);
            if ((uint)rt < (uint)f.Rows) Put(c, rt, blink > 0.2 ? '-' : '~', 0.72);
            if ((uint)rb < (uint)f.Rows) Put(c, rb, '~', 0.48);
        }

        // Веко при моргании.
        if (blink > 0.04)
        {
            for (int c = (int)(cx - A); c <= (int)(cx + A); c++)
            {
                int r = (int)Math.Round(cy);
                if ((uint)r >= (uint)f.Rows) continue;
                Put(c, r, blink > 0.55 ? '=' : '-', 0.62);
            }
        }

        // Ресницы в уголках.
        for (int side = -1; side <= 1; side += 2)
        {
            for (int k = 1; k <= 3; k++)
                PutAt(cx + side * (A + k * 0.6), cy - k * 0.8, side > 0 ? '/' : '\\', 0.50);
        }

        // Блик и ореол.
        double gx = cx - B * 0.38, gy = cy - (B * 0.46) / YS;
        PutAt(gx, gy, '@', 1.0);
        PutAt(gx + 0.7, gy, '@', 0.90);
        PutAt(gx, gy + 0.6, '*', 0.85);
        PutAt(gx - 0.7, gy, '.', 0.60);
        PutAt(gx, gy - 0.6, '.', 0.60);

        GlowPass(2.6, 0.55);
        Grade(in f, 0.55, 0.18, 0.10);
    }

    // =====================================================================
    //  Неоновый паук — красно-белый паук из частиц и глифов, восемь
    //  суставчатых ног, ползёт по паутине.
    // =====================================================================

    private void SceneNeonSpider(in Frame f)
    {
        ClearGrid();
        double t = f.T;
        double hubX = f.Cols * 0.5 + Math.Sin(t * 0.06) * 2.0;
        double hubY = f.Rows * 0.24;

        Backdrop(in f, 0.015, 0.04, 269);

        // Паутина: восемь радиальных нитей и три кольца.
        for (int k = 0; k < 8; k++)
        {
            double a = -Math.PI / 2 + k * Math.Tau / 8 + Math.Sin(t * 0.05 + k) * 0.02;
            double ex = hubX + Math.Cos(a) * f.Cols * 0.55;
            double ey = hubY + Math.Sin(a) * f.Rows * 0.85;
            DottedStroke(hubX, hubY, ex, ey, '.', 0.36, 0.65, 261 + k, false);
        }
        for (int ring = 1; ring <= 3; ring++)
        {
            double rq = ring / 3.6;
            double rx = f.Cols * 0.55 * rq, ry = f.Rows * 0.85 * rq;
            for (int s = 0; s < 40; s++)
            {
                double a0 = -Math.PI / 2 + s * Math.Tau / 40;
                double a1 = -Math.PI / 2 + (s + 1) * Math.Tau / 40;
                DottedStroke(hubX + Math.Cos(a0) * rx, hubY + Math.Sin(a0) * ry,
                    hubX + Math.Cos(a1) * rx, hubY + Math.Sin(a1) * ry, '.', 0.32, 0.55, 271, false);
            }
        }

        // Паук: положение и фаза ползка.
        double sx = hubX + 5.0 * Math.Sin(t * 0.11);
        double sy = hubY + 8.0 + 4.0 * Math.Sin(t * 0.17);
        double crawl = t * 2.4;

        // Восемь ног, попеременно.
        for (int leg = 0; leg < 8; leg++)
        {
            int side = leg < 4 ? -1 : 1;
            int li = leg % 4;
            double phase = crawl + li * 1.6 + (leg < 4 ? 0 : Math.PI);
            double hipX = sx + side * 1.8;
            double hipY = sy - 2.2 + li * 1.5;
            double kneeX = hipX + side * (3.8 + 1.2 * Math.Sin(phase));
            double kneeY = hipY - 1.8 + 1.0 * Math.Cos(phase);
            double footX = kneeX + side * (2.8 + 1.0 * Math.Sin(phase + 1.1));
            double footY = kneeY + 3.8 + 0.7 * Math.Cos(phase);
            DottedBone(hipX, hipY, kneeX, kneeY, 0.62, 0.80, 273 + leg);
            DottedBone(kneeX, kneeY, footX, footY, 0.55, 0.80, 281 + leg);
            PutAt(kneeX, kneeY, '+', 0.88);
            PutAt(footX, footY, '.', 0.75);
        }

        // Тело: брюшко и головогрудь из частиц.
        DrawSpiderBlob(in f, sx, sy + 2.4, 2.9, 2.4, 0.85);
        DrawSpiderBlob(in f, sx, sy - 1.5, 1.6, 1.3, 0.95);

        GlowPass(2.8, 0.65);
        Grade(in f, 0.60, 0.10, 0.12);
    }

    private void DrawSpiderBlob(in Frame f, double cx, double cy, double rx, double ry, double bright)
    {
        if (rx < 0.8 || ry < 0.8) return;
        int reachX = (int)Math.Ceiling(rx) + 1;
        int reachY = (int)Math.Ceiling(ry) + 1;
        for (int r = (int)cy - reachY; r <= (int)cy + reachY; r++)
        {
            if ((uint)r >= (uint)f.Rows) continue;
            double ny = (r + 0.5 - cy) / ry;
            for (int c = (int)cx - reachX; c <= (int)cx + reachX; c++)
            {
                if ((uint)c >= (uint)f.Cols) continue;
                double nx = (c + 0.5 - cx) / rx;
                double d2 = nx * nx + ny * ny;
                if (d2 > 1) continue;
                double d = Math.Sqrt(d2);
                double n = Noise(nx * 2.4 + f.T * 0.25, ny * 2.4, 263);
                double marking = 0.5 + 0.5 * Math.Sin(ny * 5.0) * Math.Cos(nx * 6.0);
                double lv = bright * (0.50 + 0.30 * (1 - d) + 0.25 * (marking > 0.62 ? 1 : 0));
                if (d > 0.86) lv *= 0.70;
                char g = d > 0.90 ? '.' : marking > 0.72 ? '#' : n > 0.55 ? '*' : ':';
                Put(c, r, g, lv);
            }
        }
    }

    // =====================================================================
    //  Нейросеть — созвездие узлов и связей, по линиям бегут импульсы;
    //  удар пульса подкидывает яркость всей сети.
    // =====================================================================

    private void SceneNeuralNet(in Frame f)
    {
        ClearGrid();
        double t = f.T;
        const int N = 26;
        Span<double> nx = stackalloc double[N];
        Span<double> ny = stackalloc double[N];
        for (int i = 0; i < N; i++)
        {
            double a = Hash01(i, 1, 281) * Math.Tau;
            double r = Math.Sqrt(Hash01(i, 2, 283)) * 0.42;
            nx[i] = f.Cx + Math.Cos(a + t * 0.02 * (0.6 + Hash01(i, 3, 285))) * r * f.Cols;
            ny[i] = f.Cy + Math.Sin(a + t * 0.02 * (0.6 + Hash01(i, 3, 285))) * r * f.Rows * 0.86;
        }

        Backdrop(in f, 0.03, 0.05, 287);

        void Edge(double x0, double y0, double x1, double y1, int sd)
        {
            DottedStroke(x0, y0, x1, y1, '.', 0.22, 0.60, sd, false);
            for (int k = 0; k < 2; k++)
            {
                double q = Frac(t * (0.10 + 0.04 * k) + Hash01(sd, k, 293));
                double px2 = x0 + (x1 - x0) * q;
                double py2 = y0 + (y1 - y0) * q;
                PutAt(px2, py2, '*', 1.0);
                PutAt(px2 - (x1 - x0) * 0.03, py2 - (y1 - y0) * 0.03, '.', 0.65);
            }
        }

        // Рёбра к двум ближайшим узлам — детерминированный граф.
        for (int i = 0; i < N; i++)
        {
            int best1 = -1, best2 = -1;
            double d1 = double.MaxValue, d2 = double.MaxValue;
            for (int j = 0; j < N; j++)
            {
                if (i == j) continue;
                double dx = nx[i] - nx[j], dy = (ny[i] - ny[j]) * 2;
                double d = dx * dx + dy * dy;
                if (d < d1) { d2 = d1; best2 = best1; d1 = d; best1 = j; }
                else if (d < d2) { d2 = d; best2 = j; }
            }
            if (best1 >= 0) Edge(nx[i], ny[i], nx[best1], ny[best1], 297 + i);
            if (best2 >= 0 && Hash01(i, 4, 289) > 0.45) Edge(nx[i], ny[i], nx[best2], ny[best2], 331 + i);
        }

        // Узлы.
        for (int i = 0; i < N; i++)
        {
            double pulseNode = 0.5 + 0.5 * Math.Sin(t * (0.4 + 0.6 * Hash01(i, 5, 295)) + i * 1.7);
            double lv = 0.55 + 0.40 * pulseNode + 0.35 * f.Pulse;
            PutAt(nx[i], ny[i], lv > 0.85 ? '@' : lv > 0.62 ? 'o' : '+', Math.Min(0.98, lv));
            PutAt(nx[i] + 0.8, ny[i], '.', 0.35);
            PutAt(nx[i] - 0.8, ny[i], '.', 0.35);
        }

        GlowPass(2.1, 0.60);
        Grade(in f, 0.52, 0.09, 0.09);
    }

    // =====================================================================
    //  ЭЛЕГАНТНАЯ, КРАСИВАЯ ГРУСТЬ
    //  Декадентская сдержанность: без воя и грязи, только тихая красота.
    // =====================================================================

    // =====================================================================
    //  Ива над рекой — склонённые ветви над тёмной водой, отражения,
    //  медленные круги, бледный свет; сизо-зелёно-серебристая палитра.
    // =====================================================================

    private void SceneWillowRiver(in Frame f)
    {
        ClearGrid();
        double t = f.T;
        int horizon = (int)(f.Rows * 0.48);
        if (horizon < 8) horizon = 8;
        if (horizon > f.Rows - 6) horizon = f.Rows - 6;

        // Небо: бледная сизая дымка, тихий свет у горизонта.
        for (int r = 0; r < horizon; r++)
        {
            double q = r / (double)horizon;
            for (int c = 0; c < f.Cols; c++)
            {
                double n = Noise(c * 0.08 + t * 0.008, r * 0.11, 401);
                double glow = Math.Exp(-Math.Pow((c - f.Cols * 0.55) / (f.Cols * 0.32), 2));
                double lv = 0.10 + 0.16 * q + 0.10 * n + 0.16 * glow * (0.6 + 0.4 * Math.Sin(t * 0.05));
                Put(c, r, n > 0.62 ? ':' : '.', lv);
            }
        }
        // Бледный свет над водой.
        double lightX = f.Cols * 0.58, lightY = horizon - f.Rows * 0.18;
        double lightR = Math.Max(2.0, f.Rows * 0.11);
        for (int r = 0; r < horizon; r++)
        {
            double py = (r + 0.5 - lightY) * 2.0;
            for (int c = 0; c < f.Cols; c++)
            {
                double px = c + 0.5 - lightX;
                double rd = Math.Sqrt(px * px + py * py);
                if (rd > lightR * 2.4) continue;
                double lv = Math.Max(0, 1 - rd / (lightR * 2.4));
                Put(c, r, lv > 0.55 ? ':' : '.', 0.12 + 0.34 * lv + 0.10 * Noise(c * 0.3, r * 0.3, 407));
            }
        }
        // Вода: тёмная гладь, медленная рябь, отражение света.
        for (int r = horizon; r < f.Rows; r++)
        {
            double dq = (r - horizon) / (double)Math.Max(1, f.Rows - horizon);
            for (int c = 0; c < f.Cols; c++)
            {
                double ripple = Math.Sin(c * 0.13 + t * 0.12 + dq * 4.5) * Math.Sin(c * 0.05 - t * 0.06);
                double mirror = 0.34 * (1 - dq) * Math.Exp(-Math.Pow((c - lightX) / (f.Cols * 0.16), 2)) * (0.6 + 0.4 * Math.Sin(t * 0.07));
                double lv = 0.09 + 0.10 * (1 - dq) + 0.14 * ripple + mirror + 0.04 * dq;
                char g = ripple > 0.55 ? '~' : ripple > 0.2 ? '-' : '.';
                Put(c, r, g, lv);
            }
        }
        // Кромка воды и левый берег.
        for (int c = 0; c < f.Cols; c++)
            Put(c, horizon, c < f.Cols * 0.30 ? '=' : (Hash01(c, 1, 403) > 0.3 ? '_' : '~'), 0.34);
        int bank = (int)(f.Cols * 0.26);
        for (int r = horizon; r < horizon + 3 && r < f.Rows; r++)
            for (int c = 0; c < bank; c++) Put(c, r, '.', 0.12 + 0.05 * (r - horizon));

        // Ива: наклонённый ствол и плакучие ветви.
        double c0 = f.Cols * 0.13;
        double th = f.Rows * 0.36;
        double lean = f.Cols * 0.15;
        double crownX = c0 + lean, crownY = horizon - th;
        for (double s = 0; s <= th; s += 0.5)
        {
            double q = s / th;
            double x = c0 + lean * Math.Pow(q, 1.7) + 0.25 * Math.Sin(t * 0.12 + s * 0.1);
            char g = q < 0.25 ? '|' : '\\';
            PutAt(x, horizon - s, g, 0.34 + 0.10 * (1 - q));
            PutAt(x + 0.9, horizon - s, ':', 0.20);
        }
        // Ветви: восемь прядей, свисающих к воде.
        for (int b = 0; b < 8; b++)
        {
            double phase = Hash01(b, 1, 405) * Math.Tau;
            double spread = f.Cols * (0.06 + 0.11 * Hash01(b, 2, 407));
            double len = f.Rows * (0.30 + 0.24 * Hash01(b, 3, 409));
            double dir = (Hash01(b, 4, 411) - 0.25) * 1.3;
            double startX = crownX + (Hash01(b, 5, 413) - 0.5) * f.Cols * 0.16;
            double startY = crownY + (Hash01(b, 6, 415) - 0.2) * f.Rows * 0.10;
            double sway = Math.Sin(t * (0.12 + 0.05 * Hash01(b, 7, 417)) + phase);
            for (double s = 0; s <= len; s += 0.5)
            {
                double q = s / len;
                double x = startX + dir * spread * (q * q * 0.6 + q * 0.4) + sway * (0.5 + 2.0 * q) * 0.8;
                double y = startY + s;
                if (y >= f.Rows - 1) break;
                char g = q < 0.20 ? '|' : q < 0.45 ? '\\' : q < 0.72 ? '.' : ',';
                PutAt(x, y, g, 0.32 - 0.12 * q);
                if (Hash01((int)x, (int)y, 419) > 0.58)
                {
                    PutAt(x - 0.7, y, '\'', 0.24 - 0.07 * q);
                    PutAt(x + 0.7, y, '.', 0.22 - 0.07 * q);
                    if (q > 0.45 && Hash01((int)x, (int)y, 421) > 0.72) PutAt(x + 0.2, y + 0.7, ',', 0.20);
                }
                double yr = 2 * horizon - y;
                if (yr > horizon + 1 && yr < f.Rows && Hash01((int)x, (int)yr, 423) > 0.35)
                    PutAt(x + Math.Sin(yr * 0.6 + t) * 0.9, yr, '.', 0.10 - 0.04 * q);
            }
        }
        // Медленные круги от капель с ветвей.
        for (int d = 0; d < 4; d++)
        {
            double period = 13.0 + 7.0 * Hash01(d, 1, 425);
            double tau = ((t + Hash01(d, 2, 427) * period) % period + period) % period;
            double fade = 1 - tau / (period * 0.7);
            if (fade <= 0) continue;
            double dr = tau * 1.4 + 0.8;
            double dcx = f.Cols * (0.22 + 0.45 * Hash01(d, 3, 429));
            double dcy = horizon + 3 + (f.Rows - horizon - 4) * Hash01(d, 4, 431);
            for (int r = horizon + 1; r < f.Rows; r++)
            {
                double py = (r + 0.5 - dcy) * 1.9;
                for (int c = 0; c < f.Cols; c++)
                {
                    double px = c + 0.5 - dcx;
                    double rr = Math.Sqrt(px * px + py * py);
                    if (Math.Abs(rr - dr) > 0.55) continue;
                    Put(c, r, rr > dr ? '~' : '.', 0.32 * fade);
                }
            }
        }
        // Падающие листья.
        for (int i = 0; i < 14; i++)
        {
            double sp = 0.35 + 0.45 * Hash01(i, 1, 433);
            double y = crownY + ((Hash01(i, 2, 435) * f.Rows * 0.6 + t * sp) % Math.Max(1.0, f.Rows - crownY - 1));
            double x = crownX + (Hash01(i, 3, 437) - 0.3) * f.Cols * 0.34 + Math.Sin(t * 0.3 + i) * 1.6;
            PutAt(x, y, i % 3 == 0 ? ',' : '.', 0.26 + 0.16 * Hash01(i, 4, 439));
        }

        GlowPass(2.2, 0.50);
        Grade(in f, 0.50, 0.05, 0.08);
    }

    // =====================================================================
    //  Красивая грусть — каллиграфические мазки, энсо и танец лепестков;
    //  тёмное бордо и слоновая кость, тихая красота без надрыва.
    // =====================================================================

    private void SceneBeautifulSorrow(in Frame f)
    {
        ClearGrid();
        const double YS = 2.0;
        double t = f.T;
        // Фон: глубокое бордо, мягкая дымка и едва заметный дамаск.
        for (int r = 0; r < f.Rows; r++)
        {
            double d = r / (double)Math.Max(1, f.Rows - 1);
            for (int c = 0; c < f.Cols; c++)
            {
                double n = Noise(c * 0.10 + t * 0.01, r * 0.14, 441);
                double lv = 0.05 + 0.09 * n + 0.04 * Math.Pow(d, 1.5);
                Put(c, r, n > 0.66 ? ':' : '.', lv);
                if ((c + r) % 14 == 0 && Hash01(c, r, 443) > 0.55) Put(c, r, ':', 0.10);
            }
        }
        // Каллиграфические кривые: длинные мазки, плавно плывущие.
        for (int k = 0; k < 3; k++)
        {
            double baseY = f.Rows * (0.30 + 0.20 * k);
            double amp = f.Rows * (0.10 + 0.04 * k);
            double freq = 0.055 + 0.012 * k;
            double speed = 0.045 + 0.02 * k;
            double ph = k * 2.1;
            for (int c = 0; c < f.Cols; c++)
            {
                double u = c / (double)Math.Max(1, f.Cols - 1);
                double env = Math.Pow(Math.Sin(Math.PI * Math.Min(1, u * 1.15)), 0.8);
                double y = baseY + amp * Math.Sin(c * freq + t * speed + ph) + amp * 0.35 * Math.Sin(c * 0.017 - t * 0.03 + ph * 1.7);
                double thick = 0.6 + 1.8 * env;
                for (double dr = -thick; dr <= thick; dr += 0.8)
                {
                    double lv = (0.55 - 0.20 * Math.Abs(dr)) * env + 0.05;
                    if (lv < 0.06) continue;
                    char g = Math.Abs(dr) < 0.5 ? '-' : '~';
                    PutAt(c, y + dr, g, lv);
                }
            }
        }
        // Энсо: каллиграфический круг с утонением.
        double ex = f.Cols * 0.72, ey = f.Rows * 0.40;
        double er = f.Rows * 0.26;
        int steps = 320;
        for (int s = 0; s < steps; s++)
        {
            double q = s / (double)steps;
            double a = -1.1 * Math.PI + q * 1.65 * Math.PI + t * 0.01;
            double taper = Math.Pow(Math.Sin(Math.PI * q), 0.7);
            double rr = er * (1 + 0.04 * Math.Sin(a * 3 + t * 0.1));
            double x = ex + Math.Cos(a) * rr;
            double y = ey + Math.Sin(a) * rr / YS;
            for (double w = -1.0; w <= 1.0; w += 0.7)
            {
                double lv = 0.92 * taper * (1 - 0.30 * Math.Abs(w));
                if (lv < 0.05) continue;
                PutAt(x + w * 0.8, y + w * 0.25, w < 0 ? ':' : '.', lv);
            }
        }
        // Лепестки: медленный танец вниз.
        for (int i = 0; i < 26; i++)
        {
            double y0 = f.Rows * Hash01(i, 2, 447);
            double y = ((y0 + t * (0.5 + 0.5 * Hash01(i, 3, 449))) % (f.Rows + 6)) - 3;
            double x = f.Cols * Hash01(i, 4, 451) + 3.0 * Math.Sin(t * 0.13 + i * 1.7) + 1.2 * Math.Sin(t * 0.31 + i * 0.6);
            double lv = 0.30 + 0.34 * Hash01(i, 5, 453);
            char g = i % 3 == 0 ? ',' : i % 3 == 1 ? '.' : '\'';
            PutAt(x, y, g, lv);
            PutAt(x + 0.7, y, '.', lv * 0.6);
        }
        // Слоново-костяные акценты: тихая россыпь точек.
        for (int i = 0; i < 30; i++)
        {
            if (Hash01(i, 8, 459) < 0.5) continue;
            PutAt(f.Cols * Hash01(i, 6, 455), f.Rows * Hash01(i, 7, 457), '.', 0.24 + 0.16 * Hash01(i, 9, 461));
        }

        GlowPass(2.0, 0.45);
        Grade(in f, 0.55, 0.06, 0.08);
    }

    // =====================================================================
    //  Детская обида — маленькая фигура у окна, дождь по стеклу, тёплая
    //  лампа и забытые игрушки; нежно и приглушённо, без надрыва.
    // =====================================================================

    private void SceneChildhoodGrievance(in Frame f)
    {
        ClearGrid();
        double t = f.T;
        // Тёплая полутьма комнаты.
        for (int r = 0; r < f.Rows; r++)
        {
            double d = r / (double)Math.Max(1, f.Rows - 1);
            for (int c = 0; c < f.Cols; c++)
            {
                double n = Noise(c * 0.11 + t * 0.01, r * 0.15, 471);
                double lv = 0.05 + 0.08 * n + 0.05 * (1 - d);
                Put(c, r, n > 0.66 ? ':' : '.', lv);
            }
        }
        // Окно: рама, холодный дождь за стеклом.
        int wx0 = (int)(f.Cols * 0.10), wx1 = (int)(f.Cols * 0.40);
        int wy0 = (int)(f.Rows * 0.16), wy1 = (int)(f.Rows * 0.56);
        int wmx = (wx0 + wx1) / 2;
        for (int r = wy0 + 1; r < wy1; r++)
        {
            double q = (r - wy0) / (double)Math.Max(1, wy1 - wy0);
            for (int c = wx0 + 1; c < wx1; c++)
            {
                if (c == wmx) continue;
                double n = Noise(c * 0.5, r * 0.6 + t * 0.04, 473);
                double lv = (0.30 + 0.14 * n) * (1 - 0.25 * q);
                Put(c, r, n > 0.7 ? ':' : '.', lv);
            }
        }
        // Дождь по стеклу.
        for (int i = 0; i < 14; i++)
        {
            int c = wx0 + 1 + Hash(i, 1, 475) % Math.Max(1, wx1 - wx0 - 1);
            if (c == wmx) continue;
            double speed = 0.8 + 1.6 * Hash01(i, 2, 477);
            double y = wy0 + 1 + ((Hash01(i, 3, 479) * (wy1 - wy0) + t * speed) % Math.Max(1.0, wy1 - wy0 - 1.0));
            for (int k = 0; k < 5; k++)
            {
                int r = (int)y - k;
                if (r <= wy0 || r >= wy1) break;
                Put(c, r, k == 0 ? 'o' : k < 3 ? '|' : ':', 0.34 + 0.10 * (4 - k));
            }
        }
        // Рама и подоконник.
        for (int c = wx0; c <= wx1; c++) { Put(c, wy0, '#', 0.42); Put(c, wy1, '#', 0.46); }
        for (int r = wy0; r <= wy1; r++) { Put(wx0, r, '|', 0.40); Put(wx1, r, '|', 0.42); }
        for (int r = wy0 + 1; r < wy1; r++) Put(wmx, r, '|', 0.36);
        int wmy = wy0 + (int)((wy1 - wy0) * 0.45);
        for (int c = wx0 + 1; c < wx1; c++) Put(c, wmy, '-', 0.34);
        for (int c = wx0 - 1; c <= wx1 + 1; c++) Put(c, wy1 + 1, '=', 0.28);

        // Маленькая фигура на подоконнике: тёмный силуэт, свет сбоку.
        int fx = (int)(f.Cols * 0.31);
        int seat = wy1;
        // Голова и плечи.
        for (int dc = -1; dc <= 1; dc++) Put(fx + dc, seat - 9, '.', 0.04);
        for (int dc = -1; dc <= 1; dc++) Put(fx + dc, seat - 8, dc == 0 ? 'o' : '.', 0.05);
        for (int dc = -2; dc <= 2; dc++) Put(fx + dc, seat - 7, '.', 0.04);
        for (int r = seat - 6; r <= seat; r++) Put(fx, r, '|', 0.04);
        Put(fx - 1, seat - 5, '(', 0.04);
        Put(fx + 1, seat - 5, ')', 0.04);
        Put(fx - 2, seat - 4, '.', 0.04);
        Put(fx + 2, seat - 4, '.', 0.04);
        for (int r = seat + 1; r <= seat + 6; r++) Put(fx, r, '|', 0.04);
        Put(fx - 1, seat + 6, '.', 0.04);
        Put(fx + 1, seat + 6, '.', 0.04);
        // Свет окна на плече.
        for (int r = seat - 9; r <= seat; r++) Put(fx - 1, r, ':', 0.20);
        Put(fx - 2, seat - 8, '.', 0.16);

        // Тёплая лампа справа.
        int lx = (int)(f.Cols * 0.80);
        int floorY = (int)(f.Rows * 0.82);
        for (int r = (int)(f.Rows * 0.50); r < floorY; r++) Put(lx, r, '|', 0.28);
        int shadeTop = (int)(f.Rows * 0.44), shadeBot = (int)(f.Rows * 0.52);
        for (int r = shadeTop; r <= shadeBot; r++)
        {
            double q = (r - shadeTop) / (double)Math.Max(1, shadeBot - shadeTop);
            int half = 1 + (int)(3 * q);
            for (int c = lx - half; c <= lx + half; c++)
                Put(c, r, q < 0.2 ? '=' : q > 0.75 ? '/' : '.', 0.38 + 0.20 * (1 - q));
        }
        Put(lx, shadeBot, '*', 0.85);
        Put(lx, shadeBot - 1, '.', 0.60);
        // Светлое пятно на полу.
        for (int r = floorY; r < f.Rows; r++)
            for (int c = lx - 9; c <= lx + 9; c++)
            {
                double fade = 1 - Math.Abs(c - lx) / 10.0;
                if (fade <= 0) continue;
                Put(c, r, '.', 0.10 + 0.16 * fade * (1 - (r - floorY) * 0.1));
            }
        // Забытые игрушки: мишка и кубик.
        int bx = (int)(f.Cols * 0.58), by = floorY - 1;
        for (int dr = -2; dr <= 0; dr++)
        {
            Put(bx - 1, by + dr, '(', 0.10);
            Put(bx + 1, by + dr, ')', 0.10);
        }
        Put(bx - 1, by - 3, 'o', 0.12);
        Put(bx + 1, by - 3, 'o', 0.12);
        Put(bx, by - 2, 'o', 0.14);
        Put(bx, by, '|', 0.10);
        Put(bx - 2, by + 1, '.', 0.08);
        Put(bx + 2, by + 1, '.', 0.08);
        Put(bx + 5, floorY - 1, '#', 0.14);
        Put(bx + 6, floorY - 1, '#', 0.14);
        Put(bx + 5, floorY - 2, '#', 0.14);
        Put(bx + 6, floorY - 2, '#', 0.14);
        Put(bx + 5, floorY, '_', 0.12);
        Put(bx + 6, floorY, '_', 0.12);
        // Пол.
        for (int c = 0; c < f.Cols; c++) Put(c, floorY, '-', 0.12);
        // Пылинки в тёплом свете.
        for (int i = 0; i < 18; i++)
        {
            double x = lx - 6 + Hash01(i, 1, 487) * 12;
            double y = floorY - 4 - ((Hash01(i, 2, 489) * 10 + t * (0.2 + 0.3 * Hash01(i, 3, 491))) % 10);
            PutAt(x, y, '.', 0.18 + 0.14 * Hash01(i, 4, 493));
        }

        GlowPass(2.6, 0.60);
        Grade(in f, 0.55, 0.06, 0.10);
    }

    // =====================================================================
    //  Светская тоска — бальный зал в сумерках: люстра, колонны, силуэты
    //  в вальсе и пустота; приглушённое золото и пыльно-синий.
    // =====================================================================

    private void SceneSecularMelancholy(in Frame f)
    {
        ClearGrid();
        double t = f.T;
        int floorY = (int)(f.Rows * 0.70);
        if (floorY < 10) floorY = 10;
        if (floorY > f.Rows - 4) floorY = f.Rows - 4;

        // Задняя стена: пыльно-синяя, темнее кверху.
        for (int r = 0; r < floorY; r++)
        {
            double q = r / (double)floorY;
            for (int c = 0; c < f.Cols; c++)
            {
                double n = Noise(c * 0.09 + t * 0.006, r * 0.12, 481);
                double lv = 0.07 + 0.10 * q + 0.06 * n;
                Put(c, r, n > 0.66 ? ':' : '.', lv);
            }
        }
        // Высокие окна: холодный пыльно-синий свет и арки.
        for (int k = 0; k < 5; k++)
        {
            int cx0 = (int)(f.Cols * (0.10 + 0.18 * k));
            int w = Math.Max(4, (int)(f.Cols * 0.07));
            int top = (int)(f.Rows * 0.18);
            int bot = floorY - 2;
            for (int r = top + 2; r < bot; r++)
            {
                double q = (r - top) / (double)Math.Max(1, bot - top);
                for (int c = cx0; c < cx0 + w; c++)
                {
                    if (c == cx0 || c == cx0 + w - 1) continue;
                    double n = Noise(c * 0.4, r * 0.5, 483);
                    Put(c, r, n > 0.7 ? ':' : '.', 0.28 + 0.18 * n * (1 - 0.3 * q));
                }
            }
            for (int s = 0; s <= w; s++)
            {
                double a = Math.PI * s / w;
                int rr = top - (int)(Math.Sin(a) * 3);
                int c = cx0 + s;
                if ((uint)rr < (uint)f.Rows && (uint)c < (uint)f.Cols) Put(c, rr, '-', 0.26);
            }
        }
        // Колонны: приглушённое золото, каннелюры.
        for (int k = 0; k < 6; k++)
        {
            int col = (int)(f.Cols * (0.06 + 0.175 * k));
            for (int r = (int)(f.Rows * 0.14); r < floorY; r++)
            {
                Put(col, r, '|', 0.30);
                Put(col - 1, r, '.', 0.14);
                Put(col + 1, r, '.', 0.14);
            }
            for (int c = col - 2; c <= col + 2; c++) Put(c, (int)(f.Rows * 0.14), '=', 0.34);
            for (int c = col - 2; c <= col + 2; c++) Put(c, floorY - 1, '=', 0.34);
        }
        // Люстра: ярусы свечей и хрустальные подвески.
        double chx = f.Cx;
        for (double y = f.Rows * 0.05; y < f.Rows * 0.30; y += 1.0) PutAt(chx, y, '|', 0.30);
        for (int tier = 0; tier < 3; tier++)
        {
            double ty = f.Rows * (0.16 + 0.055 * tier);
            double rx = f.Cols * (0.05 + 0.045 * tier);
            int n = 8 + tier * 6;
            for (int i = 0; i < n; i++)
            {
                double a = i / (double)n * Math.Tau;
                double x = chx + Math.Cos(a) * rx;
                double y = ty + Math.Sin(a) * rx * 0.28;
                double fl = 0.8 + 0.2 * Math.Sin(t * 2.0 + i * 1.7 + tier);
                PutAt(x, y, fl > 0.75 ? '*' : 'o', 0.55 + 0.35 * fl);
                PutAt(x, y + (tier == 0 ? 0.7 : 1.0), '.', tier == 0 ? 0.5 : 0.28);
            }
            for (int i = 0; i <= 16; i++)
            {
                double a = Math.PI * i / 16;
                PutAt(chx - Math.Cos(a) * rx, ty + Math.Sin(a) * 1.6, '-', 0.20);
                PutAt(chx + Math.Cos(a) * rx, ty + Math.Sin(a) * 1.6, '-', 0.20);
            }
        }
        // Пол: паркет и отражения окон.
        for (int r = floorY; r < f.Rows; r++)
        {
            double dq = (r - floorY) / (double)Math.Max(1, f.Rows - floorY);
            for (int c = 0; c < f.Cols; c++)
            {
                double n = Noise(c * 0.12, r * 0.2, 485);
                double refl = 0;
                for (int k = 0; k < 5; k++)
                {
                    int cx0 = (int)(f.Cols * (0.10 + 0.18 * k));
                    int w = Math.Max(4, (int)(f.Cols * 0.07));
                    if (c > cx0 && c < cx0 + w)
                        refl = Math.Max(refl, 0.28 * (1 - dq) * (0.7 + 0.3 * Math.Sin(c * 0.6 + r * 0.2)));
                }
                double lv = 0.06 + 0.05 * n + refl + 0.03 * dq;
                Put(c, r, (r - floorY) % 3 == 0 ? '-' : '.', lv);
            }
        }
        // Силуэты вальсирующих пар: медленный поворот.
        for (int k = 0; k < 3; k++)
        {
            double orbit = t * 0.05 + k * 2.1;
            double px = f.Cx + Math.Sin(orbit) * f.Cols * (0.16 + 0.05 * k);
            double py = floorY - 3 - 2 * k;
            double spin = t * 0.20 + k * 1.3;
            double side = Math.Cos(spin) * 1.6;
            double dx = px - side;
            for (int r = -6; r <= 0; r++)
            {
                double q = (r + 6) / 6.0;
                int half = (int)(0.5 + 2.2 * (1 - q));
                for (int c = (int)dx - half; c <= (int)dx + half; c++)
                    Put(c, (int)(py + r), '.', 0.04 + 0.04 * q);
            }
            Put((int)dx, (int)py - 7, 'o', 0.10);
            double mx = px + side;
            for (int r = -8; r <= 0; r++) Put((int)mx, (int)(py + r), '|', 0.05);
            Put((int)mx, (int)py - 9, 'o', 0.10);
        }

        GlowPass(3.0, 0.65);
        Grade(in f, 0.52, 0.05, 0.09);
    }

    // =====================================================================
    //  МУЗЫКАЛЬНЫЕ РЕФЕРЕНСЫ ПИРО
    //  Одиннадцать полных визуализаций текстов Pyrokinesis: у каждой свой
    //  таймлайн 30-38 с, палитра из пяти hex и слой титров L4. Разбор цитат,
    //  мотивов и фаз - в _art/piro/TRACKS.md.
    // =====================================================================

    // =====================================================================
    //  Pyro · единый визуальный язык четырёх слоёв
    //  L0 — свет и погода, L1 — ландшафт, L2 — фигура, L3 — частицы,
    //  L4 — титр (живёт 2–4 с и гаснет). У каждой сцены свой период P и
    //  фазы прямо по TRACKS.md; переход между фазами — общий элемент
    //  (огонь / пепел / вода / свет). Всё детерминировано: время, sin/cos
    //  и hash; на кадр ничего не аллоцируется.
    // =====================================================================

    /// <summary>Доля периода 0..1 (положительный остаток).</summary>
    private static double Cycle(double t, double period)
    {
        double p = t / period;
        return p - Math.Floor(p);
    }

    /// <summary>Окно фазы: ноль вне [a,b], плавный вход и выход внутри.</summary>
    private static double Window(double p, double a, double b, double fade = 0.05)
    {
        if (p <= a || p >= b) return 0;
        double fi = (p - a) / Math.Max(1e-6, fade);
        double fo = (b - p) / Math.Max(1e-6, fade);
        double w = fi < fo ? fi : fo;
        if (w > 1) w = 1;
        return w * w * (3 - 2 * w);
    }

    /// <summary>Мягкий переход 0→1 на отрезке [a,b].</summary>
    private static double Slew(double p, double a, double b)
    {
        if (p <= a) return 0;
        if (p >= b) return 1;
        double u = (p - a) / Math.Max(1e-6, b - a);
        return u * u * (3 - 2 * u);
    }

    /// <summary>Пульс: удар RhythmClock, иначе собственный медленный такт сцены.</summary>
    private static double BeatOf(in Frame f, double fallbackHz)
        => Math.Max(f.Pulse, 0.5 + 0.5 * Math.Sin(f.T * fallbackHz));

    /// <summary>
    /// L4 · титр: короткая цитата строкой глифов. Проявляется из тьмы,
    /// живёт 2–4 секунды и гаснет; reveal — «печать» буквы за буквой,
    /// ash — буквы осыпаются пеплом вниз. Титр всегда в нижней трети и
    /// не перекрывает главный объект.
    /// </summary>
    private void DrawCaption(string text, double x, double y, double alpha, int seed,
        double ash = 0, double reveal = 1)
    {
        if (alpha <= 0.03) return;
        int upto = (int)Math.Round(Clamp01(reveal) * text.Length);
        double baseLv = 0.40 + 0.58 * Clamp01(alpha);
        for (int i = 0; i < upto; i++)
        {
            char g = text[i];
            if (g != ' ')
                PutAt(x + i, y, g, baseLv * (0.90 + 0.10 * Hash01(i, 1, seed)));
            if (ash > 0.05 && Hash01(i, 2, seed) < ash)
            {
                double ax = x + i + (Hash01(i, 3, seed) - 0.5) * 2.2;
                double ay = y + 1.0 + Hash01(i, 4, seed) * 4.5;
                PutAt(ax, ay, '.', baseLv * 0.30);
                if (Hash01(i, 5, seed) < ash * 0.5) PutAt(ax, ay + 1, '\'', baseLv * 0.18);
            }
        }
    }

    /// <summary>Титр по центру нижней трети (сам считает x из длины строки).</summary>
    private void CaptionCenter(in Frame f, string text, double y, double alpha, int seed,
        double ash = 0, double reveal = 1)
        => DrawCaption(text, Math.Floor((f.Cols - text.Length) * 0.5), y, alpha, seed, ash, reveal);

    /// <summary>Стоящая фигура: голова, сутулые плечи, куртка клином, ноги.</summary>
    private void DrawStanding(double x, double footY, double h, double level)
    {
        double headY = footY - h;
        PutAt(x, headY - 0.7, 'o', level * 1.15);
        PutAt(x, headY, '|', level * 0.55);
        for (double y = headY + 1; y < footY; y += 1.0)
        {
            double q = (y - headY) / Math.Max(1.0, h);
            int half = q < 0.28 ? 2 : 1;
            for (int d = -half; d <= half; d++)
                PutAt(x + d * 0.6, y, d == 0 ? '|' : ':', level * (0.80 - 0.30 * q));
        }
        PutAt(x - 0.7, footY, '|', level * 0.45);
        PutAt(x + 0.7, footY, '|', level * 0.45);
    }

    /// <summary>Птица: два крыла во взмахе, у ближней — хвост-«v».</summary>
    private void DrawBird(double x, double y, double span, double flap, double level)
    {
        double lift = 0.4 + 2.4 * flap;
        PutAt(x, y, '^', level);
        for (double d = 0.7; d <= span; d += 0.7)
        {
            double q = d / Math.Max(0.7, span);
            PutAt(x - d, y - lift * (1 - q), '-', level * (0.9 - 0.35 * q));
            PutAt(x + d, y - lift * (1 - q), '-', level * (0.9 - 0.35 * q));
        }
        if (span > 1.6)
        {
            PutAt(x - span - 0.7, y - 0.4, 'v', level * 0.55);
            PutAt(x + span + 0.7, y - 0.4, 'v', level * 0.55);
        }
    }

    /// <summary>Три полки погреба: высота в клетках от верха кадра.</summary>
    private static int ShelfY(in Frame f, int index)
        => (int)(f.Rows * (0.30 + 0.18 * index));

    /// <summary>Череп: чаша, глазницы, нос, зубы. r — радиус в клетках.</summary>
    private void DrawSkull(double cx, double cy, double r, double bright)
    {
        int n = Math.Clamp((int)Math.Round(r), 2, 7);
        for (int dy = -n; dy <= n; dy++)
        {
            for (int dx = -n; dx <= n; dx++)
            {
                double nx = dx / Math.Max(0.001, r);
                double ny = dy / Math.Max(0.001, r * 0.85);
                double d2 = nx * nx + ny * ny;
                if (d2 > 1) continue;
                bool ring = d2 > 0.70;
                char g = ring ? 'o' : '.';
                double lv = bright * (ring ? 1.00 : 0.40 + 0.26 * (1 - d2));
                PutAt(cx + dx, cy + dy, g, lv);
                if (d2 < 0.42 && Math.Abs(nx) > 0.20 && Math.Abs(nx) < 0.80 && ny > -0.50 && ny < 0.18)
                    PutAt(cx + dx, cy + dy, ' ', 0);
            }
        }
        PutAt(cx, cy + r * 0.42, '^', bright * 0.75);
        for (int dx = -1; dx <= 1; dx++) PutAt(cx + dx, cy + n + 1, dx == 0 ? '+' : '=', bright * 0.6);
    }

    /// <summary>Цветок: кольцо лепестков, сердцевина.</summary>
    private void DrawFlower(double cx, double cy, double r, double phase, double level)
    {
        const int petals = 6;
        for (int k = 0; k < petals; k++)
        {
            double a = k / (double)petals * Math.Tau + phase * 0.4;
            for (double rr = r * 0.30; rr <= r; rr += 0.7)
            {
                double x = cx + Math.Cos(a) * rr;
                double y = cy + Math.Sin(a) * rr * 0.72;
                char g = rr > r * 0.78 ? (Math.Cos(a) > 0 ? ')' : '(') : rr < r * 0.5 ? '*' : '.';
                PutAt(x, y, g, level * (0.55 + 0.45 * (1 - rr / Math.Max(0.001, r))));
            }
        }
        PutAt(cx, cy, '*', Math.Min(1.0, level * 1.2));
    }

    /// <summary>Тюльпан на стебле: чашечка раскрывается с open 0..1.</summary>
    private void DrawTulip(double x, double groundY, double h, double open, double level)
    {
        for (double s = 1; s <= h; s += 1.0) PutAt(x, groundY - s, '|', level * 0.40);
        double top = groundY - h;
        double ow = 0.7 + 1.5 * open;
        PutAt(x - ow, top, ')', level * 0.95);
        PutAt(x + ow, top, '(', level * 0.95);
        PutAt(x, top - 0.5, 'Y', Math.Min(1.0, level * 1.1));
        if (open > 0.35)
        {
            PutAt(x - ow * 0.55, top - 0.5, '(', level * 0.8);
            PutAt(x + ow * 0.55, top - 0.5, ')', level * 0.8);
            PutAt(x, top - 1.2, '.', level * 0.5);
        }
    }

    /// <summary>Свеча: воск, дрожащий огонёк, блик на подсвечнике.</summary>
    private void DrawCandle(double x, double baseY, double h, double t, double level)
    {
        for (double y = 1; y <= h; y += 1.0) PutAt(x, baseY - y, '|', level * 0.5);
        double fl = 0.75 + 0.25 * Math.Sin(t * 2.3 + x) * Math.Sin(t * 1.1 + 0.7);
        PutAt(x, baseY - h - 0.6, '*', Math.Min(1.0, level * 1.2 * fl));
        PutAt(x, baseY - h - 1.4, '.', level * 0.4 * fl);
        PutAt(x - 1, baseY - h - 0.5, '.', level * 0.45 * fl);
        PutAt(x + 1, baseY - h - 0.5, '.', level * 0.45 * fl);
    }

    /// <summary>Столб пламени: язык с мерцанием, гребень и искры.</summary>
    private void DrawFlame(double x, double baseY, double height, double t, int seed, double level)
    {
        int rows = Math.Max(2, (int)height);
        for (int i = 0; i < rows; i++)
        {
            double q = i / (double)rows;
            double y = baseY - i;
            double wob = Math.Sin(t * 2.0 + i * 0.75 + seed) * (0.5 + 1.6 * q);
            double half = (0.7 + 2.6 * q) * (0.65 + 0.35 * Math.Sin(t * 1.5 + i + seed));
            int hw = Math.Max(0, (int)half);
            for (int d = -hw; d <= hw; d++)
            {
                double n = Noise(x + d * 0.8 + t * 0.5, y - t * 1.5, seed + i);
                double lv = level * (1.10 - 0.55 * q) * (0.45 + 0.9 * n);
                if (lv < 0.07) continue;
                char g = lv > 0.62 ? '#' : lv > 0.38 ? '*' : lv > 0.20 ? '^' : '.';
                PutAt(x + d + wob, y, g, Math.Min(1.0, lv));
            }
        }
        for (int k = 0; k < 9; k++)
        {
            double sp = 0.7 + 1.6 * Hash01(k, 1, seed);
            double y = baseY - ((Hash01(k, 2, seed) * height + t * sp) % Math.Max(1.0, height));
            double xx = x + (Hash01(k, 3, seed) - 0.5) * height * 0.6 + Math.Sin(t * 0.8 + k) * 1.4;
            PutAt(xx, y, Hash01(k, 4, seed) > 0.55 ? '*' : '.', level * (0.5 + 0.35 * Hash01(k, 5, seed)));
        }
    }

    /// <summary>Ядерный гриб: ножка, плоская шляпка, свечение в центре.</summary>
    private void DrawMushroom(double x, double baseY, double size, double level)
    {
        int stem = Math.Max(2, (int)(size * 1.1));
        for (int i = 0; i < stem; i++)
            PutAt(x + Math.Sin(i * 0.35) * 0.5, baseY - i, '|', level * (0.95 - 0.45 * i / stem));
        double cy = baseY - stem;
        int capR = Math.Max(3, (int)(size * 1.6));
        for (int dy = -capR; dy <= capR / 2; dy++)
        {
            for (int dx = -capR * 2; dx <= capR * 2; dx++)
            {
                double nx = dx / (capR * 2.0), ny = dy / (double)capR;
                double dd = Math.Sqrt(nx * nx + ny * ny);
                if (dd > 1 || ny > 0.2) continue;
                double lv = level * (0.35 + 0.55 * (1 - dd));
                if (dd > 0.88) lv = level;
                char g = dd > 0.88 ? '#' : lv > 0.62 ? 'o' : lv > 0.40 ? '*' : ':';
                PutAt(x + dx, cy + dy, g, Math.Min(1.0, lv));
            }
        }
        PutAt(x, cy, '@', Math.Min(1.0, level * 1.25));
    }

    /// <summary>Банка из погреба: крышка, стекло, этикетка, мутный рассвет внутри.</summary>
    private void DrawJar(double x, double baseY, double h, double level, double mush)
    {
        for (int i = 1; i <= (int)h; i++)
        {
            PutAt(x - 1.7, baseY - i, '|', level * 0.5);
            PutAt(x + 1.7, baseY - i, '|', level * 0.5);
            PutAt(x, baseY - i, '=', level * (0.30 + 0.16 * i / h));
        }
        for (int d = -1; d <= 1; d++)
        {
            PutAt(x - 1.7, baseY - h - 0.6, '#', level * 0.7);
            PutAt(x + 1.7, baseY - h - 0.6, '#', level * 0.7);
            PutAt(x + d, baseY - h - 1.1, '=', level * 0.6);
        }
        if (mush > 0.05) DrawMushroom(x, baseY - 1, 1.6 + 2.4 * mush, level * 0.9);
    }

    /// <summary>Затемнить весь кадр (финалы цикла — приглушённые).</summary>
    private void DarkenAll(double k)
    {
        if (k <= 0.01) return;
        float m = (float)Math.Clamp(1.0 - k, 0.0, 1.0);
        int n = _cols * _rows;
        for (int i = 0; i < n; i++) _level[i] *= m;
    }

    /// <summary>Вспышка на 2–4 такта: кадр целиком выбеливается (только кульминации).</summary>
    private void FlashScreen(double amount, int seed)
    {
        if (amount <= 0.02) return;
        char g = amount > 0.55 ? '#' : amount > 0.30 ? '*' : '.';
        float lv = (float)Math.Min(1.0, 0.58 + 0.42 * amount);
        int n = _cols * _rows;
        for (int i = 0; i < n; i++)
        {
            _glyphs[i] = g;
            _level[i] = lv;
        }
    }

    /// <summary>Сжать кадр к центру: края уходят во тьму (финалы «Ад пуст», «Погребок»).</summary>
    private void VignetteToCenter(double k)
    {
        if (k <= 0.01) return;
        double cx = (_cols - 1) * 0.5, cy = (_rows - 1) * 0.5;
        double nx = 1.0 / Math.Max(1.0, cx), ny = 1.0 / Math.Max(1.0, cy);
        for (int r = 0; r < _rows; r++)
        {
            int rb = r * _cols;
            double dy = (r - cy) * ny;
            for (int c = 0; c < _cols; c++)
            {
                double dx = (c - cx) * nx;
                double d = Math.Sqrt(dx * dx * 0.7 + dy * dy);
                double v = 1 - k * Math.Max(0, d - 0.35) * 2.2;
                if (v < 0.05) v = 0.05;
                _level[rb + c] = (float)(_level[rb + c] * v);
            }
        }
    }

    // =====================================================================
    //  Диско Элизиум · бал на пепелище (30 с)
    //  1) 0–4   чёрный зал, шар проступает точками
    //  2) 4–10  герой вращается на оси и ломается на сгибе
    //  3) 10–16 танцпол вспыхивает розовым, дым из щелей
    //  4) 16–22 перевёрнутый Ревашоль поднимается, окна горят
    //  5) 22–27 «ДИСКО ЭЛИЗИУМ» вспыхивает и осыпается пеплом
    //  6) 27–30 шар падает, вспышка, кадр гаснет
    //  Палитра: #08070D · #FF2E63 · #8A2BE2 · #FFC93C · #3A3A4A
    // =====================================================================

    private void SceneDiscoElysium(in Frame f)
    {
        ClearGrid();
        double t = f.T;
        const double P = 30.0;
        double p = Cycle(t, P);
        double beat = BeatOf(in f, 2.4);
        double flash = Window(p, 0.925, 0.985, 0.02);
        int floorY = (int)(f.Rows * 0.66);
        if (floorY < 8) floorY = 8;
        if (floorY > f.Rows - 4) floorY = f.Rows - 4;
        double cx = f.Cx;

        // L0 — фиолетовый дым зала; к финалу уходит в пепел.
        for (int r = 0; r < f.Rows; r++)
        {
            double q = r / (double)Math.Max(1, f.Rows - 1);
            for (int c = 0; c < f.Cols; c++)
            {
                double n = Noise(c * 0.10 + t * 0.03, r * 0.15 - t * 0.02, 1301);
                double haze = Noise(c * 0.03 + t * 0.05, r * 0.05, 1303);
                double lv = 0.05 + 0.09 * n + 0.10 * haze * haze * (1 - q * 0.6);
                lv += 0.10 * Window(p, 0.30, 0.55, 0.08) * haze;
                Put(c, r, haze > 0.62 ? ':' : '.', lv);
            }
        }

        // L1 — перевёрнутый Ревашоль: силуэт поднимается на 16–22 с.
        double city = Slew(p, 0.50, 0.62) * (1 - Slew(p, 0.92, 1.0));
        if (city > 0.01)
        {
            for (int b = 0; b < 11; b++)
            {
                int bldX = (int)(f.Cols * (0.04 + 0.09 * b));
                int bw = Math.Max(2, (int)(f.Cols * (0.04 + 0.02 * Hash01(b, 1, 1305))));
                int bh = 3 + Hash(b, 2, 1307) % Math.Max(3, (int)(f.Rows * 0.16));
                for (int r = 0; r < bh; r++)
                {
                    for (int c = bldX; c < bldX + bw; c++)
                    {
                        bool edge = c == bldX || c == bldX + bw - 1 || r == bh - 1;
                        PutIfEmpty(c, r, edge ? '#' : '.', (edge ? 0.34 : 0.14) * city);
                        if (!edge && ((c + r) & 1) == 0 && c + 1 < bldX + bw && Hash01(c, r, 1309) < 0.55)
                        {
                            Put(c, r, '[', (0.42 + 0.30 * beat) * city);
                            Put(c + 1, r, ']', (0.42 + 0.30 * beat) * city);
                        }
                    }
                }
            }
            for (int r = floorY - 3; r < floorY; r++)
                for (int c = 0; c < f.Cols; c++)
                    if (Hash01(c, r, 1311) < 0.22) Put(c, r, '.', 0.20 * city);
        }

        // L2 — шар: проступает точкой за точкой, вращает грани, падает в финале.
        double ballA = Slew(p, 0.0, 0.12);
        double fall = Slew(p, 0.90, 0.985);
        double bx = cx;
        double by = f.Rows * 0.17 + fall * f.Rows * 0.40;
        double br = Math.Max(3.0, f.Rows * 0.13);
        double rot = t * 0.7;
        if (ballA > 0.02)
        {
            int rMax = (int)(by + br * 1.9);
            for (int r = 0; r <= rMax && r < f.Rows; r++)
            {
                double py = (r + 0.5 - by) * 1.9;
                for (int c = (int)(bx - br * 1.4); c <= (int)(bx + br * 1.4); c++)
                {
                    if ((uint)c >= (uint)f.Cols) continue;
                    double px = c + 0.5 - bx;
                    double rd = Math.Sqrt(px * px + py * py);
                    if (rd > br) continue;
                    if (rd / br > ballA * 1.05) continue;
                    double ang = Math.Atan2(py, px);
                    double facet = 0.5 + 0.5 * Math.Sin(ang * 8 + rot * 2.2) * Math.Sin(rd * 3.4 - rot * 1.4);
                    double lv = (0.30 + 0.62 * facet) * (0.55 + 0.65 * beat) * ballA
                        + 0.18 * (1 - rd / br);
                    char g = rd > br - 0.9 ? '#' : rd > br - 2.0 ? '*' : facet > 0.60 ? 'o' : '.';
                    Put(c, r, g, Math.Min(1.0, lv));
                }
            }
            for (int k = 0; k < 10; k++)
            {
                double a = k / 10.0 * Math.Tau + rot * 0.6;
                DottedStroke(bx, by, bx + Math.Cos(a) * f.Cols * 0.55, by + Math.Sin(a) * f.Rows * 0.50,
                    '.', (0.15 + 0.15 * beat) * ballA, 0.34, 1313 + k, false);
            }
        }

        // L1 — танцпол: шахматная перспектива, розовые вспышки, дым из щелей.
        double floorGlow = Window(p, 0.30, 0.98, 0.06);
        for (int r = floorY; r < f.Rows; r++)
        {
            double dq = (r - floorY) / (double)Math.Max(1, f.Rows - floorY);
            double rowW = 1.0 + dq * 9.0;
            for (int c = 0; c < f.Cols; c++)
            {
                double u = (c + 0.5 - cx) / rowW;
                bool even = (((int)Math.Floor(u) + (int)Math.Floor((r - floorY) * 1.7)) & 1) == 0;
                if (!even)
                {
                    if (Hash01(c, r, 1315) > 0.40) Put(c, r, '.', 0.04 + 0.02 * dq);
                    continue;
                }
                Put(c, r, r == floorY ? '=' : '-', 0.12 + floorGlow * (0.24 + 0.28 * beat));
            }
        }
        for (int i = 0; i < 26; i++)
        {
            double x = Hash01(i, 5, 1329) * f.Cols;
            double rise = (t * (0.5 + Hash01(i, 6, 1331)) + Hash01(i, 7, 1333) * 8) % 10;
            PutAt(x + Math.Sin(t * 0.4 + i) * 1.5, floorY - rise, rise > 5 ? ':' : '.',
                (0.08 + 0.10 * Hash01(i, 8, 1335)) * floorGlow);
        }

        // L2 — герой вращается вокруг оси и ломается на сгибе каждые 1,5 с.
        double hero = Window(p, 0.13, 0.55, 0.06);
        if (hero > 0.02)
        {
            double hx = cx - f.Cols * 0.20;
            double hy = floorY - 1;
            double side = Math.Cos(t * 0.9);
            double brk = Frac(t / 1.5) < 0.12 ? 1.7 : 0.0;
            double lean = Math.Sin(t * 0.9) * 0.8;
            PutAt(hx + lean * 0.8, hy - 11, 'o', hero * 0.90);
            PutAt(hx + lean * 0.7, hy - 10, '|', hero * 0.55);
            // туловище: до пояса ровно, ниже — рывок «перелома»
            for (double y = hy - 9; y <= hy - 4; y += 1.0)
                PutAt(hx + lean * 0.6, y, '|', hero * (0.55 + 0.04 * (hy - y)));
            for (double y = hy - 3; y <= hy; y += 1.0)
                PutAt(hx + lean * 0.3 + brk, y, '|', hero * (0.50 + 0.04 * (hy - y)));
            // руки и ноги: тонкие диагонали
            PutAt(hx - 1.3 + lean * 0.3, hy - 8, '/', hero * 0.44);
            PutAt(hx - 2.0 + lean * 0.2, hy - 7, '/', hero * 0.34);
            PutAt(hx + 1.3 + lean * 0.3, hy - 8, '\\', hero * 0.44);
            PutAt(hx + 2.0 + lean * 0.2, hy - 7, '\\', hero * 0.34);
            PutAt(hx - 1 + brk * 0.4, hy, '/', hero * 0.38);
            PutAt(hx + 1 + brk * 0.4, hy, '\\', hero * 0.38);
            // ось вращения
            for (double y = hy - 14; y < floorY; y += 1.0) PutAt(hx + lean * 0.8, y, ':', hero * 0.07);
        }

        // L2 — танцующие пары теней.
        double crowd = Window(p, 0.10, 0.95, 0.08);
        for (int k = 0; k < 6; k++)
        {
            double px = f.Cols * (0.16 + 0.125 * k) + Math.Sin(t * 0.5 + k * 1.7) * 1.8;
            double py = floorY - 1;
            double sway = Math.Sin(t * 1.3 + k * 2.0) * 1.1;
            PutAt(px + sway * 0.3, py - 7, 'o', crowd * 0.26);
            for (int r = -6; r < 0; r++)
            {
                double q = (r + 7) / 7.0;
                PutAt(px + sway * 0.3 * (1 - q), py + r, '|', crowd * (0.16 + 0.10 * q));
            }
            PutAt(px - 1.1 + sway * 0.5, py - 5, '/', crowd * 0.18);
            PutAt(px + 1.1 + sway * 0.5, py - 5, '\\', crowd * 0.18);
        }

        // L3 — пепел вместо конфетти: к финалу падает плотнее.
        double ashA = 0.30 + 0.70 * Slew(p, 0.52, 0.90);
        for (int i = 0; i < 90; i++)
        {
            double sp = 0.35 + 0.9 * Hash01(i, 1, 1323);
            double y = ((Hash01(i, 2, 1325) * f.Rows + t * sp) % f.Rows + f.Rows) % f.Rows;
            double x = ((Hash01(i, 3, 1327) * f.Cols - t * 0.25 + Math.Sin(t * 0.6 + i) * 1.6) % f.Cols
                + f.Cols) % f.Cols;
            PutAt(x, y, i % 5 == 0 ? '*' : i % 3 == 0 ? '\'' : '.',
                (0.14 + 0.28 * Hash01(i, 4, 1337)) * ashA);
        }

        // L4 — титры: посмертие → Ревашоль горит → свобода-абстракция.
        double capY = f.Rows * 0.855;
        CaptionCenter(in f, "ДИСКО ПОСМЕРТИЯ", capY, Window(p, 0.14, 0.31, 0.05), 1341,
            Window(p, 0.24, 0.31, 0.03));
        CaptionCenter(in f, "РЕВАШОЛЬ ГОРИТ", capY, Window(p, 0.50, 0.66, 0.05), 1343,
            Window(p, 0.60, 0.66, 0.03));
        CaptionCenter(in f, "СВОБОДА — АБСТРАКЦИЯ", capY, Window(p, 0.74, 0.90, 0.05), 1345,
            Window(p, 0.82, 0.90, 0.03));

        // Финал: шар падает, кадр выбеливается и гаснет.
        FlashScreen(flash, 1347);
        DarkenAll(0.45 * Slew(p, 0.985, 1.0));
        GlowPass(2.4, 0.55);
        Grade(in f, 0.55, 0.09, 0.10);
    }

    // =====================================================================
    //  Море волнуется · русалка в клетке-океане (32 с)
    //  1) 0–5   три яруса волн, прилив
    //  2) 5–11  русалка на скале смотрит на закат
    //  3) 11–17 «РАЗ · ДВА · ТРИ» в небе, валы перекрывают буквы
    //  4) 17–24 корабль-скелет уходит на дно, якорь тянет вниз
    //  5) 24–29 дно: коралловые замки, жемчуг, капитан рядом
    //  6) 29–32 синяя тьма, одна строка «НАУЧИТЕ ХОДИТЬ», пузырьки
    //  Палитра: #04121F · #0B3D5C · #2EC4B6 · #F4A261 · #EAF4F4
    // =====================================================================

    private void SceneSeaWorried(in Frame f)
    {
        ClearGrid();
        double t = f.T;
        const double P = 32.0;
        double p = Cycle(t, P);
        int horizon = (int)(f.Rows * 0.52);
        if (horizon < 8) horizon = 8;
        if (horizon > f.Rows - 6) horizon = f.Rows - 6;
        double mermaid = Window(p, 0.12, 0.36, 0.08) + Window(p, 0.74, 0.95, 0.06);
        double sink = Slew(p, 0.52, 0.62) * (1 - Slew(p, 0.86, 0.96));
        double count = Window(p, 0.30, 0.58, 0.03);
        double deep = Slew(p, 0.72, 0.84) * (1 - Slew(p, 0.95, 1.0));
        double end = Slew(p, 0.90, 1.0);

        // L0 — закат: золото у горизонта, холод сверху.
        double sunX = f.Cols * 0.70;
        for (int r = 0; r < horizon; r++)
        {
            double q = r / (double)horizon;
            for (int c = 0; c < f.Cols; c++)
            {
                double n = Noise(c * 0.06 + t * 0.015, r * 0.10, 1501);
                double band = Math.Exp(-Math.Pow((r - horizon * 0.86) / Math.Max(2.0, horizon * 0.22), 2));
                double lv = 0.08 + 0.10 * q + 0.10 * n + 0.20 * band * (0.7 + 0.3 * n);
                Put(c, r, n > 0.63 ? ':' : '.', lv);
            }
        }
        // Солнце, уходящее в воду.
        double sunY = horizon - f.Rows * 0.035;
        double sunR = Math.Max(2.4, f.Rows * 0.075);
        for (int r = 0; r < horizon + 2 && r < f.Rows; r++)
        {
            double py = (r + 0.5 - sunY) * 1.8;
            for (int c = (int)(sunX - sunR * 1.4); c <= (int)(sunX + sunR * 1.4); c++)
            {
                if ((uint)c >= (uint)f.Cols) continue;
                double px = c + 0.5 - sunX;
                double rd = Math.Sqrt(px * px + py * py);
                if (rd > sunR * 2.2) continue;
                double lv = Math.Max(0, 1 - rd / (sunR * 2.2));
                Put(c, r, rd < sunR ? '#' : rd < sunR * 1.5 ? '*' : '.', 0.22 + 0.68 * lv);
            }
        }

        // L4 — счёт волн; валы нарисованы позже и перекрывают буквы.
        if (count > 0.02)
        {
            double cy = horizon - f.Rows * 0.20;
            CaptionCenter(in f, "РАЗ", cy, Window(p, 0.30, 0.39, 0.025), 1503);
            CaptionCenter(in f, "ДВА", cy, Window(p, 0.39, 0.48, 0.025), 1505);
            CaptionCenter(in f, "ТРИ", cy, Window(p, 0.48, 0.58, 0.025), 1507);
        }

        // L1 — три яруса волн: раз-два-три, прилив.
        double topLimit = horizon - f.Rows * 0.16;
        for (int layer = 0; layer < 3; layer++)
        {
            double amp = f.Rows * (0.06 + 0.045 * layer);
            double baseY = horizon + f.Rows * (0.04 + 0.095 * layer);
            double speed = 0.12 + 0.035 * layer;
            for (int c = 0; c < f.Cols; c++)
            {
                double swell = Math.Sin(c * (0.09 + 0.018 * layer) + t * speed + layer * 1.7)
                    + 0.45 * Math.Sin(c * 0.032 - t * speed * 0.55 + layer);
                double crestY = baseY - amp * swell;
                int r0 = (int)crestY;
                if (r0 < topLimit || r0 >= f.Rows) continue;
                Put(c, r0, '~', 0.56 + 0.12 * layer);
                if (r0 + 1 < f.Rows) Put(c, r0 + 1, '_', 0.38 + 0.08 * layer);
                for (int r = r0 + 2; r < f.Rows; r++)
                {
                    double q2 = (r - crestY) / Math.Max(1.0, f.Rows - crestY);
                    if (Hash01(c, r, 1509 + layer) > 0.30) continue;
                    Put(c, r, '.', (0.10 + 0.14 * (1 - q2)) * (0.8 + 0.2 * layer));
                }
            }
        }
        // Пенный след вдоль гребней.
        for (int i = 0; i < 54; i++)
        {
            double c = Hash01(i, 6, 1511) * f.Cols;
            double y = horizon - f.Rows * 0.06 + Hash01(i, 7, 1513) * (f.Rows - horizon) * 0.5;
            double ph = Hash01(i, 8, 1515) * Math.Tau;
            PutAt(c + Math.Sin(t * 0.35 + ph) * 1.6, y + Math.Sin(t * 0.2 + ph) * 0.8,
                Hash01(i, 9, 1517) > 0.68 ? '*' : '.', 0.30 + 0.24 * Hash01(i, 10, 1519));
        }

        // Лунная/солнечная дорожка от заката по воде.
        for (int i = 0; i < 18; i++)
        {
            double y = horizon + 1 + i * 0.7;
            if (y >= f.Rows) break;
            double w = 1.5 + i * 0.5;
            for (double d = -w; d <= w; d += 1.0)
                if (Hash01(i, (int)d + 4, 1541) > 0.35)
                    PutAt(sunX + d + Math.Sin(t * 0.3 + i) * 0.6, y,
                        i % 2 == 0 ? '~' : '.', 0.34 - i * 0.012);
        }

        // L2 — русалка на скале справа: хвост свисает к воде.
        if (mermaid > 0.02)
        {
            double rx = f.Cols * 0.79;
            double ry = horizon + 1;
            double sway = Math.Sin(t * 0.6) * 0.7;
            for (int r = 0; r < 5; r++)
            {
                int half = 5 - r;
                for (int d = -half; d <= half; d++) PutAt(rx + d, ry - 4 + r, '#', 0.16 + 0.04 * r);
            }
            double hy = ry - 5;
            PutAt(rx + sway * 0.4, hy - 8, 'o', 0.90 * mermaid);
            // волосы и плечи
            PutAt(rx - 1 + sway * 0.4, hy - 9, ')', 0.62 * mermaid);
            PutAt(rx + 1 + sway * 0.4, hy - 9, '(', 0.62 * mermaid);
            PutAt(rx - 1 + sway * 0.4, hy - 7, ')', 0.55 * mermaid);
            for (int i = 0; i < 4; i++) PutAt(rx + sway * 0.5, hy - 6 + i, '|', 0.58 * mermaid);
            // хвост: дуга вниз-вправо к воде
            for (int i = 0; i < 9; i++)
                PutAt(rx + 1 + i * 0.9 + sway * 0.4, hy - 3.4 + i * 0.55,
                    i > 5 ? '~' : i > 2 ? '\\' : '.', 0.62 * mermaid * (1 - i * 0.045));
            PutAt(rx + 9 + sway * 0.4, hy + 1.6, '~', 0.44 * mermaid);
        }

        // L1/L2 — корабль-скелет уходит на дно, якорь тянет вниз.
        if (sink > 0.02)
        {
            double sx = f.Cols * 0.32;
            double sy = horizon + f.Rows * (0.10 + 0.24 * sink);
            // корпус и обшивка
            PutAt(sx - 5, sy - 1, '/', 0.62 * sink);
            for (int k = -4; k <= 4; k++) PutAt(sx + k, sy, k == 0 ? 'o' : '_', 0.68 * sink);
            PutAt(sx + 5, sy - 1, '\\', 0.62 * sink);
            for (int k = -2; k <= 2; k += 2) PutAt(sx + k, sy - 1, '|', 0.46 * sink);
            // мачты и порванные паруса
            for (double y = 2; y <= 8; y += 1.0) PutAt(sx - 2, sy - y, '|', 0.55 * sink);
            for (double y = 2; y <= 6; y += 1.0) PutAt(sx + 2, sy - y, '|', 0.50 * sink);
            for (int k = 1; k <= 3; k++) PutAt(sx - 2 + k, sy - 6 - k * 0.4, '>', 0.45 * sink);
            PutAt(sx - 3, sy - 8, '/', 0.55 * sink);
            PutAt(sx + 3, sy - 7, '\\', 0.50 * sink);
            // якорная цепь вниз, к якорю
            DottedStroke(sx, sy + 1, sx - 3, sy + 9, '+', 0.40 * sink, 0.9, 1521, false);
            PutAt(sx - 3, sy + 10, 'o', 0.45 * sink);
        }

        // L1 — дно: коралловые замки, жемчуг, капитан рядом с русалкой.
        if (deep > 0.02)
        {
            int bedY = (int)(f.Rows * 0.84);
            for (int r = bedY; r < f.Rows; r++)
                for (int c = 0; c < f.Cols; c++)
                    Put(c, r, ((r + c) & 1) == 0 ? '.' : ':', (0.09 + 0.03 * (r - bedY)) * deep);
            for (int i = 0; i < 7; i++)
            {
                double bx = f.Cols * (0.08 + 0.13 * i);
                double h = 3 + Hash01(i, 1, 1523) * 5;
                for (double y = 0; y <= h; y += 1.0)
                {
                    PutAt(bx, bedY - y, '|', 0.26 * deep);
                    if (y > h * 0.4)
                    {
                        PutAt(bx - 1 - y * 0.15, bedY - y, '(', 0.20 * deep);
                        PutAt(bx + 1 + y * 0.15, bedY - y, ')', 0.20 * deep);
                    }
                }
                PutAt(bx, bedY - h - 0.6, '*', 0.52 * deep);
            }
            for (int i = 0; i < 14; i++)
            {
                double x = Hash01(i, 2, 1525) * f.Cols;
                double y = bedY + Hash01(i, 3, 1527) * (f.Rows - bedY);
                PutAt(x, y, Hash01(i, 4, 1529) > 0.6 ? 'o' : '.', 0.32 * deep);
            }
            DrawStanding(f.Cols * 0.62, bedY, 7, 0.50 * deep);
            double mx2 = f.Cols * 0.72;
            PutAt(mx2, bedY - 6, 'o', 0.55 * deep);
            PutAt(mx2 - 1, bedY - 5, ')', 0.45 * deep);
            for (int i = 0; i < 3; i++) PutAt(mx2, bedY - 4 + i, '|', 0.42 * deep);
            for (int i = 0; i < 4; i++) PutAt(mx2 + 1 + i * 0.7, bedY - 2 + i * 0.6, '~', 0.40 * deep);
        }

        // L3 — пузырьки вверх; финал уходит в тёмно-синий.
        for (int i = 0; i < 18; i++)
        {
            double sp = 0.4 + 0.9 * Hash01(i, 5, 1531);
            double y = ((Hash01(i, 6, 1533) * f.Rows - t * sp) % f.Rows + f.Rows) % f.Rows;
            double x = Hash01(i, 7, 1535) * f.Cols + Math.Sin(t * 0.5 + i) * 1.2;
            PutAt(x, y, 'o', 0.16 + 0.18 * Hash01(i, 8, 1537) + 0.30 * end);
        }

        DarkenAll(0.55 * end);
        CaptionCenter(in f, "НАУЧИТЕ ХОДИТЬ", f.Rows * 0.80, Window(p, 0.93, 1.0, 0.02), 1539);
        GlowPass(2.4, 0.50);
        Grade(in f, 0.52, 0.08, 0.10);
    }

    // =====================================================================
    //  ОКО (EYE) · термоядерная молитва (34 с)
    //  1) 0–5   бетонная комната, мел и формулы на стене
    //  2) 5–11  вокруг формул вращаются орбиты электронов
    //  3) 11–17 таймер [ 3 ] [ 2 ] [ 1 ], свет нарастает
    //  4) 17–22 вспышка, из центра растёт гриб
    //  5) 22–28 выжженная земля, силуэт преклоняет чело, над ним око
    //  6) 28–34 дым рассеивается, око закрывается, «БА-БАХ»
    //  Палитра: #05060A · #FF6B00 · #FFD23F · #9A9DA6 · #B3001B
    // =====================================================================

    private void SceneTheEye(in Frame f)
    {
        ClearGrid();
        double t = f.T;
        const double P = 34.0;
        double p = Cycle(t, P);
        double chalk = Slew(p, 0.04, 0.12) * (1 - Slew(p, 0.50, 0.56));
        double atom = Window(p, 0.14, 0.40, 0.05);
        double countdown = Window(p, 0.30, 0.52, 0.03);
        double heat = Slew(p, 0.28, 0.50);
        double flash = Window(p, 0.505, 0.555, 0.008);
        double mush = Slew(p, 0.52, 0.58) * (1 - Slew(p, 0.66, 0.76));
        double ash = Slew(p, 0.60, 0.70) * (1 - Slew(p, 0.98, 1.0));
        double eye = Slew(p, 0.64, 0.74) * (1 - Slew(p, 0.90, 0.995));
        double smokeA = 1 - Slew(p, 0.86, 1.0);
        double lid = Slew(p, 0.88, 0.99);

        // L0 — бетонная комната: зерно, швы опалубки; с отсчётом свет нарастает.
        for (int r = 0; r < f.Rows; r++)
        {
            double q = r / (double)Math.Max(1, f.Rows - 1);
            for (int c = 0; c < f.Cols; c++)
            {
                double n = Noise(c * 0.12 + t * 0.01, r * 0.18, 1601);
                double lv = 0.05 + 0.07 * n + 0.03 * (1 - q) + 0.16 * heat * (1 - q);
                Put(c, r, n > 0.68 ? ':' : '.', lv);
            }
        }
        for (int c = 0; c < f.Cols; c += Math.Max(6, f.Cols / 6))
            for (int r = 0; r < f.Rows; r++) PutIfEmpty(c, r, '|', 0.10);
        for (int r = 0; r < f.Rows; r += Math.Max(5, f.Rows / 6))
            for (int c = 0; c < f.Cols; c++) PutIfEmpty(c, r, '-', 0.08);

        // L4 — мел: формулы как молитвы, печать буква за буквой.
        if (chalk > 0.02)
        {
            double rev = Clamp01((p - 0.04) / 0.16);
            double lv = chalk * 0.95;
            DrawCaption("E = MC2", f.Cols * 0.10, f.Rows * 0.16, lv, 1603, 0, rev);
            DrawCaption("2H + 3H = HE", f.Cols * 0.08, f.Rows * 0.23, lv * 0.90, 1605, 0, rev);
            DrawCaption("D + T = HE + N", f.Cols * 0.52, f.Rows * 0.14, lv * 0.80, 1607, 0, rev);
            DrawCaption("O = 10^9 K", f.Cols * 0.66, f.Rows * 0.30, lv * 0.70, 1609, 0, rev);
        }

        // L2 — атом: три орбиты и электроны.
        if (atom > 0.02)
        {
            double ax = f.Cols * 0.74;
            double ay = f.Rows * 0.30;
            double R = Math.Min(f.Cols * 0.20, f.Rows * 0.80);
            for (int ring = 0; ring < 3; ring++)
            {
                double a0 = t * 0.30 + ring * Math.PI / 3.0;
                double ca = Math.Cos(a0), sa = Math.Sin(a0);
                for (int s = 0; s < 84; s++)
                {
                    double a = s / 84.0 * Math.Tau;
                    double ex = Math.Cos(a) * R;
                    double ey = Math.Sin(a) * R * 0.42;
                    PutAt(ax + ex * ca - ey * sa, ay + ex * sa + ey * ca,
                        s % 9 == 0 ? 'o' : '.', atom * 0.42);
                }
                double ea = t * (1.0 + 0.35 * ring) + ring * 2.1;
                double eex = Math.Cos(ea) * R;
                double eey = Math.Sin(ea) * R * 0.42;
                PutAt(ax + eex * ca - eey * sa, ay + eex * sa + eey * ca, 'o', atom * 0.95);
            }
            PutAt(ax, ay, '*', atom * 0.85);
            PutAt(ax - 1, ay, '-', atom * 0.55);
            PutAt(ax + 1, ay, '-', atom * 0.55);
        }

        // L4 — таймер и нарастающий свет.
        if (countdown > 0.02)
        {
            string timer = p < 0.375 ? "[ 3 ]" : p < 0.44 ? "[ 2 ]" : "[ 1 ]";
            double blink = 0.72 + 0.28 * Math.Sin(t * 9.0);
            CaptionCenter(in f, timer, f.Rows * 0.54, countdown * blink, 1611);
            for (int i = 0; i < 18; i++)
            {
                double ang = i / 18.0 * Math.Tau + t;
                double rad = f.Rows * (0.10 + 0.28 * heat);
                PutAt(f.Cx + Math.Cos(ang) * rad, f.Cy + Math.Sin(ang) * rad * 0.5,
                    '.', countdown * 0.28);
            }
        }

        // L0/L3 — вспышка и гриб: единственный почти белый кадр.
        FlashScreen(flash, 1613);
        if (mush > 0.02)
        {
            int groundY = (int)(f.Rows * 0.68);
            DrawMushroom(f.Cx, groundY, 3.5 + 8.0 * mush, 0.95 * mush + 0.25);
            for (int k = 0; k < 2; k++)
            {
                double rr = (1 - mush) * 2 + k;
                for (int s = 0; s < 90; s++)
                {
                    double a = s / 90.0 * Math.Tau;
                    PutAt(f.Cx + Math.Cos(a) * f.Cols * 0.20 * rr,
                        groundY + 2 + Math.Sin(a) * f.Rows * 0.10 * rr, '.', 0.35 * mush);
                }
            }
        }

        // L1 — выжженная земля, обугленные стволы, преклонённый силуэт.
        if (ash > 0.02)
        {
            int groundY = (int)(f.Rows * 0.74);
            for (int r = groundY; r < f.Rows; r++)
            {
                double d = (r - groundY) / (double)Math.Max(1, f.Rows - groundY);
                for (int c = 0; c < f.Cols; c++)
                {
                    double n = Noise(c * 0.18, r * 0.3 + t * 0.02, 1615);
                    Put(c, r, n > 0.62 ? ':' : '.', ash * (0.08 + 0.16 * n + 0.06 * (1 - d)));
                }
            }
            for (int i = 0; i < 6; i++)
            {
                double bx = f.Cols * (0.06 + 0.17 * i);
                double h = 2 + Hash01(i, 1, 1617) * 6;
                for (double y = 0; y < h; y += 1.0)
                    PutAt(bx + Math.Sin(y * 0.4 + i) * 0.5, groundY - y, '|',
                        ash * 0.30 * (1 - y / Math.Max(1.0, h) * 0.4));
            }
            double px = f.Cx + f.Cols * 0.22;
            double baseY = groundY - 1;
            for (int i = 0; i <= 9; i++)
            {
                double q = i / 9.0;
                PutAt(px + q * 0.5 - q * q * 1.2, baseY - i, i < 3 ? '\\' : '|',
                    ash * (0.35 + 0.30 * q));
            }
            // голова опущена, плечи над ней
            PutAt(px + 1.6, baseY - 8.4, 'o', ash * 0.85);
            PutAt(px + 2.4, baseY - 8.0, '-', ash * 0.60);
            PutAt(px + 2.2, baseY - 9.2, '.', ash * 0.40);
            DottedStroke(px, baseY - 3, px - 3.5, baseY, '/', ash * 0.55, 0.9, 1619, false);
            DottedStroke(px + 3, baseY - 3, px + 4.5, baseY, '\\', ash * 0.40, 0.9, 1620, false);
            // пепел падает
            for (int i = 0; i < 26; i++)
            {
                double x = Hash01(i, 2, 1621) * f.Cols + Math.Sin(t * 0.4 + i) * 1.2;
                double y = ((Hash01(i, 3, 1623) * f.Rows + t * 0.3) % f.Rows + f.Rows) % f.Rows;
                PutAt(x, y, i % 4 == 0 ? '\'' : '.', 0.12 + 0.14 * Hash01(i, 4, 1625));
            }
        }

        // L2 — «око»: миндаль, радужка, лучи; к финалу веко опускается.
        if (eye > 0.02)
        {
            double ex = f.Cx - f.Cols * 0.04;
            double ey = f.Rows * 0.24;
            double ea = f.Cols * 0.26;
            double eb = f.Rows * 0.13;
            for (int r = 0; r < f.Rows; r++)
            {
                double py = (r + 0.5 - ey) * 1.8;
                for (int c = 0; c < f.Cols; c++)
                {
                    double px = c + 0.5 - ex;
                    double nx = px / ea;
                    if (Math.Abs(nx) >= 1) continue;
                    double lidY = Math.Sqrt(1 - nx * nx);
                    double top = -eb * lidY;
                    double bot = eb * lidY;
                    if (py < top || py > bot) continue;
                    if (py < top + lid * (bot - top)) continue;
                    double dd = px * px / (ea * ea) + py * py / (eb * eb);
                    if (dd > 1) continue;
                    double pupil = Math.Sqrt(px * px + py * py) / Math.Max(0.001, eb * 0.55);
                    char g;
                    double lv;
                    if (pupil < 0.45) { Put(c, r, ' ', 0); continue; }
                    else if (pupil < 1.0) { g = 'O'; lv = eye * (0.95 - 0.25 * pupil); }
                    else { g = dd > 0.86 ? '#' : ':'; lv = eye * (0.38 + 0.34 * (1 - dd)); }
                    Put(c, r, g, lv);
                }
            }
            if (lid < 0.5)
            {
                for (int k = 0; k < 8; k++)
                {
                    double a = k / 8.0 * Math.Tau + t * 0.05;
                    double r0 = 1.12;
                    DottedStroke(ex + Math.Cos(a) * ea * r0, ey + Math.Sin(a) * eb * r0,
                        ex + Math.Cos(a) * ea * (r0 + 0.32), ey + Math.Sin(a) * eb * (r0 + 0.32),
                        Math.Cos(a) > 0 ? '/' : '\\', eye * 0.42, 0.9, 1627 + k, false);
                }
            }
            if (lid > 0.03)
            {
                for (int c = (int)(ex - ea); c <= (int)(ex + ea); c++)
                {
                    if ((uint)c >= (uint)f.Cols) continue;
                    double nx = (c + 0.5 - ex) / ea;
                    if (Math.Abs(nx) >= 1) continue;
                    double lidY = Math.Sqrt(1 - nx * nx);
                    double yRow = ey + (-eb + 2 * eb * lid) * lidY / 1.8;
                    Put(c, (int)Math.Round(yRow), '-', eye * 0.70);
                }
            }
        }

        // L3 — дым рассеивается, в кадре остаётся тишина.
        if (smokeA < 0.99)
        {
            for (int i = 0; i < 30; i++)
            {
                double x = Hash01(i, 5, 1629) * f.Cols + Math.Sin(t * 0.3 + i) * 2.0;
                double y = ((Hash01(i, 6, 1631) * f.Rows * 0.7 - t * 0.25) % (f.Rows * 0.7)
                    + f.Rows * 0.7) % (f.Rows * 0.7);
                PutAt(x, y, i % 3 == 0 ? ':' : '.', (1 - smokeA) * (0.10 + 0.12 * Hash01(i, 7, 1633)));
            }
        }

        // L4 — титры молитвы: с нами Бог → термоядерное око → ба-бах.
        double capY = f.Rows * 0.90;
        CaptionCenter(in f, "С НАМИ БОГ", capY, Window(p, 0.10, 0.24, 0.03), 1635);
        CaptionCenter(in f, "ТЕРМОЯДЕРНОЕ ОКО", capY, Window(p, 0.62, 0.78, 0.03), 1637);
        CaptionCenter(in f, "БА-БАХ", capY, Window(p, 0.84, 0.97, 0.03), 1639,
            Window(p, 0.90, 0.97, 0.03));

        GlowPass(3.0, 0.65);
        Grade(in f, 0.54, 0.11, 0.10);
    }

    // =====================================================================
    //  Стотысячекрылым · птицы, которым тесно в теле (36 с)
    //  1) 0–6   решётка клетки приближается, внутри силуэт
    //  2) 6–13  за решёткой пролетает косяк (v, ^, >)
    //  3) 13–20 решётка тает, герой вспоминает полёт: руки-крылья
    //  4) 20–28 крылья множатся, заполняют кадр, решётка рвётся
    //  5) 28–33 чистое небо, внизу земля с дырами
    //  6) 33–36 весь кадр — косяк, уходящий в точку
    //  Палитра: #0A0F1A · #4C6EF5 · #A9C7FF · #C9A227 · #E8ECEF
    // =====================================================================

    private void SceneHundredWings(in Frame f)
    {
        ClearGrid();
        double t = f.T;
        const double P = 36.0;
        double p = Cycle(t, P);
        int horizon = (int)(f.Rows * 0.80);
        if (horizon < 10) horizon = 10;
        if (horizon > f.Rows - 2) horizon = f.Rows - 2;
        double cageIn = Slew(p, 0.0, 0.10);
        double cageBreak = Slew(p, 0.50, 0.62);
        double cage = cageIn * (1 - cageBreak);
        double memory = Window(p, 0.16, 0.44, 0.06);
        double flock = Slew(p, 0.14, 0.30) * (1 - Slew(p, 0.95, 1.0));
        double many = Slew(p, 0.46, 0.62) * (1 - Slew(p, 0.90, 1.0));
        double clean = Slew(p, 0.70, 0.82);
        double final = Slew(p, 0.90, 1.0);

        // L0 — холодное ночное небо, туманность Андромеды.
        for (int r = 0; r < f.Rows; r++)
        {
            double q = r / (double)Math.Max(1, f.Rows - 1);
            for (int c = 0; c < f.Cols; c++)
            {
                double n = Noise(c * 0.08 + t * 0.008, r * 0.11, 1701);
                double neb = Math.Exp(-Math.Pow((c - f.Cols * 0.16) / (f.Cols * 0.24), 2))
                    * Math.Exp(-Math.Pow((r - f.Rows * 0.20) / (f.Rows * 0.20), 2));
                double lv = 0.05 + 0.09 * n + 0.22 * neb + 0.06 * q * clean;
                Put(c, r, n > 0.66 ? ':' : '.', lv);
            }
        }
        for (int i = 0; i < 70; i++)
        {
            int c = Hash(i, 1, 1703) % f.Cols;
            int r = Hash(i, 2, 1705) % Math.Max(1, horizon);
            double tw = 0.5 + 0.5 * Math.Sin(t * (0.25 + Hash01(i, 3, 1707)) + i);
            if (tw < 0.35) continue;
            Put(c, r, Hash(i, 4, 1709) % 7 == 0 ? '+' : '.', 0.16 + 0.45 * tw);
        }

        // L1 — решётка клетки: приближается, потом рвётся.
        if (cage > 0.02)
        {
            int step = Math.Max(4, (int)(f.Cols * (0.10 + 0.05 * cageIn)));
            int hstep = Math.Max(3, (int)(f.Rows * (0.18 + 0.05 * cageIn)));
            for (int r = 0; r < f.Rows; r++)
            {
                for (int c = 0; c < f.Cols; c++)
                {
                    bool vbar = c % step == 0;
                    bool hbar = r % hstep == 0;
                    if (!vbar && !hbar) continue;
                    if (Hash01(c, r, 1711) < 0.25 + 0.7 * cageBreak) continue;
                    char g = vbar && hbar ? '+' : vbar ? '|' : '-';
                    Put(c, r, g, cage * (0.30 + 0.10 * Hash01(c, r, 1713)));
                }
            }
        }

        // L2 — человек в клетке: руки-крылья в фазе памяти.
        double figure = 1 - Slew(p, 0.52, 0.60);
        if (figure > 0.02)
        {
            double fx = f.Cx - f.Cols * 0.02;
            double fy = horizon - 1;
            DrawStanding(fx, fy, 8 + 2 * memory, 0.55 * figure);
            if (memory > 0.05)
            {
                for (int k = 1; k <= 6; k++)
                {
                    double q = k / 6.0;
                    PutAt(fx - k * 1.1, fy - 7.5 - k * 0.8, '\\', 0.55 * memory * (1 - q * 0.5));
                    PutAt(fx + k * 1.1, fy - 7.5 - k * 0.8, '/', 0.55 * memory * (1 - q * 0.5));
                }
            }
        }

        // L3 — косяк: птицы текут влево; к кульминации их «сто тысяч».
        int extra = (int)(26 * many);
        for (int i = 0; i < 16 + extra; i++)
        {
            double depth = Hash01(i, 5, 1715);
            double speed = (0.6 + 1.6 * depth) * (1 + 0.35 * many);
            double period = f.Cols + 18.0;
            double x = ((Hash01(i, 6, 1717) * period + t * speed) % period) - 9;
            double y = f.Rows * (0.10 + 0.74 * Hash01(i, 7, 1719)) + Math.Sin(t * 0.25 + i * 1.7) * 1.6 * depth;
            double tx = f.Cols * 0.62, ty = f.Rows * 0.30;
            x = x * (1 - final) + tx * final;
            y = y * (1 - final) + ty * final;
            double flap = 0.5 + 0.5 * Math.Sin(t * (1.6 + 2.4 * depth) + i * 2.3);
            double span = (1.0 + 2.6 * depth) * (0.6 + 0.6 * many) * (1 - 0.55 * final);
            double lv = (0.22 + 0.42 * depth) * (1 - 0.5 * clean) * (flock + 0.15 * many)
                + 0.18 * memory * (1 - depth);
            if (lv < 0.03) continue;
            DrawBird(x, y, span, flap, Math.Min(0.95, lv));
        }
        // Обломки решётки, ставшие птицами.
        if (cageBreak > 0.05)
        {
            for (int i = 0; i < 20; i++)
            {
                double x = Hash01(i, 8, 1721) * f.Cols + t * (0.4 + 0.8 * Hash01(i, 9, 1723));
                double y = Hash01(i, 10, 1725) * f.Rows * 0.86;
                double flap = 0.5 + 0.5 * Math.Sin(t * 1.9 + i);
                DrawBird(x, y, 1.2 + 1.6 * Hash01(i, 11, 1727), flap,
                    0.36 * cageBreak * (0.6 + 0.5 * memory));
            }
        }

        // L1 — чистое небо и земля с дырами.
        if (clean > 0.02)
        {
            for (int r = horizon; r < f.Rows; r++)
            {
                double d = (r - horizon) / (double)Math.Max(1, f.Rows - horizon);
                for (int c = 0; c < f.Cols; c++)
                {
                    double n = Noise(c * 0.15, r * 0.25, 1729);
                    Put(c, r, n > 0.6 ? ':' : '.', (0.10 + 0.10 * n) * (1 - 0.5 * d) * clean);
                    if (Hash01(c, r, 1731) < 0.055 * clean)
                        Put(c, r, ((c + r) & 1) == 0 ? 'O' : 'o', 0.30 * clean);
                }
            }
        }

        // L4 — титры: чисто в небе → дыры на земле → стотысячекрылым.
        double capY = f.Rows * 0.885;
        CaptionCenter(in f, "В НЕБЕ ТАК ЧИСТО", capY, Window(p, 0.16, 0.30, 0.03), 1733);
        CaptionCenter(in f, "НА ЗЕМЛЕ — ДЫРЫ", capY, Window(p, 0.42, 0.56, 0.03), 1735);
        CaptionCenter(in f, "СТОТЫСЯЧЕКРЫЛЫМ", capY, Window(p, 0.88, 0.99, 0.03), 1737,
            Window(p, 0.94, 0.99, 0.02));

        GlowPass(2.2, 0.50);
        Grade(in f, 0.52, 0.05, 0.09);
    }

    // =====================================================================
    //  Цветы над черепами · смерть как смена парадигмы (32 с)
    //  1) 0–5   пустое поле, на горизонте многоэтажки
    //  2) 5–11  черепа проступают из земли ровными рядами
    //  3) 11–17 карандаш ведёт линию и рисует цветок, в углу гербарий
    //  4) 17–24 из черепов пробиваются стебли и цветы
    //  5) 24–29 цветы сплетаются в венок и опускаются на голову
    //  6) 29–32 кладбище становится полем цветов, свет мягчает
    //  Палитра: #17120E · #6B8E23 · #B5651D · #D9C7A7 · #F2E8D5
    // =====================================================================

    private void SceneFlowersOnSkulls(in Frame f)
    {
        ClearGrid();
        double t = f.T;
        const double P = 32.0;
        double p = Cycle(t, P);
        int ground = (int)(f.Rows * 0.55);
        if (ground < 10) ground = 10;
        if (ground > f.Rows - 6) ground = f.Rows - 6;
        double emerge = Slew(p, 0.14, 0.30);
        double pencil = Window(p, 0.32, 0.56, 0.05);
        double grow = Slew(p, 0.50, 0.74);
        double wreath = Window(p, 0.74, 0.92, 0.06);
        double bloom = Slew(p, 0.86, 0.99);
        double sheet = Window(p, 0.28, 0.52, 0.06);

        // L0 — тихие сумерки над полем; к финалу свет мягчает.
        for (int r = 0; r < f.Rows; r++)
        {
            double q = r / (double)Math.Max(1, f.Rows - 1);
            for (int c = 0; c < f.Cols; c++)
            {
                double n = Noise(c * 0.08 + t * 0.006, r * 0.11, 1801);
                double dusk = Math.Exp(-Math.Pow((r - ground) / (f.Rows * 0.20), 2));
                double lv = 0.07 + 0.10 * n + 0.09 * dusk + 0.08 * bloom * (1 - q);
                Put(c, r, n > 0.65 ? ':' : '.', lv);
            }
        }
        // L1 — поле многоэтажек на горизонте.
        for (int b = 0; b < 12; b++)
        {
            int bx = (int)(f.Cols * (0.02 + 0.085 * b));
            int bw = Math.Max(2, (int)(f.Cols * 0.035));
            int bh = 2 + Hash(b, 1, 1803) % 4;
            for (int r = 0; r < bh; r++)
            {
                for (int c = bx; c < bx + bw; c++)
                {
                    bool edge = c == bx || c == bx + bw - 1;
                    PutIfEmpty(c, ground - 1 - r, edge ? '|' : '.', 0.16);
                    if (!edge && ((c + r) & 1) == 0) PutIfEmpty(c, ground - 1 - r, '_', 0.12);
                }
            }
        }
        // L1 — тёмная земля.
        for (int r = ground; r < f.Rows; r++)
        {
            for (int c = 0; c < f.Cols; c++)
            {
                double n = Noise(c * 0.16, r * 0.24 + t * 0.01, 1805);
                Put(c, r, n > 0.7 ? ',' : '.', 0.04 + 0.08 * n + 0.04 * bloom);
            }
        }
        // L2 — черепа проступают из земли ровными рядами.
        if (emerge > 0.02)
        {
            for (int i = 0; i < 9; i++)
            {
                double x = f.Cols * (0.06 + 0.105 * i);
                double y = ground + 1 + (i % 2);
                double r = 2.4 + Hash01(i, 1, 1807) * 1.8;
                DrawSkull(x, y, r, emerge * (0.55 + 0.25 * Hash01(i, 2, 1809)));
            }
            DrawSkull(f.Cols * 0.28, ground + 2, 5.6, emerge);
            DrawSkull(f.Cols * 0.55, ground + 3, 4.8, emerge * 0.92);
            DrawSkull(f.Cols * 0.78, ground + 4, 6.2, emerge);
            for (int i = 0; i < 22; i++)
            {
                double x = Hash01(i, 3, 1811) * f.Cols;
                double y = ground + 2 + Hash01(i, 4, 1813) * Math.Max(1.0, f.Rows - ground - 3);
                double a = Hash01(i, 5, 1815) * Math.PI - Math.PI / 2;
                double len = 1.2 + 2.0 * Hash01(i, 6, 1817);
                DottedStroke(x - Math.Cos(a) * len, y - Math.Sin(a) * len,
                    x + Math.Cos(a) * len, y + Math.Sin(a) * len,
                    '=', (0.12 + 0.10 * emerge) * 0.9, 0.7, 1819 + i, false);
            }
        }
        // L4/L1 — гербарий в углу: засушенный цветок на листе бумаги.
        if (sheet > 0.02)
        {
            int shx = (int)(f.Cols * 0.72);
            int shy = (int)(f.Rows * 0.08);
            int shw = Math.Max(8, (int)(f.Cols * 0.17));
            int shh = Math.Max(4, (int)(f.Rows * 0.17));
            for (int c = shx; c <= shx + shw; c++)
            {
                PutAt(c, shy, '=', 0.30 * sheet);
                PutAt(c, shy + shh, '=', 0.30 * sheet);
            }
            for (int r = shy; r <= shy + shh; r++)
            {
                PutAt(shx, r, '|', 0.30 * sheet);
                PutAt(shx + shw, r, '|', 0.30 * sheet);
            }
            double hx = shx + shw * 0.5;
            for (double y = 0; y < shh * 0.62; y += 1.0) PutAt(hx, shy + shh - 1 - y, '|', 0.26 * sheet);
            PutAt(hx - 1, shy + shh * 0.36, '(', 0.40 * sheet);
            PutAt(hx + 1, shy + shh * 0.36, ')', 0.40 * sheet);
            PutAt(hx, shy + shh * 0.26, '*', 0.55 * sheet);
            PutAt(shx + 1, shy + 1, ':', 0.25 * sheet);
        }
        // L2 — карандаш ведёт линию слева и рисует цветок.
        if (pencil > 0.02)
        {
            double q = Clamp01((p - 0.32) / 0.22);
            double px = f.Cols * (0.14 + 0.62 * q);
            double py = ground - f.Rows * 0.16 + Math.Sin(q * 5.0) * 1.5;
            for (int k = 0; k < 6; k++)
                PutAt(px - 0.8 - k * 0.9, py + 0.5 + k * 0.75, '\\', 0.32 * pencil);
            PutAt(px, py, '/', 0.85 * pencil);
            DrawFlower(px + 0.6, py - 0.5, 1.6 + 0.6 * Math.Sin(q * Math.Tau), q * 3.0, 0.70 * pencil);
            for (double y = py + 1; y < ground + 1; y += 1.0) PutAt(px + 0.6, y, '|', 0.16 * pencil);
        }
        // L1/L2 — рост: из черепов пробиваются стебли и цветы.
        if (grow > 0.02)
        {
            for (int i = 0; i < 8; i++)
            {
                double x = f.Cols * (0.10 + 0.115 * i) + Math.Sin(t * 0.2 + i) * 0.6;
                double baseY = ground + 2 + (i % 3);
                double h = (f.Rows * 0.11 + 2) * grow * (0.7 + 0.5 * Hash01(i, 7, 1821));
                double sway = Math.Sin(t * 0.3 + i * 1.4) * 0.7;
                for (double s = 0; s <= h; s += 1.0)
                {
                    double q = s / Math.Max(1.0, h);
                    PutAt(x + sway * q * q, baseY - s, q > 0.88 ? '.' : '|', 0.24 + 0.10 * q);
                }
                DrawFlower(x + sway, baseY - h, 2.0 + 0.9 * Hash01(i, 8, 1823),
                    t * 0.25 + i, 0.55 + 0.35 * grow);
            }
        }
        // L2 — венок сплетается и опускается на голову.
        if (wreath > 0.02)
        {
            double wcx = f.Cx;
            double descent = Slew(p, 0.74, 0.86);
            double wcy = f.Rows * 0.24 + f.Rows * 0.18 * descent;
            double rx = f.Cols * 0.12, ry = f.Rows * 0.09;
            for (int k = 0; k < 14; k++)
            {
                double a = k / 14.0 * Math.Tau + t * 0.10;
                DrawFlower(wcx + Math.Cos(a) * rx, wcy + Math.Sin(a) * ry, 1.2, a, 0.55 * wreath);
            }
            PutAt(wcx - rx * 0.55, wcy + ry * 0.85, '/', 0.35 * wreath);
            PutAt(wcx + rx * 0.55, wcy + ry * 0.85, '\\', 0.35 * wreath);
        }
        // L3 — опавшие лепестки.
        for (int i = 0; i < 26; i++)
        {
            double y = ground + 1 + ((Hash01(i, 9, 1825) * (f.Rows - ground) + t * 0.2)
                % Math.Max(1.0, f.Rows - ground - 1));
            double x = Hash01(i, 10, 1827) * f.Cols + Math.Sin(t * 0.2 + i) * 1.2;
            PutAt(x, y, i % 2 == 0 ? ',' : '.', 0.20 + 0.16 * Hash01(i, 11, 1829));
        }
        // L4 — титры: смерть не точка → цветы над черепами → дорога костей.
        double capY = f.Rows * 0.885;
        CaptionCenter(in f, "СМЕРТЬ — НЕ ТОЧКА", capY, Window(p, 0.10, 0.24, 0.03), 1831);
        CaptionCenter(in f, "ЦВЕТЫ НАД ЧЕРЕПАМИ", capY, Window(p, 0.34, 0.48, 0.03), 1833);
        CaptionCenter(in f, "ДОРОГА ЮНОСТИ — КОСТИ", capY, Window(p, 0.60, 0.74, 0.03), 1835,
            Window(p, 0.70, 0.74, 0.02));
        CaptionCenter(in f, "ПОСЛЕ СМЕРТИ — ЦВЕТЫ", capY, Window(p, 0.86, 0.99, 0.03), 1837,
            0, Slew(p, 0.86, 0.93));

        GlowPass(2.2, 0.50);
        Grade(in f, 0.55, 0.08, 0.10);
    }

    // =====================================================================
    //  Ад пуст, все бесы здесь · званый ужин в аду (34 с)
    //  1) 0–5   тёмный зал, накрытый стол, свечи мерцают
    //  2) 5–12  за столом проступают фигуры — все, кого любил
    //  3) 12–19 в центре зеркало, в нём пожирающий себя Бог
    //  4) 19–26 восемь врат встают и створки схлопываются
    //  5) 26–31 стол вспыхивает, бокалы подняты, «АД ПУСТ»
    //  6) 31–34 кадр сужается до зеркала, в нём один герой
    //  Палитра: #0D070A · #7A0E1E · #E63946 · #C9A227 · #F1E9DA
    // =====================================================================

    private void SceneHellEmpty(in Frame f)
    {
        ClearGrid();
        double t = f.T;
        const double P = 34.0;
        double p = Cycle(t, P);
        int floorY = (int)(f.Rows * 0.74);
        if (floorY < 10) floorY = 10;
        if (floorY > f.Rows - 4) floorY = f.Rows - 4;
        int tableY = floorY - (int)(f.Rows * 0.10);
        double guests = Slew(p, 0.12, 0.36);
        double mirror = Slew(p, 0.30, 0.42);
        double gates = Slew(p, 0.52, 0.68);
        double climax = Window(p, 0.70, 0.90, 0.05);
        double final = Slew(p, 0.88, 1.0);
        double beat = BeatOf(in f, 1.8);

        // L0 — винный дым зала и тёплое пятно над столом.
        for (int r = 0; r < f.Rows; r++)
        {
            for (int c = 0; c < f.Cols; c++)
            {
                double n = Noise(c * 0.07 + t * 0.02, r * 0.10 - t * 0.03, 2101);
                double smoke = Noise(c * 0.03 + t * 0.05, r * 0.05, 2103);
                double gdx = c + 0.5 - f.Cx;
                double gdy = (r + 0.5 - (tableY - f.Rows * 0.10)) * 2.0;
                double glow = 0.24 * Math.Exp(-Math.Sqrt(gdx * gdx + gdy * gdy) / Math.Max(4.0, f.Rows * 0.20));
                double lv = 0.05 + 0.13 * n + 0.10 * smoke * smoke + glow * (0.6 + 0.4 * climax);
                Put(c, r, smoke > 0.60 ? ':' : '.', lv);
            }
        }
        // L1 — восемь врат: столбы и арки; к кульминации створки сходятся.
        for (int g = 0; g < 8; g++)
        {
            double gx = f.Cols * (0.06 + 0.125 * g);
            double top = floorY - f.Rows * 0.34;
            double close = gates * 0.9;
            for (double y = top; y <= floorY; y += 1.0)
            {
                PutAt(gx - 1.4 + close, y, '|', 0.26 + 0.30 * gates);
                PutAt(gx + 1.4 - close, y, '|', 0.26 + 0.30 * gates);
            }
            for (int d = -1; d <= 1; d++) PutAt(gx + d, top, d == 0 ? '+' : '=', 0.40 + 0.35 * gates);
            char num = (char)('1' + g);
            PutAt(gx, top + 1, num, 0.35 + 0.30 * gates);
        }
        // L1 — стол: скатерть, бокалы, яблоко, свечи.
        for (int c = (int)(f.Cols * 0.17); c < (int)(f.Cols * 0.83); c++) Put(c, tableY, '=', 0.42);
        for (int c = (int)(f.Cols * 0.17); c < (int)(f.Cols * 0.83); c++) Put(c, tableY + 1, '-', 0.16);
        for (int i = 0; i < 7; i++)
        {
            double gx = f.Cols * (0.22 + 0.09 * i);
            PutAt(gx, tableY - 1, 'o', 0.52);
            PutAt(gx, tableY - 2, '|', 0.36);
            if (climax > 0.15) PutAt(gx, tableY - 3, '\\', 0.75 * climax);
        }
        PutAt(f.Cols * 0.50, tableY - 1, 'o', 0.75);
        PutAt(f.Cols * 0.50, tableY - 2, '|', 0.42);
        DrawCandle(f.Cols * 0.20, tableY, 3, t, 0.85);
        DrawCandle(f.Cols * 0.80, tableY, 3, t, 0.85);
        DrawCandle(f.Cols * 0.34, tableY, 2, t, 0.65);
        DrawCandle(f.Cols * 0.66, tableY, 2, t, 0.65);
        // L2 — гости проступают по одному: рога, глаза, силуэт.
        for (int i = 0; i < 9; i++)
        {
            double gx = f.Cols * (0.10 + 0.095 * i);
            double appear = Clamp01(guests * 1.7 - 0.30 - i * 0.10);
            if (appear <= 0.02) continue;
            DrawStanding(gx, tableY - 2, 6 + (i % 2), 0.42 * appear);
            PutAt(gx, tableY - 9.5, 'o', 0.55 * appear);
            PutAt(gx - 1.1, tableY - 10.4, '\\', 0.42 * appear);
            PutAt(gx + 1.1, tableY - 10.4, '/', 0.42 * appear);
            PutAt(gx - 0.6, tableY - 9.2, '@', (0.45 + 0.35 * climax) * appear);
            PutAt(gx + 0.6, tableY - 9.2, '@', (0.45 + 0.35 * climax) * appear);
        }
        // L2 — зеркало: в нём пожирающий себя Бог (кольцо с вращающейся пастью).
        if (mirror > 0.02)
        {
            int mw = Math.Max(10, (int)(f.Cols * 0.18));
            int mh = Math.Max(6, (int)(f.Rows * 0.22));
            int mx0 = (int)(f.Cx - mw * 0.5);
            int my0 = (int)(f.Rows * 0.12);
            for (int c = mx0; c <= mx0 + mw; c++)
            {
                PutAt(c, my0, '=', 0.40 * mirror);
                PutAt(c, my0 + mh, '=', 0.40 * mirror);
            }
            for (int r = my0; r <= my0 + mh; r++)
            {
                PutAt(mx0, r, '|', 0.40 * mirror);
                PutAt(mx0 + mw, r, '|', 0.40 * mirror);
            }
            double ocx = mx0 + mw * 0.5, ocy = my0 + mh * 0.5;
            double orad = Math.Min(mw * 0.28, mh * 0.50);
            double gapA = t * 0.5;
            for (int s = 0; s < 120; s++)
            {
                double a = s / 120.0 * Math.Tau;
                double da = Math.Atan2(Math.Sin(a - gapA), Math.Cos(a - gapA));
                if (Math.Abs(da) < 0.35) continue;
                PutAt(ocx + Math.Cos(a) * orad, ocy + Math.Sin(a) * orad * 1.25,
                    s % 6 == 0 ? '#' : ':', 0.50 * mirror + 0.30 * climax);
            }
            PutAt(ocx, ocy, '@', 0.85 * mirror);
            PutAt(ocx + Math.Cos(gapA) * orad, ocy + Math.Sin(gapA) * orad * 1.25, '^', 0.95 * mirror);
        }
        // L3 — искры свечей и винные блики.
        for (int i = 0; i < 60; i++)
        {
            double sp = 0.4 + 1.2 * Hash01(i, 1, 2111);
            double y = ((Hash01(i, 2, 2113) * tableY + t * sp) % Math.Max(1.0, tableY));
            double x = Hash01(i, 3, 2115) * f.Cols + Math.Sin(t * 0.5 + i) * 1.4;
            PutAt(x, f.Rows - y, Hash01(i, 4, 2117) > 0.7 ? '*' : '.',
                (0.25 + 0.30 * Hash01(i, 5, 2119)) * (0.7 + 0.3 * beat));
        }
        // Кульминация: огонь по кромке стола, тост.
        if (climax > 0.02)
        {
            for (double x = f.Cols * 0.17; x <= f.Cols * 0.83; x += 0.8)
            {
                double fl = Math.Sin(x * 0.7 + t * 3.0) * 0.5 + 0.5;
                PutAt(x, tableY - 0.5, fl > 0.6 ? '^' : '*', 0.62 * climax);
                PutAt(x, tableY - 1.5, '.', 0.30 * climax);
            }
        }

        // L4 — титры: восемь врат → рай → ад пуст.
        double capY = f.Rows * 0.90;
        CaptionCenter(in f, "ВОСЬМИ ВРАТ НЕ ХВАТИТ", capY, Window(p, 0.14, 0.28, 0.03), 2121);
        CaptionCenter(in f, "В РАЙ НЕ ВЛЕЗТЬ", capY, Window(p, 0.42, 0.56, 0.03), 2123);
        CaptionCenter(in f, "АД ПУСТ — ВСЕ БЕСЫ ЗДЕСЬ", capY, Window(p, 0.70, 0.88, 0.03), 2125,
            Window(p, 0.80, 0.88, 0.03));

        // Финал: кадр сужается до зеркала, в нём остаётся один герой.
        if (final > 0.02)
        {
            DrawStanding(f.Cx, f.Rows * 0.58, 8, 0.70 * final);
            for (int s = 0; s < 30; s++)
            {
                double a = s / 30.0 * Math.Tau;
                PutAt(f.Cx + Math.Cos(a) * f.Cols * 0.07, f.Rows * 0.44 + Math.Sin(a) * f.Rows * 0.15,
                    '.', 0.30 * final);
            }
        }
        VignetteToCenter(0.92 * final);
        GlowPass(2.4, 0.55);
        Grade(in f, 0.55, 0.09, 0.10);
    }

    // =====================================================================
    //  Дельнадрис – пока · гибель древа мира (38 с)
    //  1) 0–6   силуэт огромного древа на закате
    //  2) 6–13  снизу по стволу поднимается пламя
    //  3) 13–20 крона вспыхивает, листья и искры летят вверх
    //  4) 20–27 у фьорда лодка, компас крутится
    //  5) 27–33 девушка уходит в огонь, герой остаётся
    //  6) 33–38 туман, закат, на пепле «ПОКА»
    //  Палитра: #0B1410 · #2E5339 · #7FB069 · #C9A227 · #E6D5B8
    // =====================================================================

    private void SceneDelnadrisBye(in Frame f)
    {
        ClearGrid();
        double t = f.T;
        const double P = 38.0;
        double p = Cycle(t, P);
        int waterY = (int)(f.Rows * 0.74);
        if (waterY < 12) waterY = 12;
        if (waterY > f.Rows - 5) waterY = f.Rows - 5;
        double burn = Slew(p, 0.16, 0.30) * (1 - Slew(p, 0.82, 0.94));
        double thin = Slew(p, 0.34, 0.74);
        double boat = Window(p, 0.52, 0.82, 0.06);
        double farewell = Window(p, 0.70, 0.92, 0.05);
        double final = Slew(p, 0.86, 1.0);
        double tx = f.Cols * 0.58;
        double treeBase = waterY - 2;
        double treeH = f.Rows * 0.52;

        // L0 — закат над лесом: золотая полоса у горизонта, зелень вверху.
        for (int r = 0; r < waterY; r++)
        {
            double q = r / (double)waterY;
            for (int c = 0; c < f.Cols; c++)
            {
                double n = Noise(c * 0.07 + t * 0.007, r * 0.10, 2201);
                double band = Math.Exp(-Math.Pow((r - waterY * 0.80) / Math.Max(2.0, waterY * 0.18), 2));
                double lv = 0.06 + 0.10 * q + 0.09 * n + 0.20 * band * (0.6 + 0.4 * n);
                Put(c, r, n > 0.64 ? ':' : '.', lv);
            }
        }
        // Луна над закатом.
        double moonX = f.Cols * 0.82, moonY = f.Rows * 0.13;
        double moonR = Math.Max(2.5, f.Rows * 0.075);
        for (int r = 0; r < f.Rows * 0.4; r++)
        {
            double py = (r + 0.5 - moonY) * 1.8;
            for (int c = (int)(moonX - moonR * 1.6); c <= (int)(moonX + moonR * 1.6); c++)
            {
                if ((uint)c >= (uint)f.Cols) continue;
                double px = c + 0.5 - moonX;
                double d1 = Math.Sqrt(px * px + py * py);
                double d2 = Math.Sqrt((px - moonR * 0.55) * (px - moonR * 0.55) + py * py);
                if (d1 > moonR || d2 < moonR * 0.92) continue;
                Put(c, r, d1 > moonR - 0.8 ? '#' : '.', 0.55 + 0.35 * (1 - d1 / moonR));
            }
        }
        // Дальний лес у горизонта.
        for (int i = 0; i < 26; i++)
        {
            double x = Hash01(i, 1, 2203) * f.Cols;
            double h = 1.5 + Hash01(i, 2, 2205) * 4;
            for (double y = 0; y < h; y += 1.0)
                PutAt(x, treeBase - y, y > h * 0.7 ? '^' : '|',
                    (0.10 + 0.08 * (1 - y / h)) * (1 - 0.3 * burn));
        }

        // L1 — древо: ствол, ветви, крона, которая «дышит» и редеет.
        for (double y = 1; y <= treeH * 0.55; y += 1.0)
        {
            double q = y / (treeH * 0.55);
            int half = (int)(1 + 2.2 * (1 - q));
            for (int d = -half; d <= half; d++)
                PutAt(tx + d * 0.55, treeBase - y, d == 0 ? '|' : ':', 0.28 + 0.16 * (1 - q));
        }
        for (int b = 0; b < 6; b++)
        {
            double by = treeBase - treeH * (0.42 + 0.07 * b);
            double side = b % 2 == 0 ? -1 : 1;
            DottedStroke(tx, by, tx + side * (f.Cols * 0.10 + b), by - f.Rows * 0.06,
                side > 0 ? '/' : '\\', 0.34, 0.9, 2207 + b, false);
        }
        for (int i = 0; i < 220; i++)
        {
            double q = Hash01(i, 3, 2211);
            double yy = treeBase - treeH * (0.42 + 0.58 * q);
            double spread = f.Cols * 0.16 * (1 - q) + 1.0;
            double xx = tx + (Hash01(i, 4, 2213) - 0.5) * 2 * spread;
            double breathe = 0.5 + 0.5 * Math.Sin(t * 0.30 + q * 4.0);
            if (Hash01(i, 5, 2215) < thin * 0.78) continue;
            char g = Hash01(i, 6, 2217) > 0.55 ? '^' : Hash01(i, 7, 2219) > 0.5 ? 'Y' : '|';
            PutAt(xx, yy, g, (0.18 + 0.28 * q) * (0.6 + 0.4 * breathe) * (0.55 + 0.45 * burn));
        }

        // L3 — огонь по стволу, вспыхивающая крона, искры и пепел.
        if (burn > 0.02)
        {
            DrawFlame(tx, treeBase, treeH * 0.55 * (0.35 + 0.65 * burn), t, 2221, 1.05 * burn);
            for (int i = 0; i < 26; i++)
            {
                double q = Hash01(i, 8, 2223);
                double yy = treeBase - treeH * (0.42 + 0.58 * q);
                double spread = f.Cols * 0.14 * (1 - q) + 1.0;
                double xx = tx + (Hash01(i, 9, 2225) - 0.5) * 2 * spread;
                double fl = Math.Sin(t * 2.6 + i) * 0.5 + 0.5;
                PutAt(xx, yy, fl > 0.55 ? '*' : '^', burn * (0.42 + 0.35 * fl));
            }
            DrawFlame(tx - f.Cols * 0.03, treeBase - treeH * 0.46, treeH * 0.34, t, 2223, burn * 0.70);
            DrawFlame(tx + f.Cols * 0.02, treeBase - treeH * 0.60, treeH * 0.26, t, 2225, burn * 0.55);
            for (int i = 0; i < 44; i++)
            {
                double sp = 0.5 + 1.2 * Hash01(i, 10, 2227);
                double y = treeBase - ((Hash01(i, 11, 2229) * treeH + t * sp) % treeH);
                double x = tx + (Hash01(i, 12, 2231) - 0.5) * f.Cols * 0.32 + Math.Sin(t * 0.6 + i) * 1.6;
                PutAt(x, y, i % 3 == 0 ? '*' : '.', burn * (0.35 + 0.35 * Hash01(i, 13, 2233)));
            }
        }
        // L3 — пепел оседает на воду даже после пожара.
        for (int i = 0; i < 30; i++)
        {
            double x = Hash01(i, 14, 2235) * f.Cols + Math.Sin(t * 0.4 + i) * 1.2;
            double y = ((Hash01(i, 15, 2237) * f.Rows + t * 0.25) % f.Rows + f.Rows) % f.Rows;
            PutAt(x, y, i % 4 == 0 ? '\'' : '.', (0.10 + 0.12 * Hash01(i, 16, 2239)) * (0.4 + thin));
        }

        // L1 — вода, отражение огня.
        for (int r = waterY; r < f.Rows; r++)
        {
            double d = (r - waterY) / (double)Math.Max(1, f.Rows - waterY);
            for (int c = 0; c < f.Cols; c++)
            {
                double ripple = Math.Sin(c * 0.12 + t * 0.08 + d * 3.0) * Math.Sin(c * 0.05 - t * 0.04);
                double fireRef = burn * 0.30 * Math.Exp(-Math.Pow((c - tx) / (f.Cols * 0.10), 2)) * (1 - d);
                double lv = 0.05 + 0.06 * (1 - d) + 0.08 * ripple + fireRef;
                Put(c, r, ripple > 0.55 ? '~' : ripple > 0.15 ? '-' : '.', lv);
            }
        }
        // L2 — лодка у фьорда, над ней компас.
        if (boat > 0.02)
        {
            double bx = f.Cols * (0.20 + 0.03 * Math.Sin(t * 0.2));
            double by = waterY + f.Rows * 0.10;
            for (int k = -3; k <= 3; k++) PutAt(bx + k, by, k == 0 ? 'o' : '_', 0.50 * boat);
            PutAt(bx - 3, by - 1, '\\', 0.55 * boat);
            PutAt(bx + 3, by - 1, '/', 0.55 * boat);
            for (double y = 1; y <= 4; y += 1.0) PutAt(bx, by - y, '|', 0.44 * boat);
            PutAt(bx - 2, by - 4, '/', 0.38 * boat);
            PutAt(bx + 2, by - 4, '\\', 0.38 * boat);
            DottedStroke(bx + 1, by - 2, bx + 6, by + 1, '/', 0.34 * boat, 0.9, 2241, false);
            double cpx = bx, cpy = by - 8;
            for (int s = 0; s < 36; s++)
            {
                double a = s / 36.0 * Math.Tau;
                PutAt(cpx + Math.Cos(a) * 3.2, cpy + Math.Sin(a) * 1.6,
                    s % 9 == 0 ? '+' : '.', 0.36 * boat);
            }
            double na = t * 0.8;
            DottedStroke(cpx, cpy, cpx + Math.Cos(na) * 2.8, cpy + Math.Sin(na) * 1.4,
                '-', 0.52 * boat, 0.9, 2243, false);
            PutAt(cpx + Math.Cos(na) * 2.8, cpy + Math.Sin(na) * 1.4, 'o', 0.70 * boat);
        }

        // L2 — прощание: девушка уходит в огонь, герой остаётся на берегу.
        if (farewell > 0.02)
        {
            double q = Clamp01((p - 0.66) / 0.22);
            double gx = f.Cols * (0.86 - 0.26 * q);
            double disappeared = Slew(p, 0.84, 0.90);
            double ga = farewell * (1 - disappeared);
            if (ga > 0.02)
            {
                double gy = treeBase + 1;
                PutAt(gx, gy - 7, 'o', 0.70 * ga);
                PutAt(gx - 1, gy - 8, '^', 0.45 * ga);
                PutAt(gx + 1, gy - 8, '^', 0.45 * ga);
                for (int r = -6; r <= 0; r++)
                {
                    int half = (int)(0.6 + 1.8 * ((r + 6) / 6.0));
                    for (int d = -half; d <= half; d++)
                        PutAt(gx + d * 0.7, gy + r, Math.Abs(d) == half ? ')' : '|', 0.42 * ga);
                }
            }
            double hx = f.Cols * 0.90;
            DrawStanding(hx, waterY + f.Rows * 0.12, 8, 0.42 * (1 - 0.25 * final));
        }
        // L0 — туман поднимается к финалу.
        if (final > 0.02)
        {
            for (int i = 0; i < 40; i++)
            {
                double x = Hash01(i, 17, 2245) * f.Cols + Math.Sin(t * 0.15 + i) * 3.0;
                double y = waterY - f.Rows * 0.12 + Hash01(i, 18, 2247) * f.Rows * 0.20;
                PutAt(x, y, i % 3 == 0 ? ':' : '.', 0.10 * final + 0.05);
            }
        }

        // L4 — титры: Тельдрассил горит → ишну-ала → Дельнадрис, пока.
        double capY = f.Rows * 0.895;
        CaptionCenter(in f, "ТЕЛЬДРАССИЛ ГОРИТ", capY, Window(p, 0.10, 0.24, 0.03), 2251,
            Window(p, 0.20, 0.24, 0.02));
        CaptionCenter(in f, "ИШНУ-АЛА", capY, Window(p, 0.44, 0.58, 0.03), 2253);
        CaptionCenter(in f, "ДЕЛЬНАДРИС — ПОКА", capY, Window(p, 0.86, 0.99, 0.04), 2255,
            0, Slew(p, 0.86, 0.94));

        GlowPass(2.4, 0.50);
        Grade(in f, 0.55, 0.06, 0.09);
    }

    // =====================================================================
    //  Танцуй, полумесяц · ведьмин вальс (36 с)
    //  1) 0–6   чёрное небо, проступает полумесяц
    //  2) 6–12  внизу раскрываются тюльпаны
    //  3) 12–19 Селена спускается на шабаш и начинает танец
    //  4) 19–26 круг ведьм, костёр, искры; кольцо пульсирует
    //  5) 26–32 лунная пыль сыплется на танцующих
    //  6) 32–36 рассвет, фигуры замирают, полумесяц бледнеет
    //  Палитра: #0D0A1A · #6A4C93 · #F72585 · #FFD6E0 · #B8C0FF
    // =====================================================================

    private void SceneDanceCrescent(in Frame f)
    {
        ClearGrid();
        double t = f.T;
        const double P = 36.0;
        double p = Cycle(t, P);
        int groundY = (int)(f.Rows * 0.78);
        if (groundY < 12) groundY = 12;
        if (groundY > f.Rows - 3) groundY = f.Rows - 3;
        double dawn = Slew(p, 0.82, 0.98);
        double crescentA = Slew(p, 0.0, 0.10) * (1 - dawn);
        double tulips = Slew(p, 0.14, 0.32);
        double selena = Slew(p, 0.24, 0.36) * (1 - Slew(p, 0.74, 0.88));
        double circle = Window(p, 0.44, 0.72, 0.06);
        double dust = Window(p, 0.60, 0.86, 0.05);
        double slow = 1 - 0.75 * dawn;

        // L0 — звёздный бархат ночи, к рассвету теплеет.
        for (int r = 0; r < f.Rows; r++)
        {
            double q = r / (double)Math.Max(1, f.Rows - 1);
            for (int c = 0; c < f.Cols; c++)
            {
                double n = Noise(c * 0.08 + t * 0.008, r * 0.11, 2301);
                double center = Math.Exp(-Math.Pow((c - f.Cx) / (f.Cols * 0.5), 2));
                double warm = dawn * 0.16 * Math.Exp(-Math.Pow((r - groundY) / (f.Rows * 0.4), 2));
                double lv = 0.05 + 0.10 * n + 0.05 * center + warm * (1 - q * 0.4);
                Put(c, r, n > 0.64 ? ':' : '.', lv);
            }
        }
        for (int i = 0; i < 80; i++)
        {
            int c = Hash(i, 1, 2303) % f.Cols;
            int r = Hash(i, 2, 2305) % Math.Max(1, groundY);
            double tw = 0.5 + 0.5 * Math.Sin(t * (0.3 + Hash01(i, 3, 2307)) + i);
            if (tw < 0.30) continue;
            Put(c, r, Hash(i, 4, 2309) % 8 == 0 ? '+' : '.', (0.20 + 0.50 * tw) * (1 - 0.6 * dawn));
        }
        // L2 — полумесяц: диск минус смещённый диск, танцует.
        if (crescentA > 0.02)
        {
            double cx = f.Cx + Math.Sin(t * 0.07) * f.Cols * 0.06;
            double cy = f.Rows * 0.20 + Math.Cos(t * 0.05) * f.Rows * 0.03;
            double mr = Math.Max(4.0, f.Rows * 0.22);
            double offA = t * 0.20 + 0.7;
            double ox = Math.Cos(offA) * mr * 0.52;
            double oy = Math.Sin(offA) * mr * 0.52;
            for (int r = 0; r < f.Rows * 0.5; r++)
            {
                double py = (r + 0.5 - cy) * 1.8;
                for (int c = (int)(cx - mr * 1.2); c <= (int)(cx + mr * 1.2); c++)
                {
                    if ((uint)c >= (uint)f.Cols) continue;
                    double px = c + 0.5 - cx;
                    double d1 = Math.Sqrt(px * px + py * py);
                    double d2 = Math.Sqrt((px - ox) * (px - ox) + (py - oy) * (py - oy));
                    if (d1 > mr || d2 < mr * 0.96) continue;
                    double ang = Math.Atan2(py, px);
                    double tex = 0.5 + 0.5 * Math.Sin(ang * 20 + t * 0.3);
                    double lv = (0.62 + 0.30 * tex + 0.10 * (1 - d1 / mr)) * crescentA;
                    Put(c, r, d1 > mr - 1.0 ? '#' : lv > 0.70 ? '*' : '.', lv);
                }
            }
        }
        // L1 — поле тюльпанов: раскрываются волной.
        for (int i = 0; i < 26; i++)
        {
            double x = f.Cols * (0.02 + 0.038 * i);
            double delay = Hash01(i, 5, 2311) * 0.5;
            double open = Clamp01((tulips * 1.5 - delay));
            double h = f.Rows * (0.07 + 0.05 * Hash01(i, 6, 2313));
            double sway = Math.Sin(t * 0.4 * slow + i * 0.9) * 0.4;
            DrawTulip(x + sway, groundY, h, open, (0.35 + 0.45 * tulips) * (0.75 + 0.25 * open));
        }
        // L1 — земля под полем.
        for (int r = groundY; r < f.Rows; r++)
        {
            for (int c = 0; c < f.Cols; c++)
            {
                double n = Noise(c * 0.2, r * 0.3, 2315);
                Put(c, r, n > 0.62 ? ',' : '.', 0.05 + 0.08 * n + 0.06 * dawn);
            }
        }
        // L2 — костёр шабаша.
        if (circle > 0.02)
        {
            DrawFlame(f.Cx, groundY, f.Rows * 0.16, t, 2317, 0.85 * circle);
            // круг ведьм: силуэты по эллипсу
            double rr = 0.42 + 0.04 * Math.Sin(t * 0.6);
            for (int k = 0; k < 9; k++)
            {
                double a = k / 9.0 * Math.Tau + t * 0.05;
                double wx = f.Cx + Math.Cos(a) * f.Cols * rr;
                double wy = groundY - 1 + Math.Sin(a) * f.Rows * 0.10;
                if (wy < groundY - f.Rows * 0.20) continue;
                double spin = Math.Sin(t * 0.9 + k * 1.3) * 0.5;
                PutAt(wx + spin, wy - 5, 'o', 0.55 * circle);
                PutAt(wx - 0.8 + spin, wy - 6, '^', 0.35 * circle);
                PutAt(wx + 0.8 + spin, wy - 6, '^', 0.35 * circle);
                for (int r = -4; r <= 0; r++)
                {
                    int half = (int)(0.5 + 1.4 * ((r + 4) / 4.0));
                    for (int d = -half; d <= half; d++)
                        PutAt(wx + spin + d * 0.7, wy + r, Math.Abs(d) == half ? ')' : '|', 0.34 * circle);
                }
            }
            // пульсирующее кольцо печати
            for (int s = 0; s < 90; s++)
            {
                double a = s / 90.0 * Math.Tau;
                PutAt(f.Cx + Math.Cos(a) * f.Cols * (rr + 0.04),
                    groundY + Math.Sin(a) * f.Rows * 0.05 - f.Rows * 0.01,
                    s % 5 == 0 ? '*' : '.', circle * (0.22 + 0.18 * Math.Sin(a * 3 + t)));
            }
        }
        // L2 — Селена: платье, диадема, танец.
        if (selena > 0.02)
        {
            double sx = f.Cx + Math.Sin(t * 0.5) * f.Cols * 0.14;
            double sy = groundY + Math.Sin(t * 0.9) * 1.2;
            double spin = Math.Cos(t * 0.9);
            PutAt(sx, sy - 11, 'o', 0.85 * selena);
            PutAt(sx - 1, sy - 12, '(', 0.55 * selena);
            PutAt(sx + 1, sy - 12, ')', 0.55 * selena);
            for (int r = -9; r <= 0; r++)
            {
                int half = r > -4 ? 1 : (int)(1.0 + (-4 - r) * 1.2);
                for (int d = -half; d <= half; d++)
                {
                    bool edge = Math.Abs(d) == half;
                    PutAt(sx + d * 0.8 + spin * (r + 9) * 0.12, sy + r,
                        edge ? (d < 0 ? '/' : '\\') : ':', 0.55 * selena);
                }
            }
            // руки в танце
            DottedStroke(sx - 1, sy - 8, sx - 4 + spin * 2, sy - 10, '\\', 0.6 * selena, 0.9, 2319, false);
            DottedStroke(sx + 1, sy - 8, sx + 4 + spin * 2, sy - 9, '/', 0.6 * selena, 0.9, 2321, false);
        }
        // L3 — лунная пыль.
        if (dust > 0.02)
        {
            for (int i = 0; i < 56; i++)
            {
                double sp = 0.25 + 0.55 * Hash01(i, 7, 2323);
                double y = ((Hash01(i, 8, 2325) * groundY + t * sp * slow) % groundY + groundY) % groundY;
                double x = Hash01(i, 9, 2327) * f.Cols + Math.Sin(t * 0.3 + i) * 2.0;
                PutAt(x, y, Hash01(i, 10, 2329) > 0.7 ? '*' : '.',
                    dust * (0.22 + 0.25 * Hash01(i, 11, 2331)));
            }
        }

        // L4 — титры: танцуй → моя Селена → без остановки.
        double capY = f.Rows * 0.90;
        CaptionCenter(in f, "ТАНЦУЙ, ПОЛУМЕСЯЦ", capY, Window(p, 0.14, 0.28, 0.03), 2333);
        CaptionCenter(in f, "МОЯ СЕЛЕНА", capY, Window(p, 0.42, 0.56, 0.03), 2335);
        CaptionCenter(in f, "ЛУННАЯ ПЫЛЬ", capY, Window(p, 0.66, 0.80, 0.03), 2337);
        CaptionCenter(in f, "ТАНЦУЙ БЕЗ ОСТАНОВКИ", capY, Window(p, 0.88, 0.99, 0.03), 2339,
            0, Slew(p, 0.88, 0.94));

        GlowPass(2.6, 0.55);
        Grade(in f, 0.52, 0.06, 0.08);
    }

    // =====================================================================
    //  Молот ведьм · инквизиция как любовь (34 с)
    //  1) 0–5   болото, туман, камыш, одинокая фигура
    //  2) 5–12  в центре проявляется юная ведьма, вокруг огоньки
    //  3) 12–19 в кадр влетают страницы трактата, «MALLEUS»
    //  4) 19–26 молот опускается и замирает над головой
    //  5) 26–31 удар, вспышка, ведьма рассыпается искрами
    //  6) 31–34 пепел на воде, туман, «DEUS VULT»
    //  Палитра: #120D08 · #5C1A1B · #A63A50 · #D9B08C · #E8E1D5
    // =====================================================================

    private void SceneWitchHammer(in Frame f)
    {
        ClearGrid();
        double t = f.T;
        const double P = 34.0;
        double p = Cycle(t, P);
        int waterY = (int)(f.Rows * 0.74);
        if (waterY < 12) waterY = 12;
        if (waterY > f.Rows - 3) waterY = f.Rows - 3;
        double witch = Slew(p, 0.12, 0.24) * (1 - Slew(p, 0.80, 0.88));
        double pages = Window(p, 0.30, 0.68, 0.06);
        double hammer = Slew(p, 0.50, 0.76);
        double flash = Window(p, 0.785, 0.825, 0.008);
        double after = Slew(p, 0.82, 1.0);
        double candles = Slew(p, 0.26, 0.36);
        double cx = f.Cx;

        // L0 — ночь над болотом: туман, багровое свечение у воды.
        for (int r = 0; r < f.Rows; r++)
        {
            for (int c = 0; c < f.Cols; c++)
            {
                double n = Noise(c * 0.08 + t * 0.01, r * 0.12, 2401);
                double fog = Noise(c * 0.04 + t * 0.03, r * 0.07 - t * 0.01, 2403);
                double gdx = c + 0.5 - cx;
                double gdy = (r + 0.5 - (waterY - f.Rows * 0.10)) * 1.6;
                double glow = 0.24 * Math.Exp(-Math.Sqrt(gdx * gdx + gdy * gdy) / Math.Max(4.0, f.Rows * 0.22));
                double lv = 0.05 + 0.10 * n + 0.10 * fog * fog + glow * (0.7 + 0.3 * pages);
                Put(c, r, fog > 0.62 ? ':' : '.', lv);
            }
        }
        // L1 — вода и камыш по краям.
        for (int r = waterY; r < f.Rows; r++)
        {
            double d = (r - waterY) / (double)Math.Max(1, f.Rows - waterY);
            for (int c = 0; c < f.Cols; c++)
            {
                double ripple = Math.Sin(c * 0.14 + t * 0.10 + d * 3.0) * Math.Sin(c * 0.06 - t * 0.05);
                double lv = 0.05 + 0.05 * (1 - d) + 0.07 * ripple + 0.10 * after * (1 - d);
                Put(c, r, ripple > 0.5 ? '~' : ripple > 0.1 ? '-' : '.', lv);
            }
        }
        for (int i = 0; i < 22; i++)
        {
            double x = i < 11 ? f.Cols * (0.02 + 0.055 * i) : f.Cols * (0.55 + 0.045 * (i - 11));
            double h = 3 + Hash01(i, 1, 2405) * 7;
            double sway = Math.Sin(t * 0.4 + i) * 0.5;
            for (double y = 0; y < h; y += 1.0)
                PutAt(x + sway * (y / h), waterY - y, y > h * 0.7 ? '\'' : '|', 0.20 + 0.10 * (1 - y / h));
        }
        // Свечи на кольях: инквизиция приносит свет в болото.
        if (candles > 0.02)
        {
            DrawCandle(f.Cols * 0.14, waterY - 3, 3, t, 0.85 * candles);
            DrawCandle(f.Cols * 0.20, waterY - 2, 2, t, 0.70 * candles);
            DrawCandle(f.Cols * 0.86, waterY - 3, 3, t, 0.85 * candles);
            DrawCandle(f.Cols * 0.80, waterY - 2, 2, t, 0.70 * candles);
        }
        // L2 — одинокая фигура инквизитора на берегу, пока не явилась ведьма.
        double loner = 1 - Slew(p, 0.13, 0.22);
        if (loner > 0.02)
        {
            double lx = f.Cols * 0.30;
            DrawStanding(lx, waterY - 1, 9, 0.55 * loner);
            DottedStroke(lx + 2, waterY - 6, lx + 5, waterY - 3, '|', 0.38 * loner, 0.9, 2411, false);
            PutAt(lx + 5, waterY - 3, '*', 0.55 * loner);
        }
        // L2 — юная ведьма в центре: волосы, платье, огоньки.
        if (witch > 0.02)
        {
            double sway = Math.Sin(t * 0.7) * 0.6;
            double wy = waterY;
            PutAt(cx + sway, wy - 13, 'o', 0.90 * witch);
            PutAt(cx - 1 + sway, wy - 14, ')', 0.55 * witch);
            PutAt(cx + 1 + sway, wy - 14, '(', 0.55 * witch);
            PutAt(cx - 2 + sway, wy - 13, ')', 0.42 * witch);
            PutAt(cx + 2 + sway, wy - 13, '(', 0.42 * witch);
            for (int r = -12; r <= 0; r++)
            {
                double q = (r + 12) / 12.0;
                int half = (int)(1 + 2.6 * q);
                for (int d = -half; d <= half; d++)
                {
                    bool edge = Math.Abs(d) == half;
                    PutAt(cx + sway + d * 0.8, wy + r, edge ? (d < 0 ? '/' : '\\') : ':',
                        witch * (0.32 + 0.24 * (1 - q)));
                }
            }
            DottedStroke(cx - 2.5 + sway, wy - 10, cx - 5.5 + sway, wy - 7, '\\', 0.55 * witch, 0.9, 2407, false);
            DottedStroke(cx + 2.5 + sway, wy - 10, cx + 5.5 + sway, wy - 7, '/', 0.55 * witch, 0.9, 2409, false);
            for (int i = 0; i < 18; i++)
            {
                double a = t * 0.9 + i * 0.8;
                double rr = 2.2 + (i % 5) * 1.1;
                PutAt(cx + Math.Cos(a) * rr, wy - 6 + Math.Sin(a) * rr * 0.55,
                    i % 4 == 0 ? '*' : 'o', witch * (0.35 + 0.30 * Math.Sin(t * 2 + i)));
            }
        }
        // L3 — страницы трактата влетают и кружатся.
        if (pages > 0.02)
        {
            for (int i = 0; i < 9; i++)
            {
                double ph = i / 9.0;
                double a = t * (0.5 + 0.2 * ph) + i * 1.7;
                double rr = f.Cols * (0.10 + 0.28 * ph);
                double px = cx + Math.Cos(a) * rr;
                double py = f.Rows * (0.16 + 0.22 * ph) + Math.Sin(a * 1.7) * f.Rows * 0.08;
                double lv = pages * (0.40 + 0.15 * ph);
                PutAt(px - 1, py, '[', lv);
                PutAt(px + 1, py, ']', lv);
                PutAt(px, py + 0.6, '=', lv * 0.7);
                PutAt(px - 0.6, py - 0.6, '.', lv * 0.5);
                PutAt(px + 0.6, py - 0.6, '.', lv * 0.5);
            }
        }
        // L2 — молот: опускается сверху и замирает над головой.
        double hammerBottom = -3 + (waterY - 15 + 3) * hammer;
        if (hammer > 0.01)
        {
            double shake = hammer > 0.94 ? Math.Sin(t * 22) * 0.35 : 0;
            // длинный черен до верхнего края кадра
            for (double y = 1; y <= hammerBottom - 2; y += 1.0) PutAt(cx + shake, y, '|', 0.40);
            PutAt(cx + shake, hammerBottom - 3, '+', 0.75);
            for (int dy = -1; dy <= 1; dy++)
            {
                for (int dx = -5; dx <= 5; dx++)
                {
                    bool edge = Math.Abs(dx) == 5 || dy != 0;
                    PutAt(cx + dx + shake, hammerBottom + dy, edge ? '#' : '*',
                        0.78 + 0.15 * (1 - Math.Abs(dy) * 0.4));
                }
            }
            PutAt(cx + shake, hammerBottom, '@', 0.95);
        }
        // Вспышка удара.
        FlashScreen(flash, 2411);
        // L3 — ведьма рассыпается искрами, пепел ложится на воду.
        if (after > 0.02)
        {
            for (int i = 0; i < 48; i++)
            {
                double sp = 0.4 + 1.4 * Hash01(i, 2, 2413);
                double x = cx + (Hash01(i, 3, 2415) - 0.5) * f.Cols * 0.30;
                double y = ((waterY - 10 - Hash01(i, 4, 2417) * 4 + t * sp) % f.Rows + f.Rows) % f.Rows;
                PutAt(x + Math.Sin(t * 0.8 + i) * 1.4, y, i % 3 == 0 ? '*' : '.',
                    after * (0.35 + 0.35 * Hash01(i, 5, 2419)));
            }
            for (int i = 0; i < 24; i++)
            {
                double x = Hash01(i, 6, 2421) * f.Cols;
                double y = waterY + Hash01(i, 7, 2423) * (f.Rows - waterY);
                PutAt(x, y, Hash01(i, 8, 2425) > 0.6 ? ':' : '.', 0.22 * after + 0.05);
            }
        }

        // L4 — титры: одна в болоте → трактат → deus vult.
        double capY = f.Rows * 0.895;
        CaptionCenter(in f, "ОДНА В СВОЁМ БОЛОТЕ", capY, Window(p, 0.10, 0.24, 0.03), 2431);
        CaptionCenter(in f, "MALLEUS MALEFICARUM", capY, Window(p, 0.36, 0.50, 0.03), 2433);
        CaptionCenter(in f, "DEUS VULT", capY, Window(p, 0.86, 0.99, 0.04), 2435,
            0, Slew(p, 0.86, 0.93));

        GlowPass(2.6, 0.60);
        Grade(in f, 0.55, 0.09, 0.10);
    }

    // =====================================================================
    //  Valkyrie · перемирие на поле ромашек (36 с)
    //  1) 0–6   выжженное поле, воткнутые мечи, вороны
    //  2) 6–13  воины складывают оружие, щиты падают
    //  3) 13–20 с неба по спирали опускается валькирия
    //  4) 20–27 крылья закрывают кадр, латы трескаются
    //  5) 27–32 на месте крови прорастают ромашки
    //  6) 32–36 поле ромашек, мечи как стебли, «ПЕРЕМИРИЕ»
    //  Палитра: #0B0B0B · #7F1D1D · #C0C0C0 · #D4AF37 · #F5F5F5
    // =====================================================================

    private void SceneValkyrie(in Frame f)
    {
        ClearGrid();
        double t = f.T;
        const double P = 36.0;
        double p = Cycle(t, P);
        int horizon = (int)(f.Rows * 0.78);
        if (horizon < 12) horizon = 12;
        if (horizon > f.Rows - 2) horizon = f.Rows - 2;
        double desc = Slew(p, 0.36, 0.58);
        double wings = Slew(p, 0.56, 0.72) * (1 - Slew(p, 0.82, 0.95));
        double daisies = Slew(p, 0.74, 0.90);
        double field = Slew(p, 0.88, 1.0);
        double weapons = 1 - Slew(p, 0.18, 0.42);
        double cx = f.Cx;

        // L0 — багровое небо, гарь, у горизонта холодный свет.
        for (int r = 0; r < f.Rows; r++)
        {
            double q = r / (double)Math.Max(1, f.Rows - 1);
            for (int c = 0; c < f.Cols; c++)
            {
                double n = Noise(c * 0.07 + t * 0.01, r * 0.10, 2501);
                double smoke = Noise(c * 0.035 + t * 0.02, r * 0.06, 2503);
                double cold = Math.Exp(-Math.Pow((r - horizon * 0.92) / (f.Rows * 0.14), 2));
                double lv = 0.04 + 0.09 * n + 0.08 * smoke * smoke + 0.18 * cold * (0.5 + 0.5 * field);
                lv += 0.08 * q * (1 - q) * 2 * (0.6 + 0.4 * wings);
                Put(c, r, smoke > 0.62 ? ':' : '.', lv);
            }
        }
        // Вороны над полем.
        for (int i = 0; i < 10; i++)
        {
            double x = ((Hash01(i, 1, 2505) * (f.Cols + 20) + t * (0.5 + 0.5 * Hash01(i, 2, 2507)))
                % (f.Cols + 20)) - 10;
            double y = f.Rows * (0.10 + 0.30 * Hash01(i, 3, 2509)) + Math.Sin(t * 0.4 + i) * 1.5;
            double flap = 0.5 + 0.5 * Math.Sin(t * 1.8 + i);
            DrawBird(x, y, 1.0 + 0.8 * Hash01(i, 4, 2511), flap, 0.35 * weapons + 0.12);
        }
        // L1 — земля, мечи, разбитые щиты, знамя.
        for (int r = horizon; r < f.Rows; r++)
        {
            double d = (r - horizon) / (double)Math.Max(1, f.Rows - horizon);
            for (int c = 0; c < f.Cols; c++)
            {
                double n = Noise(c * 0.14, r * 0.22, 2513);
                Put(c, r, n > 0.6 ? ':' : '.', 0.05 + 0.09 * n + 0.03 * (1 - d) + 0.05 * field);
            }
        }
        for (int i = 0; i < 14; i++)
        {
            double x = f.Cols * (0.03 + 0.069 * i);
            double baseY = horizon + f.Rows * 0.04 + Hash01(i, 5, 2515) * f.Rows * 0.14;
            double lean = Math.Sin(t * 0.2 + i) * 0.2;
            double blade = weapons > 0.5 ? 4 + Hash01(i, 6, 2517) * 3 : 1;
            char tip = weapons > 0.5 ? 'T' : '+';
            PutAt(x + lean, baseY - blade - 1, tip, 0.55);
            for (double y = 1; y <= blade; y += 1.0) PutAt(x + lean + y * 0.04, baseY - y, '|', 0.45);
        }
        // Падающие щиты и оружие — фаза 2.
        if (weapons < 0.99 && weapons > 0.05)
        {
            for (int i = 0; i < 8; i++)
            {
                double fall = Frac(t * 0.5 + i * 0.37);
                double x = f.Cols * (0.08 + 0.11 * i);
                double y = horizon - f.Rows * 0.20 * (1 - fall);
                double a = 0.35 + 0.35 * Math.Sin(t * 1.4 + i);
                PutAt(x, y, 'O', 0.45 * a);
                PutAt(x - 1, y, '_', 0.40 * a);
                PutAt(x + 1, y, '_', 0.40 * a);
            }
        }
        // Валькирия опускается по спирали, крылья раскрываются шире.
        if (desc > 0.02)
        {
            double vy = f.Rows * (0.10 + 0.40 * desc);
            double vx = cx + Math.Sin(desc * 9.0) * f.Cols * 0.16;
            double wingSpan = (2.5 + f.Cols * 0.17) * (0.55 + 0.45 * desc);
            double flap = 0.5 + 0.5 * Math.Sin(t * 1.2);
            // свет вокруг спускающейся фигуры
            for (int s = 0; s < 40; s++)
            {
                double a = s / 40.0 * Math.Tau;
                PutAt(vx + Math.Cos(a) * (5.5 + 2.0 * desc),
                    vy - 3 + Math.Sin(a) * (5.5 + 2.0 * desc) * 0.8, '.', 0.22 * desc);
            }
            for (int side = -1; side <= 1; side += 2)
            {
                for (double q = 0.08; q <= 1.0; q += 0.08)
                {
                    double x = vx + side * wingSpan * q;
                    double arch = Math.Sin(q * Math.PI) * (1.2 + 4.0 * flap);
                    double y = vy - 1.5 - arch;
                    char g = q > 0.88 ? '.' : q > 0.62 ? 'v' : q > 0.32 ? '^' : '-';
                    PutAt(x, y, g, (0.42 + 0.42 * (1 - q)) * desc);
                    PutAt(x, y + 1.1, q > 0.5 ? '.' : ':', 0.24 * desc * (1 - q));
                }
                for (int k = 0; k < 5; k++)
                {
                    double q = 0.25 + k * 0.16;
                    PutAt(vx + side * wingSpan * q,
                        vy - 0.5 - Math.Sin(q * Math.PI) * (1.2 + 4.0 * flap) * 0.4,
                        '.', 0.20 * desc);
                }
            }
            for (int r = -8; r <= 3; r++)
            {
                double q = (r + 8) / 11.0;
                int half = (int)(1 + 2.3 * q);
                for (int d = -half; d <= half; d++)
                    PutAt(vx + d * 0.6, vy + r, Math.Abs(d) == half ? '|' : ':', 0.46 * desc);
            }
            PutAt(vx, vy - 10, 'o', 0.85 * desc);
            for (int k = -2; k <= 2; k++) PutAt(vx + k, vy - 11, k == 0 ? '^' : '-', 0.60 * desc);
            for (double s = -12; s <= 12; s += 0.8) PutAt(vx + 5 + s * 0.10, vy + s, '|', 0.48 * desc);
            PutAt(vx + 6, vy - 13, '*', 0.95 * desc);
            PutAt(vx + 6, vy - 12, '.', 0.60 * desc);
        }
        // Кульминация: крылья накрывают всё поле, латы трескаются.
        if (wings > 0.02)
        {
            for (int side = -1; side <= 1; side += 2)
            {
                for (int k = 0; k < 16; k++)
                {
                    double q = k / 16.0;
                    double x = cx + side * q * f.Cols * 0.48;
                    double y = f.Rows * 0.34 - q * f.Rows * 0.22 + Math.Sin(t * 0.9 + k * 0.6) * 1.6;
                    char g = q > 0.9 ? '.' : q > 0.7 ? 'v' : q > 0.45 ? '~' : q > 0.2 ? '^' : '-';
                    PutAt(x, y, g, wings * (0.30 + 0.45 * (1 - q)));
                    PutAt(x, y + 1, '.', wings * 0.22 * (1 - q));
                }
            }
            for (int i = 0; i < 10; i++)
            {
                double x = cx + (Hash01(i, 7, 2519) - 0.5) * f.Cols * 0.70;
                double y = horizon + Hash01(i, 8, 2521) * f.Rows * 0.14;
                DottedStroke(x, y, x - 2, y + 2, '/', 0.35 * wings, 0.9, 2523 + i, false);
                DottedStroke(x, y, x + 2, y + 1, '\\', 0.30 * wings, 0.9, 2533 + i, false);
            }
        }
        // Ромашки: там, где была кровь.
        if (daisies > 0.02)
        {
            for (int i = 0; i < 16; i++)
            {
                double x = f.Cols * (0.02 + 0.062 * i) + Math.Sin(t * 0.3 + i) * 0.8;
                double baseY = horizon + f.Rows * 0.08 + Hash01(i, 9, 2543) * f.Rows * 0.10;
                double h = (f.Rows * 0.05 + 1) * daisies * (0.6 + 0.6 * Hash01(i, 10, 2545));
                for (double y = 0; y < h; y += 1.0) PutAt(x, baseY - y, '|', 0.22);
                double fx = x, fy = baseY - h;
                for (int k = 0; k < 6; k++)
                {
                    double a = k / 6.0 * Math.Tau + t * 0.15;
                    PutAt(fx + Math.Cos(a) * 1.1, fy + Math.Sin(a) * 0.7, 'o', 0.55 * daisies);
                }
                PutAt(fx, fy, '*', 0.90 * daisies);
            }
        }
        // Финал: поле ромашек, мечи стали стеблями.
        if (field > 0.02)
        {
            for (int i = 0; i < 30; i++)
            {
                double x = Hash01(i, 11, 2547) * f.Cols + Math.Sin(t * 0.2 + i) * 1.0;
                double baseY = horizon + f.Rows * 0.06 + Hash01(i, 12, 2549) * f.Rows * 0.16;
                double h = 1 + Hash01(i, 13, 2551) * 3;
                for (double y = 0; y < h; y += 1.0) PutAt(x, baseY - y, '|', 0.18 * field);
                PutAt(x, baseY - h, 'o', 0.55 * field);
                PutAt(x, baseY - h - 0.6, '*', 0.70 * field);
            }
        }

        // L4 — титры: сложим оружие → пронзи сердце → перемирие.
        double capY = f.Rows * 0.90;
        CaptionCenter(in f, "МЫ СЛОЖИМ ОРУЖИЕ", capY, Window(p, 0.08, 0.22, 0.03), 2561);
        CaptionCenter(in f, "ПРОНЗИ МОЁ СЕРДЦЕ", capY, Window(p, 0.34, 0.48, 0.03), 2563);
        CaptionCenter(in f, "НА ПОЛЕ РОМАШЕК", capY, Window(p, 0.86, 0.99, 0.04), 2565,
            0, Slew(p, 0.86, 0.92));

        GlowPass(3.0, 0.60);
        Grade(in f, 0.55, 0.09, 0.10);
    }

    // =====================================================================
    //  Мой любимый погребок · консервация памяти (34 с)
    //  1) 0–5   тёмный подвал, качается лампа, полки
    //  2) 5–12  на полках проявляются банки с этикетками
    //  3) 12–19 по полке бежит мышь, в углу — сердце
    //  4) 19–26 из банок лезет грибок, доски трескаются
    //  5) 26–31 в одной банке — атомный гриб, короткая вспышка
    //  6) 31–34 кадр сужается до одной банки с надписью
    //  Палитра: #14100C · #3E2C1C · #6B4F3A · #8C9A6B · #C7B299
    // =====================================================================

    private void SceneFavoriteCellar(in Frame f)
    {
        ClearGrid();
        double t = f.T;
        const double P = 34.0;
        double p = Cycle(t, P);
        int floorY = (int)(f.Rows * 0.84);
        if (floorY < 12) floorY = 12;
        if (floorY > f.Rows - 1) floorY = f.Rows - 1;
        double jarsA = Slew(p, 0.14, 0.42);
        double mouseA = Window(p, 0.36, 0.58, 0.04);
        double mold = Slew(p, 0.56, 0.78);
        double atomJar = Slew(p, 0.76, 0.86);
        double flash = Window(p, 0.80, 0.845, 0.008);
        double final = Slew(p, 0.86, 1.0);
        double lampX = f.Cx + Math.Sin(t * 0.55) * f.Cols * 0.05;
        double lampY = f.Rows * 0.10;

        // L0 — тёплая тьма подвала и качающаяся лампа.
        for (int r = 0; r < f.Rows; r++)
        {
            double d = r / (double)Math.Max(1, f.Rows - 1);
            for (int c = 0; c < f.Cols; c++)
            {
                double n = Noise(c * 0.10 + t * 0.01, r * 0.14, 2601);
                double wdx = c - lampX;
                double wdy = (r - lampY) * 1.6;
                double wash = 0.26 * Math.Exp(-Math.Sqrt(wdx * wdx + wdy * wdy) / Math.Max(4.0, f.Rows * 0.34));
                double lv = 0.05 + 0.08 * n + 0.03 * (1 - d) + wash;
                Put(c, r, n > 0.66 ? ':' : '.', lv);
            }
        }
        // Лампа на шнуре.
        for (double y = 0; y < lampY - 1; y += 1.0) PutAt(lampX, y, '|', 0.28);
        PutAt(lampX, lampY - 1, '+', 0.55);
        PutAt(lampX, lampY, '*', 1.0);
        PutAt(lampX - 1, lampY + 0.5, '.', 0.55);
        PutAt(lampX + 1, lampY + 0.5, '.', 0.55);
        PutAt(lampX, lampY + 1.5, '.', 0.35);
        // Балки и полки.
        for (int c = 0; c < f.Cols; c++) Put(c, (int)(f.Rows * 0.08), '=', 0.26);
        for (int c = 0; c < f.Cols; c += Math.Max(10, f.Cols / 7)) Put(c, (int)(f.Rows * 0.08), '|', 0.24);

        for (int s = 0; s < 3; s++)
        {
            int sy = ShelfY(in f, s);
            int c0 = (int)(f.Cols * 0.06);
            int c1 = (int)(f.Cols * 0.94);
            for (int c = c0; c < c1; c++) Put(c, sy, '=', 0.34);
            // банки ряд за рядом
            int n = 7;
            for (int i = 0; i < n; i++)
            {
                double x = c0 + (c1 - c0) * (i + 0.5) / n;
                double appear = Clamp01(jarsA * 1.8 - 0.55 - (s * 0.20 + i * 0.035));
                if (appear <= 0.02) continue;
                double h = 2.4 + 1.6 * Hash01(i, s, 2603);
                DrawJar(x, sy - 1, h, 0.55 * appear, 0);
                // этикетка с «сроком годности»
                PutAt(x - 0.8, sy - 2.2, ':', 0.35 * appear);
                PutAt(x + 0.8, sy - 2.2, ':', 0.35 * appear);
                if (Hash01(i, s, 2605) > 0.55) PutAt(x, sy - 1.4, '\'', 0.28 * appear);
            }
        }
        // Грибок из банок и трещины в досках.
        if (mold > 0.02)
        {
            for (int s = 0; s < 3; s++)
            {
                int sy = ShelfY(in f, s);
                for (int i = 0; i < 22; i++)
                {
                    if (Hash01(i, s, 2607) > mold) continue;
                    double x = f.Cols * (0.08 + 0.84 * Hash01(i, s + 3, 2609));
                    double y = sy - 1 - Hash01(i, s + 5, 2611) * 3.5;
                    PutAt(x, y, Hash01(i, s + 7, 2613) > 0.5 ? ':' : '%', 0.30 * mold + 0.08);
                }
            }
            for (int i = 0; i < 8; i++)
            {
                double x = f.Cols * (0.10 + 0.12 * i);
                double y = f.Rows * 0.20 + Hash01(i, 1, 2615) * f.Rows * 0.55;
                DottedStroke(x, y, x + 2.5, y + 4.0, '/', 0.30 * mold, 0.9, 2617 + i, false);
            }
        }
        // L2 — мышь на полке и сердце в углу.
        if (mouseA > 0.02)
        {
            int sy = ShelfY(in f, 1);
            double mx = f.Cols * (0.10 + 0.78 * Frac(t * 0.20));
            double wiggle = Math.Sin(t * 6.0) * 0.4;
            PutAt(mx, sy - 1, 'o', 0.75 * mouseA);
            PutAt(mx + 1, sy - 1, '.', 0.55 * mouseA);
            PutAt(mx + 2, sy - 1, '.', 0.40 * mouseA);
            PutAt(mx - 1, sy - 1, '~', 0.50 * mouseA);
            PutAt(mx - 2, sy - 1 - wiggle * 0.4, '.', 0.32 * mouseA);
            // сердце в углу: пульсирует
            double hx = f.Cols * 0.90, hy = ShelfY(in f, 0) - 4;
            double pulse = 0.7 + 0.3 * Math.Sin(t * 1.6);
            PutAt(hx, hy, 'o', 0.70 * mouseA * pulse);
            PutAt(hx - 1, hy - 0.6, '(', 0.55 * mouseA * pulse);
            PutAt(hx + 1, hy - 0.6, ')', 0.55 * mouseA * pulse);
            PutAt(hx, hy + 1, 'v', 0.55 * mouseA * pulse);
            PutAt(hx, hy - 1, ':', 0.42 * mouseA * pulse);
        }
        // L2/L3 — в одной банке атомный гриб.
        if (atomJar > 0.02)
        {
            double ax = f.Cx;
            int sy = ShelfY(in f, 1);
            DrawJar(ax, sy - 1, 4.2, 0.80, atomJar);
            for (int i = 0; i < 16; i++)
            {
                double a = i / 16.0 * Math.Tau + t;
                PutAt(ax + Math.Cos(a) * 2.6, sy - 5 + Math.Sin(a) * 1.5, '.',
                    (0.35 + 0.35 * atomJar) * atomJar);
            }
        }
        // Вспышка «срока годности».
        FlashScreen(flash, 2619);
        // L3 — пыль и зимний свет в трещинах.
        for (int i = 0; i < 26; i++)
        {
            double x = lampX + (Hash01(i, 2, 2621) - 0.5) * f.Cols * 0.30;
            double y = lampY + (Hash01(i, 3, 2623) - 0.5) * f.Rows * 0.22;
            PutAt(x + Math.Sin(t * 0.2 + i) * 0.6, y, '.', (0.16 + 0.18 * Hash01(i, 4, 2625)) * (1 + final));
        }

        // Финал: кадр сужается до одной банки, на этикетке — имя погреба.
        if (final > 0.02)
        {
            double ax = f.Cx;
            int sy = (int)(f.Rows * 0.62);
            DrawJar(ax, sy, 5.0, 0.85 * final + 0.15, 0.2 * final);
            for (int d = -3; d <= 3; d++)
                PutAt(ax + d, sy - 2.5, '=', 0.45 * final);
        }
        VignetteToCenter(0.94 * final);

        // L4 — титры: серотонин → срок годности → мой любимый погребок.
        double capY = f.Rows * 0.90;
        CaptionCenter(in f, "СЕРОТОНИН ПО БАНКАМ", capY, Window(p, 0.12, 0.26, 0.03), 2631);
        CaptionCenter(in f, "У ВСЕГО ЕСТЬ СРОК ГОДНОСТИ", capY, Window(p, 0.42, 0.56, 0.03), 2633,
            Window(p, 0.50, 0.56, 0.02));
        CaptionCenter(in f, "МОЙ ЛЮБИМЫЙ ПОГРЕБОК", f.Rows * 0.80, Window(p, 0.88, 0.99, 0.03), 2635,
            0, Slew(p, 0.88, 0.94));

        GlowPass(3.2, 0.65);
        Grade(in f, 0.55, 0.05, 0.08);
    }
}
