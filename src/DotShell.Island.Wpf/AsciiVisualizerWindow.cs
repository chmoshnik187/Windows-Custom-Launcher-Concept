namespace DotShell.Island.Wpf;

using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using DotShell.Core.Audio;
using DotShell.Core.Media;
using DotShell.Island.Wpf.Controls;

/// <summary>
/// ASCII-визуализатор: отдельное окно с живой сценой из глифов.
///
/// Зачем отдельное окно, а не вкладка острова: сцены живут на сетке 8×12-глифов
/// и раскрываются, только когда глифов много. В пилюле острова их пара десятков —
/// это часы, а не картинка. Здесь сетка ~130×50, поэтому окно 1100×720, а не
/// "ещё одна полоска".
///
/// Почему окно НЕПРОЗРАЧНОЕ. Соблазн сделать AllowsTransparency=true и повесить
/// сцену прямо над рабочим столом велик, но для WPF это layered-окно: композитор
/// начинает обновлять его через CPU, и кадр 1000×600 съедает заметную долю ядра.
/// Непрозрачное окно отдаётся DWM как обычная поверхность и обновляется на GPU.
/// Поэтому AllowsTransparency=false, а "парящее" ощущение даётся тёмной
/// подложкой, тонкой рамкой и самими глифами.
///
/// Кадр. CompositionTarget.Rendering — это синхронизация с композитором, а не
/// таймер: WPF сам зовёт нас перед отрисовкой кадра. Частоту ограничиваем
/// ~60 Гц (на 120-герцовом мониторе иначе жгли бы кадры впустую), и на каждом
/// кадре:
///   1. берём BPM и пульс у <see cref="RhythmClock"/>, полосы — у AudioSpectrum;
///   2. отдаём их в <see cref="AsciiSceneEngine.Render"/> вместе с положением курсора;
///   3. пишем готовый BGRA в один WriteableBitmap через WritePixels.
/// Буфер int[] и WriteableBitmap создаются один раз на размер окна: на кадре нет
/// крупных аллокаций, только сам рендер сцены.
///
/// Медиа-строка в шапке приходит из MediaBridge через <see cref="ShellServices"/> —
/// это тот же SMTC, что показывает остров, так что расхождений нет.
///
/// Клавиши: 1–6 (и дальше, если сцен больше) — выбор, Space/→ — следующая,
/// ← — назад, Esc — закрыть. Двойной клик по шапке разворачивает на рабочую
/// область монитора. Шапку можно таскать.
/// </summary>
public sealed class AsciiVisualizerWindow : Window
{
    // ---------- один тёмный тон на всё окно, как в остальном шелле ----------

    /// <summary>Фон окна: почти чёрный с холодным сдвигом.</summary>
    private static readonly Color Bg = Color.FromRgb(0x0B, 0x0B, 0x0E);

    /// <summary>Подложка шапки и подвала.</summary>
    private static readonly Color Panel = Color.FromRgb(0x12, 0x12, 0x16);

    /// <summary>Подложка сцены: чуть темнее панелей, чтобы глифы не "висели".</summary>
    private static readonly Color PanelDeep = Color.FromRgb(0x0E, 0x0E, 0x12);

    private static readonly Color LineColor = Color.FromRgb(0x26, 0x26, 0x2B);
    private static readonly Color TextColor = Color.FromRgb(0xEC, 0xEC, 0xF2);
    private static readonly Color MutedColor = Color.FromRgb(0x7E, 0x7E, 0x8A);

    /// <summary>
    /// Клетка глифа 8×12 — тот же размер, что у AsciiSceneEngine (маски кэшируются
    /// там). Держим константой, а не свойством движка: буфер — забота окна.
    /// </summary>
    private const int CellW = 8;
    private const int CellH = 12;

    /// <summary>
    /// Потолок буфера кадра. На 4K с масштабом 150 % "честный" буфер был бы
    /// 5760×3240, то есть сетка 512×270 — в 20 раз больше сцены, под которую
    /// движок писался (120×60). Кадр там стоил бы дороже, чем окно 1100×720
    /// целиком. Ограничиваем: крупнее глифы — только выигрывают в читаемости.
    /// </summary>
    private const int MaxBufferW = 1280;
    private const int MaxBufferH = 800;

    /// <summary>
    /// Порог между кадрами ~13 мс: на 60 Гц композитор зовёт нас раз в 16.7 мс,
    /// и этот запас не даёт случайному дрожанию таймстемпов превратить 60 fps
    /// в 30 (пропуск каждого второго кадра). На 120 Гц лишние кадры отсекаются.
    /// </summary>
    private static readonly long FrameGateTicks = (long)(Stopwatch.Frequency * 0.013);

    /// <summary>Шапку обновляем 5 раз в секунду: текст — не анимация, чаще незачем.</summary>
    private static readonly long ChromeTicks = (long)(Stopwatch.Frequency * 0.2);

    /// <summary>Строку трека — раз в секунду: SMTC всё равно обновляется не мгновенно.</summary>
    private static readonly long TrackTicks = (long)(Stopwatch.Frequency * 1.0);

    private static AsciiVisualizerWindow? _open;

    public static void Toggle()
    {
        if (_open is not null)
        {
            _open.Close();
            return;
        }

        try
        {
            var window = new AsciiVisualizerWindow();
            _open = window;
            window.Show();
            window.Activate();
            window.Focus();   // клавиши 1–6 / Space / Esc должны работать сразу
        }
        catch (Exception ex)
        {
            _open = null;
        }
    }

    // ---------- движок и состояние ----------

    private readonly AsciiSceneEngine _engine = new();
    private readonly AsciiSceneKind[] _kinds;
    private int _sceneIndex;
    private bool _auto = true;
    private long _lastAutoStamp;

    /// <summary>Ритм-часы: либо общие (ShellServices), либо свои — см. ctor.</summary>
    private RhythmClock? _clock;
    private bool _ownsClock;

    // ---------- элементы ----------

    private readonly Image _image;
    private readonly Border _stage;
    private readonly TextBlock _sceneCaption;
    private readonly TextBlock _sceneName;
    private readonly TextBlock _bpmValue;
    private readonly TextBlock _bpmCaption;
    private readonly TextBlock _trackValue;
    private readonly TextBlock _hint;
    private ListBox? _sceneList;
    private Border? _picker;
    private bool _pickerOpen;
    private readonly TextBlock _gridInfo;
    private readonly ScaleTransform _pulseScale;

    // ---------- буфер кадра: один на размер окна ----------

    private int[]? _pixels;
    private WriteableBitmap? _bitmap;
    private int _bufferW;
    private int _bufferH;
    private int _cols;
    private int _rows;

    // ---------- время и кадры ----------

    private long _startStamp;
    private long _lastFrameStamp;
    private long _lastChromeStamp;
    private long _lastTrackStamp;
    private bool _rendering;

    // ---------- взгляд и сбои ----------

    private double _gazeX;
    private double _gazeY;
    private float _lastPulse;
    private long _glitchUntilStamp;
    private long _nextGlitchStamp;
    private long _lastBeatGlitchStamp;

    // ---------- прочее ----------

    private IntPtr _hwnd;
    private bool _maximized;
    private Rect _restoreBounds;

    private AsciiVisualizerWindow()
    {
        // --- окно: непрозрачное, без системной рамки, с ручкой в углу ---
        Title = "DotShell — ASCII";
        WindowStyle = WindowStyle.None;
        AllowsTransparency = false;   // см. комментарий класса: GPU важнее эффектов
        Background = new SolidColorBrush(Bg);
        Width = 1100;
        Height = 720;
        MinWidth = 640;
        MinHeight = 430;
        ResizeMode = ResizeMode.CanResizeWithGrip;
        ShowInTaskbar = false;
        Topmost = false;
        WindowStartupLocation = WindowStartupLocation.CenterScreen;

        // Сцены перечисляем значениями enum, а не захардкоженными именами:
        // движок может пополняться, и окно не должно от него отставать.
        _kinds = Enum.GetValues<AsciiSceneKind>();

        // Ритм-часы. Если их уже создал шелл — пользуемся общими и не трогаем
        // жизненный цикл. Если нет (визуализатор открыт раньше интеграции) —
        // поднимаем свои, иначе BPM и пульс всегда были бы нулями.
        _clock = RhythmClock.Current;
        if (_clock is null)
        {
            _clock = new RhythmClock();
            RhythmClock.Current = _clock;
            _ownsClock = true;
        }
        _clock.Start();

        // ---------- палитра шапки ----------
        var accent = ColorPalette.Accent;
        var accentBrush = new SolidColorBrush(accent);
        var accentGhost = new SolidColorBrush(Color.FromArgb(0x66, accent.R, accent.G, accent.B));
        var textBrush = new SolidColorBrush(TextColor);
        var mutedBrush = new SolidColorBrush(MutedColor);
        var lineBrush = new SolidColorBrush(LineColor);

        var display = new FontFamily("Bahnschrift");   // заголовки — как у острова
        var ui = new FontFamily("Segoe UI");           // служебные подписи

        TextBlock Caption(string text) => new()
        {
            Text = text,
            FontFamily = display,
            FontSize = 8.5,
            FontWeight = FontWeights.SemiBold,
            Foreground = mutedBrush,
            Margin = new Thickness(0, 0, 0, 2),
        };

        // ---------- шапка: сцена, темп, трек ----------

        _sceneCaption = Caption("ASCII · СЦЕНА");
        _sceneName = new TextBlock
        {
            Text = string.Empty,
            FontFamily = display,
            FontSize = 15,
            FontWeight = FontWeights.SemiBold,
            Foreground = textBrush,
        };
        var sceneBlock = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
        sceneBlock.Children.Add(_sceneCaption);
        sceneBlock.Children.Add(_sceneName);

        _bpmValue = new TextBlock
        {
            Text = "—",
            FontFamily = display,
            FontSize = 18,
            FontWeight = FontWeights.SemiBold,
            Foreground = accentBrush,
        };
        _bpmCaption = Caption("BPM · НЕТ ЗВУКА");
        _bpmCaption.Margin = new Thickness(0, 2, 0, 0);
        var bpmBlock = new StackPanel
        {
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(28, 0, 0, 0),
        };
        bpmBlock.Children.Add(_bpmValue);
        bpmBlock.Children.Add(_bpmCaption);

        _trackValue = new TextBlock
        {
            Text = "нет медиа-сессии",
            FontFamily = ui,
            FontSize = 11,
            Foreground = textBrush,
            TextTrimming = TextTrimming.CharacterEllipsis,
            HorizontalAlignment = HorizontalAlignment.Right,
            TextAlignment = TextAlignment.Right,
        };
        var trackCaption = Caption("СЕЙЧАС ИГРАЕТ");
        trackCaption.HorizontalAlignment = HorizontalAlignment.Right;
        trackCaption.Margin = new Thickness(0, 0, 0, 2);
        var trackBlock = new StackPanel
        {
            VerticalAlignment = VerticalAlignment.Center,
            HorizontalAlignment = HorizontalAlignment.Right,
            Margin = new Thickness(20, 0, 0, 0),
        };
        trackBlock.Children.Add(trackCaption);
        trackBlock.Children.Add(_trackValue);

        var headerContent = new Grid { Margin = new Thickness(20, 11, 20, 11) };
        headerContent.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        headerContent.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        headerContent.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        headerContent.Children.Add(sceneBlock);
        Grid.SetColumn(bpmBlock, 1);
        headerContent.Children.Add(bpmBlock);
        Grid.SetColumn(trackBlock, 2);
        headerContent.Children.Add(trackBlock);

        // Тонкая акцентная линия под шапкой — самый дешёвый индикатор удара:
        // масштабируем трансформом, без пересчёта раскладки на каждом кадре.
        _pulseScale = new ScaleTransform(0.04, 1);
        var pulseLine = new Rectangle
        {
            Height = 2,
            Fill = accentGhost,
            HorizontalAlignment = HorizontalAlignment.Stretch,
            VerticalAlignment = VerticalAlignment.Bottom,
            RenderTransform = _pulseScale,
            RenderTransformOrigin = new Point(0, 0.5),
            IsHitTestVisible = false,
        };

        var headerStack = new Grid();
        headerStack.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        headerStack.RowDefinitions.Add(new RowDefinition { Height = new GridLength(2) });
        headerStack.Children.Add(headerContent);
        Grid.SetRow(pulseLine, 1);
        headerStack.Children.Add(pulseLine);

        var header = new Border
        {
            Background = new SolidColorBrush(Panel),
            BorderBrush = lineBrush,
            BorderThickness = new Thickness(0, 0, 0, 1),
            Child = headerStack,
            Cursor = Cursors.SizeAll,
        };
        header.MouseLeftButtonDown += OnHeaderMouseDown;

        // ---------- сцена ----------

        _image = new Image
        {
            Stretch = Stretch.Uniform,
            HorizontalAlignment = HorizontalAlignment.Stretch,
            VerticalAlignment = VerticalAlignment.Stretch,
            IsHitTestVisible = false,
            SnapsToDevicePixels = true,
        };
        // Глифы сглаживаем при растяжении: маски 8×12 растут в несколько раз,
        // и NearestNeighbor превращал бы буквы в квадраты.
        RenderOptions.SetBitmapScalingMode(_image, BitmapScalingMode.HighQuality);

        _stage = new Border
        {
            Background = new SolidColorBrush(PanelDeep),
            BorderBrush = lineBrush,
            BorderThickness = new Thickness(1),
            Margin = new Thickness(10, 8, 10, 6),
            ClipToBounds = true,
            Child = _image,
        };

        // ---------- подвал ----------

        _hint = new TextBlock
        {
            Text = string.Empty,
            FontFamily = ui,
            FontSize = 10,
            Foreground = mutedBrush,
            VerticalAlignment = VerticalAlignment.Center,
        };
        _gridInfo = new TextBlock
        {
            Text = string.Empty,
            FontFamily = display,
            FontSize = 8.5,
            Foreground = mutedBrush,
            HorizontalAlignment = HorizontalAlignment.Right,
            VerticalAlignment = VerticalAlignment.Center,
        };
        var footerGrid = new Grid();
        footerGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        footerGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        footerGrid.Children.Add(_hint);
        Grid.SetColumn(_gridInfo, 1);
        footerGrid.Children.Add(_gridInfo);

        var footer = new Border
        {
            Background = new SolidColorBrush(Panel),
            BorderBrush = lineBrush,
            BorderThickness = new Thickness(0, 1, 0, 0),
            Padding = new Thickness(20, 9, 20, 9),
            Child = footerGrid,
        };

        // ---------- сборка ----------

        var root = new Grid();
        root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
        root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        root.Children.Add(header);
        Grid.SetRow(_stage, 1);
        root.Children.Add(_stage);
        Grid.SetRow(footer, 2);
        root.Children.Add(footer);

        // ---------- выбор сцены (список из 61) ----------
        _sceneList = new ListBox
        {
            Background = new SolidColorBrush(Color.FromRgb(0x10, 0x10, 0x16)),
            Foreground = new SolidColorBrush(Color.FromRgb(0xD8, 0xD8, 0xE2)),
            BorderThickness = new Thickness(0),
            FontFamily = new FontFamily("Cascadia Mono, Consolas"),
            FontSize = 12,
            Padding = new Thickness(6),
        };
        var pickerTitle = new TextBlock
        {
            Text = "СЦЕНЫ · ↑/↓ выбрать · Enter открыть · Esc закрыть",
            FontFamily = new FontFamily("Bahnschrift"),
            FontSize = 10,
            Foreground = new SolidColorBrush(Color.FromRgb(0x9A, 0x9A, 0xA8)),
            Margin = new Thickness(8, 8, 8, 4),
        };
        var pickerStack = new StackPanel();
        pickerStack.Children.Add(pickerTitle);
        pickerStack.Children.Add(new ScrollViewer { Height = 540, Content = _sceneList });
        _picker = new Border
        {
            Width = 460,
            HorizontalAlignment = HorizontalAlignment.Right,
            VerticalAlignment = VerticalAlignment.Top,
            Margin = new Thickness(0, 44, 24, 0),
            Background = new SolidColorBrush(Color.FromArgb(0xF2, 0x0C, 0x0C, 0x12)),
            BorderBrush = lineBrush,
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(10),
            Padding = new Thickness(6),
            Child = pickerStack,
            Visibility = Visibility.Collapsed,
        };
        Grid.SetRowSpan(_picker, 3);
        root.Children.Add(_picker);

        Content = new Border
        {
            Background = new SolidColorBrush(Bg),
            BorderBrush = lineBrush,
            BorderThickness = new Thickness(1),
            Child = root,
        };

        // ---------- события ----------

        PreviewKeyDown += OnPreviewKeyDown;
        Loaded += OnLoaded;
        Closed += OnClosed;

        // Начальное состояние: первая сцена, подсказки, заглушка сетки до первого кадра.
        int startScene = Array.IndexOf(_kinds, _engine.Scene);
        if (startScene < 0) startScene = 0;
        SelectScene(startScene, force: true);
        SetText(_hint, HintText());
        SetText(_gridInfo, $"ГЛИФЫ {CellW}×{CellH} · СЕТКА —×—");
    }

    // =====================================================================
    //  Жизненный цикл
    // =====================================================================

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        _startStamp = Stopwatch.GetTimestamp();
        _lastFrameStamp = 0;

        // Своё окно — в список "не сэмплировать": иначе авто-акцент возьмёт
        // пробу с собственной тёмной подложки и утащит палитру шелла в серость.
        try
        {
            _hwnd = new WindowInteropHelper(this).Handle;
            if (_hwnd != IntPtr.Zero) ShellServices.Instance?.OwnWindows.Add(_hwnd);
        }
        catch
        {
            // без Win32-регистрации окно всё равно работает
        }

        StartRendering();
        Focus();   // клавиши должны работать без клика по окну
        UpdateChrome(Stopwatch.GetTimestamp(), force: true);
    }

    private void OnClosed(object? sender, EventArgs e)
    {
        StopRendering();

        try
        {
            if (_hwnd != IntPtr.Zero) ShellServices.Instance?.OwnWindows.Remove(_hwnd);
        }
        catch { }

        // Свои часы гасим вместе с окном: таймер на 20 Гц не должен переживать
        // закрытую визуализацию. Общие часы не трогаем — у них есть хозяин.
        if (_ownsClock)
        {
            try { _clock?.Dispose(); } catch { }
            _clock = null;
        }

        _bitmap = null;
        _pixels = null;

        if (ReferenceEquals(_open, this)) _open = null;
    }

    private void StartRendering()
    {
        if (_rendering) return;
        _rendering = true;
        CompositionTarget.Rendering += OnFrame;
    }

    private void StopRendering()
    {
        if (!_rendering) return;
        _rendering = false;
        CompositionTarget.Rendering -= OnFrame;
    }

    // =====================================================================
    //  Кадр
    // =====================================================================

    private void OnFrame(object? sender, EventArgs e)
    {
        if (!IsVisible || WindowState == WindowState.Minimized) return;

        // Цикл кадров держим явно: CompositionTarget.Rendering сам по себе не
        // гарантирует следующий кадр, если в дереве ничего не меняется. Заказ
        // кадра — дешёвый (Image перерисовывается той же текстурой), а решать,
        // рисовать ли сцену, будет гейт ниже. Поэтому инвалидация — ДО гейта:
        // иначе на 120-герцовом мониторе цикл бы остановился на первом же
        // пропущенном кадре.
        _image.InvalidateVisual();

        long now = Stopwatch.GetTimestamp();
        if (_lastFrameStamp != 0 && now - _lastFrameStamp < FrameGateTicks) return;

        double dt = _lastFrameStamp == 0
            ? 1.0 / 60.0
            : Math.Clamp((now - _lastFrameStamp) / (double)Stopwatch.Frequency, 0.001, 0.1);
        _lastFrameStamp = now;

        if (!EnsureBuffer()) return;

        RhythmClock? clock = RhythmClock.Current ?? _clock;
        float bpm = clock?.Bpm ?? 0f;
        float pulse = clock?.Pulse ?? 0f;

        // Акцентная линия в шапке: 0.04 в покое (тонкий огонёк) → 1 на ударе.
        _pulseScale.ScaleX = 0.04 + 0.96 * pulse;

        UpdateGaze(dt);

        // Спектр отдаём только когда захват реально идёт: иначе буфер полос —
        // просто нули, и сцены замирают. null означает "звука нет", и движок
        // честно уходит на собственную синусоиду вместо мёртвой картинки.
        var spectrum = AudioSpectrum.Current;
        float[]? bands = spectrum is { IsRunning: true } ? spectrum.Levels : null;

        double time = (now - _startStamp) / (double)Stopwatch.Frequency;

        // Сменяемые анимации: раз в ~22 с сами уходим к следующей сцене.
        if (_auto)
        {
            if (_lastAutoStamp == 0) _lastAutoStamp = now;
            if ((now - _lastAutoStamp) / (double)Stopwatch.Frequency > 22.0)
            {
                _lastAutoStamp = now;
                SelectScene(_sceneIndex + 1);
            }
        }

        _engine.Render(
            _pixels!, _bufferW, _bufferH, _cols, _rows,
            time, bpm, pulse, bands,
            _gazeX, _gazeY,
            UpdateGlitch(now, pulse));

        ApplyExposure(_pixels!, _bufferW, _bufferH, 1.15f, 4);

        _bitmap!.WritePixels(
            new Int32Rect(0, 0, _bufferW, _bufferH),
            _pixels!,
            _bufferW * 4,
            0);

        UpdateChrome(now);
    }

    /// <summary>
    /// Экспозиция: сцены задуманы тёмными, но на реальном мониторе без
    /// подъёма света «тихая грусть» превращается в чёрный экран. Поднимаем
    /// яркость и добавляем чуть-чуть подъёма чёрного, чтобы читались волны,
    /// пепел и силуэты.
    /// </summary>
    private static void ApplyExposure(int[] pixels, int width, int height, float gain, int lift)
    {
        for (int i = 0; i < pixels.Length; i++)
        {
            int p = pixels[i];
            int a = (p >> 24) & 0xFF;
            if (a == 0) continue;
            int b = p & 0xFF;         // B (Bgra32 little-endian)
            int g = (p >> 8) & 0xFF;  // G
            int r = (p >> 16) & 0xFF; // R
            // Гамма поднимает тени, не сжигая блики: тёмные сцены читаются,
            // свечи/звёзды/пепел остаются яркими.
            b = (int)Math.Min(255, Math.Pow(b / 255.0, 0.62) * 255.0 * gain + lift);
            g = (int)Math.Min(255, Math.Pow(g / 255.0, 0.62) * 255.0 * gain + lift);
            r = (int)Math.Min(255, Math.Pow(r / 255.0, 0.62) * 255.0 * gain + lift);
            pixels[i] = (a << 24) | (b << 16) | (g << 8) | r;
        }
    }

    /// <summary>
    /// Пересобирает пиксельный буфер, только если размер сцены изменился.
    /// Возвращает false, пока окно не разложено (нулевая сцена) — кадр пропускаем.
    /// </summary>
    private bool EnsureBuffer()
    {
        // Размер берём у подложки сцены, а не у Image: у Image без Source
        // ActualWidth может быть нулевым, и первый кадр не состоялся бы никогда.
        Border border = _stage;
        double stageW = Math.Max(0.0, border.ActualWidth - border.BorderThickness.Left - border.BorderThickness.Right);
        double stageH = Math.Max(0.0, border.ActualHeight - border.BorderThickness.Top - border.BorderThickness.Bottom);

        double scale = DpiScale();
        double targetW = stageW * scale;
        double targetH = stageH * scale;
        if (targetW < 64 || targetH < 64)
        {
            // Раскладка ещё не случилась (первый кадр при Show). Просим следующий
            // кадр явно, иначе цикл может не начаться.
            _stage.InvalidateVisual();
            return false;
        }

        // Потолок: полноэкранная сцена не должна превращаться в 512×270 глифов.
        double shrink = Math.Min(1.0, Math.Min(MaxBufferW / targetW, MaxBufferH / targetH));
        targetW *= shrink;
        targetH *= shrink;

        var (cols, rows) = AsciiSceneEngine.GridFor((int)Math.Round(targetW), (int)Math.Round(targetH));
        if (cols < 1 || rows < 1) return false;

        int bufferW = cols * CellW;
        int bufferH = rows * CellH;
        if (_pixels is not null && _bitmap is not null &&
            bufferW == _bufferW && bufferH == _bufferH)
            return true;

        _cols = cols;
        _rows = rows;
        _bufferW = bufferW;
        _bufferH = bufferH;
        _pixels = new int[bufferW * bufferH];
        _bitmap = new WriteableBitmap(bufferW, bufferH, 96, 96, PixelFormats.Bgra32, null);
        _image.Source = _bitmap;

        SetText(_gridInfo, $"ГЛИФЫ {CellW}×{CellH} · СЕТКА {cols}×{rows}");
        return true;
    }

    private double DpiScale()
    {
        try
        {
            var source = PresentationSource.FromVisual(this);
            if (source?.CompositionTarget is not null)
                return source.CompositionTarget.TransformToDevice.M11;
        }
        catch { }
        return 1.0;
    }

    /// <summary>
    /// Взгляд = курсор относительно центра сцены (-1..1). Сглаживаем по времени,
    /// чтобы глаз/паук двигались плавно, а не дёргались за каждой мышью.
    /// </summary>
    private void UpdateGaze(double dt)
    {
        double w = Math.Max(1.0, _stage.ActualWidth);
        double h = Math.Max(1.0, _stage.ActualHeight);

        Point cursor;
        try { cursor = Mouse.GetPosition(_stage); }
        catch { cursor = new Point(w * 0.5, h * 0.5); }

        double targetX = Math.Clamp((cursor.X - w * 0.5) / (w * 0.5), -1.0, 1.0);
        double targetY = Math.Clamp((cursor.Y - h * 0.5) / (h * 0.5), -1.0, 1.0);

        double k = 1.0 - Math.Exp(-dt * 8.0);
        _gazeX += (targetX - _gazeX) * k;
        _gazeY += (targetY - _gazeY) * k;
    }

    /// <summary>
    /// Сбои кадра: редкие сами по себе и короткая вспышка на сильный удар.
    /// На быстром треке даём не чаще раза в 1.4 с, иначе "глитч" превращается
    /// в постоянный шум и перестаёт читаться как сбой.
    /// </summary>
    private bool UpdateGlitch(long now, float pulse)
    {
        if (_nextGlitchStamp == 0)
            _nextGlitchStamp = now + Ticks(4.0);

        if (now >= _nextGlitchStamp)
        {
            _glitchUntilStamp = now + Ticks(0.09 + Random.Shared.NextDouble() * 0.18);
            _nextGlitchStamp = now + Ticks(4.0 + Random.Shared.NextDouble() * 6.0);
        }

        if (pulse > 0.9f && _lastPulse <= 0.9f && now - _lastBeatGlitchStamp > Ticks(1.4))
        {
            _lastBeatGlitchStamp = now;
            _glitchUntilStamp = Math.Max(_glitchUntilStamp, now + Ticks(0.08));
        }
        _lastPulse = pulse;

        return now < _glitchUntilStamp;
    }

    // =====================================================================
    //  Шапка и подвал
    // =====================================================================

    private void UpdateChrome(long now, bool force = false)
    {
        if (!force && _lastChromeStamp != 0 && now - _lastChromeStamp < ChromeTicks) return;
        _lastChromeStamp = now;

        RhythmClock? clock = RhythmClock.Current ?? _clock;
        float bpm = clock?.Bpm ?? 0f;
        float confidence = clock?.Confidence ?? 0f;

        var spectrum = AudioSpectrum.Current;
        bool signal = spectrum is { IsRunning: true, HasSignal: true };
        bool running = spectrum is { IsRunning: true };

        SetText(_bpmValue, bpm >= 1f ? ((int)MathF.Round(bpm)).ToString() : "—");
        SetText(_bpmCaption, bpm >= 1f
            ? $"BPM · {Math.Clamp((int)MathF.Round(confidence * 100f), 0, 100)}%"
            : running
                ? (signal ? "BPM · ЖДУ РИТМ" : "BPM · ТИШИНА")
                : "BPM · НЕТ ЗВУКА");

        if (force || _lastTrackStamp == 0 || now - _lastTrackStamp >= TrackTicks)
        {
            _lastTrackStamp = now;
            string track = TrackLine();
            SetText(_trackValue, track);
            _trackValue.ToolTip = track;
        }
    }

    /// <summary>
    /// Строка "что играет". SMTC-мост может не знать артиста, а может не знать
    /// вообще ничего — оба случая честно подписываем, без пустых кавычек.
    /// </summary>
    private static string TrackLine()
    {
        var media = ShellServices.Instance?.Media;
        if (media is not { HasSession: true } || string.IsNullOrWhiteSpace(media.Title))
            return "нет медиа-сессии";

        string title = media.Title.Trim();
        string artist = media.Artist?.Trim() ?? string.Empty;
        string line = artist.Length == 0 ? title : $"{artist} — {title}";

        string source = media.SourceApp?.Trim() ?? string.Empty;
        if (source.Length > 0) line = $"{line} · {source}";

        return media.IsPlaying ? line : $"❚❚ {line}";
    }

    private string HintText()
    {
        int quick = Math.Min(_kinds.Length, 9);
        string keys = quick <= 1 ? "1" : $"1–{quick}";
        return $"{keys} — сцена   ·   L — все 61   ·   Space / → — следующая   ·   A — авто ({( _auto ? "вкл" : "выкл" )})   ·   R — случайная   ·   Esc — закрыть";
    }

    // =====================================================================
    //  Клавиши и мышь
    // =====================================================================

    private void TogglePicker()
    {
        if (_picker is null || _sceneList is null) return;
        _pickerOpen = !_pickerOpen;
        _picker.Visibility = _pickerOpen ? Visibility.Visible : Visibility.Collapsed;
        if (!_pickerOpen) return;

        _sceneList.Items.Clear();
        for (int i = 0; i < _kinds.Length; i++)
            _sceneList.Items.Add($"{i + 1:00}  {AsciiSceneEngine.DisplayName(_kinds[i])}");
        _sceneList.SelectedIndex = _sceneIndex;
        _sceneList.ScrollIntoView(_sceneList.SelectedItem);
        _sceneList.Focus();
    }

    private void OnPreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (_pickerOpen && _sceneList is not null)
        {
            switch (e.Key)
            {
                case Key.Escape:
                    TogglePicker();
                    e.Handled = true;
                    return;
                case Key.Enter:
                    if (_sceneList.SelectedIndex >= 0)
                        SelectScene(_sceneList.SelectedIndex, force: true);
                    TogglePicker();
                    e.Handled = true;
                    return;
                case Key.Down:
                    if (_sceneList.SelectedIndex < _sceneList.Items.Count - 1) _sceneList.SelectedIndex++;
                    _sceneList.ScrollIntoView(_sceneList.SelectedItem);
                    e.Handled = true;
                    return;
                case Key.Up:
                    if (_sceneList.SelectedIndex > 0) _sceneList.SelectedIndex--;
                    _sceneList.ScrollIntoView(_sceneList.SelectedItem);
                    e.Handled = true;
                    return;
            }
        }

        if (e.Key == Key.Escape)
        {
            Close();
            e.Handled = true;
            return;
        }

        int quick = Math.Min(_kinds.Length, 9);

        // Цифры верхнего ряда и цифровой клавиатуры: быстрый выбор сцены.
        int digit = (int)e.Key;
        if (digit >= (int)Key.D1 && digit <= (int)Key.D9)
        {
            int index = digit - (int)Key.D1;
            if (index < quick)
            {
                SelectScene(index);
                e.Handled = true;
            }
            return;
        }

        if (digit >= (int)Key.NumPad1 && digit <= (int)Key.NumPad9)
        {
            int index = digit - (int)Key.NumPad1;
            if (index < quick)
            {
                SelectScene(index);
                e.Handled = true;
            }
            return;
        }

        switch (e.Key)
        {
            case Key.L:
                TogglePicker();
                e.Handled = true;
                break;

            case Key.A:
                _auto = !_auto;
                _lastAutoStamp = 0;
                SetText(_hint, HintText());
                e.Handled = true;
                break;

            case Key.R:
                SelectScene(Random.Shared.Next(_kinds.Length));
                e.Handled = true;
                break;

            case Key.Space:
            case Key.Right:
            case Key.Down:
                SelectScene(_sceneIndex + 1);
                e.Handled = true;
                break;

            case Key.Left:
            case Key.Up:
                SelectScene(_sceneIndex - 1);
                e.Handled = true;
                break;
        }
    }

    private void SelectScene(int index, bool force = false)
    {
        int count = _kinds.Length;
        if (count == 0) return;

        index = ((index % count) + count) % count;
        if (!force && index == _sceneIndex) return;

        _sceneIndex = index;
        _engine.Scene = _kinds[index];
        SetText(_sceneName, AsciiSceneEngine.DisplayName(_kinds[index]));
        SetText(_sceneCaption, $"ASCII · СЦЕНА {index + 1}/{count}");
        SetText(_hint, HintText());
    }

    /// <summary>
    /// Шапка — и ручка перетаскивания, и кнопка "развернуть" по двойному клику.
    /// Разворачиваем вручную по рабочей области монитора: у окна без системной
    /// рамки WindowState.Maximized залезает под панель задач.
    /// </summary>
    private void OnHeaderMouseDown(object sender, MouseButtonEventArgs e)
    {
        if (e.ChangedButton != MouseButton.Left) return;
        e.Handled = true;

        if (e.ClickCount == 2)
        {
            ToggleMaximize();
            return;
        }

        try { DragMove(); }
        catch (InvalidOperationException)
        {
            // Кнопку отпустили раньше, чем началось перетаскивание — это норма.
        }
    }

    private void ToggleMaximize()
    {
        if (!_maximized)
        {
            _restoreBounds = new Rect(Left, Top, Width, Height);

            Rect area;
            try { area = MonitorHelper.GetWorkAreaDip(this); }
            catch { area = SystemParameters.WorkArea; }

            _maximized = true;
            Left = area.Left;
            Top = area.Top;
            Width = Math.Max(MinWidth, area.Width);
            Height = Math.Max(MinHeight, area.Height);
        }
        else
        {
            _maximized = false;
            Left = _restoreBounds.Left;
            Top = _restoreBounds.Top;
            Width = _restoreBounds.Width;
            Height = _restoreBounds.Height;
        }
    }

    // =====================================================================
    //  Мелочи
    // =====================================================================

    private static long Ticks(double seconds) => (long)(Stopwatch.Frequency * seconds);

    /// <summary>Ставит текст, только если он изменился: лишние обновления — лишний layout.</summary>
    private static void SetText(TextBlock block, string text)
    {
        if (!string.Equals(block.Text, text, StringComparison.Ordinal))
            block.Text = text;
    }
}
