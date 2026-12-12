namespace DotShell.Core.Settings;

using System.Text.Json;
using System.Text.Json.Serialization;

/// <summary>
/// Все настройки программы в одном классе.
/// Файл лежит в %LOCALAPPDATA%\DotShell\settings.json и редактируется обычным блокнотом —
/// это специально: "райсинг" начинается с того, что конфиг можно править руками.
/// </summary>
public sealed class AppSettings
{
    // ---- Внешний вид (точечная сетка) ----
    /// <summary>Размер ячейки точки в логических пикселях.</summary>
    public int CellSize { get; set; } = 4;

    /// <summary>Зазор между точками.</summary>
    public int Gap { get; set; } = 2;

    /// <summary>Основной акцентный цвет в формате #RRGGBB. Используется, если AutoAccent = false.</summary>
    public string AccentHex { get; set; } = "#D71920";

    /// <summary>true = цвет сам подбирается из обоев.</summary>
    public bool AutoAccent { get; set; } = true;

    /// <summary>Показывать ли "погасшие" точки сетки (фирменный вид Nothing).</summary>
    public bool ShowGhostDots { get; set; } = true;

    /// <summary>
    /// Рисунок внутри капсулы: none / waves / topo / rays / aurora / grid.
    /// Процедурный, в цвете акцента — поэтому сам подстраивается под обои.
    /// </summary>
    public string BackdropStyle { get; set; } = "dots";

    /// <summary>
    /// Устройство вывода для эквалайзера. Пусто — системное по умолчанию.
    /// </summary>
    public string AudioDeviceId { get; set; } = string.Empty;

    /// <summary>
    /// Показывать напоминания тостами Windows (иначе только пузырь трея).
    /// </summary>
    public bool ToastEnabled { get; set; } = true;

    /// <summary>
    /// Проверять обновления при старте (окно появляется, только если версия новее).
    /// </summary>
    public bool UpdateCheckOnStart { get; set; } = true;

    /// <summary>
    /// Как часто проверять обновления, часы. 0 — только при старте.
    /// </summary>
    public int UpdateCheckHours { get; set; } = 6;

    /// <summary>
    /// Погода в Фаренгейтах вместо Цельсия.
    /// </summary>
    public bool WeatherFahrenheit { get; set; }

    /// <summary>
    /// Режим «не мешать»: когда на переднем плане развёрнутое чужое окно, остров
    /// сжимается в тонкую полоску и разворачивается по наведению.
    /// </summary>
    public bool QuietOnMaximized { get; set; } = true;

    /// <summary>
    /// Город для виджета погоды. Пусто — Москва.
    /// </summary>
    public string WeatherCity { get; set; } = "Москва";

    /// <summary>
    /// Вторая валюта в виджете курса (код ЦБ). По умолчанию юань.
    /// </summary>
    public string CurrencySecond { get; set; } = "R01375";

    /// <summary>
    /// Виджет трея: прятать служебные процессы (прокси, webhelper).
    /// </summary>
    public bool TrayHideHelpers { get; set; } = true;

    /// <summary>
    /// Виджет трея: какие значки человек скрыл вручную (имена процессов).
    /// </summary>
    public List<string> TrayHidden { get; set; } = new();

    /// <summary>
    /// Виджет трея: закреплённые программы (пути к exe) — видны всегда.
    /// </summary>
    public List<string> TrayPinned { get; set; } = new();

    /// <summary>
    /// Свои курсоры в стиле точек вместо системных.
    /// </summary>
    public bool CustomCursor { get; set; }

    /// <summary>
    /// Пути курсоров до нашей подмены (JSON снимка) — для отката.
    /// </summary>
    public string CursorOriginal { get; set; } = string.Empty;

    /// <summary>
    /// Держать акцент Windows равным акценту шелла (цвет из обоев).
    /// </summary>
    public bool WindowsAccentSync { get; set; }

    /// <summary>
    /// Акцент Windows до первого включения синхронизации (JSON снимка) —
    /// чтобы отключение вернуло ровно то, что было у человека.
    /// </summary>
    public string WindowsAccentOriginal { get; set; } = string.Empty;

    /// <summary>
    /// Открывать папки вкладкой в уже открытом проводнике (Windows 11 22H2+).
    /// Выключено — как в системе: новое окно на каждую папку.
    /// </summary>
    public bool ExplorerTabs { get; set; } = true;

    /// <summary>
    /// Полное оформление Windows: тёмные заголовки всех окон, а не только остров.
    /// Выключено — шелл живёт сам по себе и не трогает систему.
    /// </summary>
    public bool SystemStyleFull { get; set; }

    /// <summary>
    /// Версия обновления, про которую человек сказал «не напоминать».
    /// Пусто — напоминаем про любую новую.
    /// </summary>
    public string SkippedUpdateVersion { get; set; } = string.Empty;

    /// <summary>Выбранный скин (nothing / cmf / phosphor / violet / amber).</summary>
    public string Skin { get; set; } = "nothing";

    /// <summary>Раскладка плеера в острове: cover (обложка) / dots (точки) / row (строка).</summary>
    public string PlayerStyle { get; set; } = "cover";

    /// <summary>
    /// Стиль полосы перемотки: beads, rail, segments, wave, sand, arc, pulse, cassette.
    /// Владелец выбирал из витрины (--slider-demo).
    /// </summary>
    public string SeekStyle { get; set; } = "beads";

    /// <summary>
    /// Насколько сильно рисунок фона реагирует на бас: 0 — не реагирует, 1 — как было
    /// в первой версии (перекрывало текст). По умолчанию мягко.
    /// </summary>
    public double BassVisualization { get; set; } = 0.35;

    /// <summary>Стиль ползунков (громкость, яркость, размер точки): capsule, blocks, dots.</summary>
    public string SliderStyle { get; set; } = "capsule";

    /// <summary>
    /// Брать цвет заголовка трека из обложки, а не из обоев.
    /// Общий акцент остаётся от обоев — иначе интерфейс перекрашивался бы
    /// при каждой смене песни.
    /// </summary>
    public bool PlayerAccentFromCover { get; set; } = true;

    /// <summary>Плотность рисунка, 0..100 %. Влияет только на рисунок, не на текст.</summary>
    public int BackdropOpacity { get; set; } = 45;

    // ---- Остров ----
    /// <summary>Отступ острова от верхнего края монитора, px.</summary>
    public int IslandTopOffset { get; set; } = 10;

    /// <summary>Кромка, к которой прилипает остров: top или bottom.</summary>
    public string IslandEdge { get; set; } = "top";

    /// <summary>Масштаб интерфейса для окон (настройки, обзор, центр управления), 0.8–1.4.</summary>
    public double InterfaceScale { get; set; } = 1.0;

    /// <summary>Яркость экрана через гамму: 0.3–1.0 (1.0 — как есть).</summary>
    public double ScreenBrightness { get; set; } = 1.0;

    /// <summary>Кто живёт в свёрнутой капсуле: eyes (глазки) / goth (готка) / skeleton (скелетик).</summary>
    public string UnitStyle { get; set; } = "goth";

    /// <summary>Фамильяр в капсуле: off / eye (детализированный ASCII-глаз).</summary>
    public string FamiliarMode { get; set; } = "eye";

    /// <summary>Рябь точками по обоям при клике на рабочий стол.</summary>
    public bool DesktopRipple { get; set; } = true;

    /// <summary>Раскрытая панель острова с «жидким стеклом»: обои за панелью, мягкий blur.</summary>
    public bool IslandGlass { get; set; }

    /// <summary>Полка-«большая папка» на рабочем столе.</summary>
    public bool ShelfEnabled { get; set; }

    /// <summary>Путь папки, содержимое которой показывает полка.</summary>
    public string ShelfFolder { get; set; } = string.Empty;

    /// <summary>Позиция полки на экране (DIP). -32000 — не задана.</summary>
    public double ShelfLeft { get; set; } = -32000;

    public double ShelfTop { get; set; } = -32000;

    /// <summary>Показывать док при старте.</summary>
    public bool DockEnabled { get; set; }

    /// <summary>Док прячется за край, оставляя тонкую ручку; наведение выдвигает.</summary>
    public bool DockAutoHide { get; set; } = true;

    /// <summary>К какому краю прикреплён док: left или right.</summary>
    public string DockSide { get; set; } = "left";

    /// <summary>Сколько пикселей дока оставлять видимыми, когда он спрятан за краем.</summary>
    public int DockHandleWidth { get; set; } = 10;

    /// <summary>Отступ дока от левого края рабочей области, когда он выдвинут.</summary>
    public int DockMargin { get; set; } = 10;

    /// <summary>Вертикальная позиция дока (Top) в пикселях экрана. -32000 = центрировать.</summary>
    public int DockTop { get; set; } = -32000;

    /// <summary>D0: монитор дока для per-monitor раскладки (device name). Пусто — legacy.</summary>
    public string DockLayoutMonitor { get; set; } = string.Empty;

    /// <summary>D0: относительный Top дока в пределах рабочей области монитора. int.MinValue — не задано.</summary>
    public int DockLayoutY { get; set; } = int.MinValue;

    /// <summary>
    /// Виджеты на обоях: окно уходит под все окна и не забирает фокус.
    /// Так они читаются как часть рабочего стола, а не как «ещё одно окно».
    /// </summary>
    public bool DesktopWidgets { get; set; }

    /// <summary>Радиус капсулы: 0 — прямоугольник, 23 — «таблетка».</summary>
    public int IslandRadius { get; set; } = 23;

    /// <summary>Высота свёрнутой капсулы: 36 — тонкая полоска, 64 — заметная плашка.</summary>
    public int CollapsedHeight { get; set; } = 46;

    /// <summary>Множитель длительности анимаций: 0.5 — вдвое быстрее, 2 — вдвое медленнее.</summary>
    public double AnimationSpeed { get; set; } = 1.0;

    /// <summary>Кривая движения: out, inout, linear, spring.</summary>
    public string AnimationCurve { get; set; } = "out";

    /// <summary>Форма точки во всей точечной графике: circle, square, diamond, dash.</summary>
    public string DotShape { get; set; } = "circle";

    /// <summary>Сдвиг оттенка акцента: −30 тёплый, +30 холодный.</summary>
    public int AccentTemperature { get; set; }

    /// <summary>Насыщенность акцента, 0–100 %.</summary>
    public int AccentSaturation { get; set; } = 100;

    /// <summary>Где живёт акцент: all, clock, player, quiet.</summary>
    public string AccentFocus { get; set; } = "all";

    /// <summary>Второй акцент для прогресса и активных элементов. Пусто — выключен.</summary>
    public string AccentSecondHex { get; set; } = "";

    /// <summary>Какие вкладки показывать в панели-обзоре и в каком порядке.</summary>
    public string DashboardTabs { get; set; } = "overview,media,perf,weather";

    /// <summary>Плотность точечного текста: множитель ячейки, 5–7 «точек на глиф».</summary>
    public int DotTextDensity { get; set; } = 6;

    /// <summary>Живость точек: off, rare, bass.</summary>
    public string DotLiveliness { get; set; } = "bass";

    /// <summary>Куда показывать уведомления: capsule, card, toast, dot.</summary>
    public string NotifyMode { get; set; } = "capsule";

    /// <summary>Откуда раскрывается остров: center, left, right, down.</summary>
    public string OpenDirection { get; set; } = "center";

    /// <summary>Переход между вкладками: fade, slide, curtain, none.</summary>
    public string TabTransition { get; set; } = "fade";

    /// <summary>Автоскрытие: never, fullscreen, timer.</summary>
    public string AutoHide { get; set; } = "never";

    /// <summary>Порог режима «не мешать»: maximized, any, off.</summary>
    public string QuietThreshold { get; set; } = "maximized";

    /// <summary>Что делает клик по капсуле: expand, launcher, dashboard.</summary>
    public string ClickAction { get; set; } = "expand";

    /// <summary>Прилипание виджетов: 0 — выкл, иначе шаг в пикселях (8 или 16).</summary>
    public int WidgetGrid { get; set; }

    /// <summary>Форма обложки: square, rounded, circle.</summary>
    public string CoverShape { get; set; } = "rounded";

    /// <summary>Сколько секунд висит уведомление.</summary>
    public int NotifySeconds { get; set; } = 6;

    /// <summary>Звук уведомления: none, tick, system.</summary>
    public string NotifySound { get; set; } = "none";

    /// <summary>
    /// Показывать в острове уведомления других программ (системные тосты Windows:
    /// Telegram, Steam, Discord и остальные). По умолчанию включено — владелец просил
    /// именно это. Выключается одной галочкой, потому что чужие уведомления могут мешать.
    /// </summary>
    public bool MirrorNotifications { get; set; } = true;

    /// <summary>
    /// Ночной свет: тёплая гамма монитора вместо синего. Публичного API у Windows нет,
    /// поэтому делаем через SetDeviceGammaRamp; состояние переживает перезапуск.
    /// </summary>
    public bool NightLightEnabled { get; set; }

    /// <summary>Теплота ночного света, 0–100: больше — меньше синего.</summary>
    public int NightLightWarmth { get; set; } = 40;

    /// <summary>
    /// «Не беспокоить» на уровне DotShell: не показывать в острове уведомления других
    /// программ. Системный фокус Windows без MSIX-упаковки не переключается, поэтому
    /// это наша тишина, а не системная.
    /// </summary>
    public bool DoNotDisturb { get; set; }

    /// <summary>Шахматный сдвиг строк в точечной сетке.</summary>
    public bool DotStagger { get; set; }

    /// <summary>Последнее положение окна острова (-32000 = "не задано, центрировать").</summary>
    public int IslandLeft { get; set; } = -32000;

    /// <summary>Последнее положение окна острова (-32000 = "не задано, центрировать").</summary>
    public int IslandTop { get; set; } = -32000;

    /// <summary>D0: монитор острова для per-monitor раскладки (device name). Пусто — legacy.</summary>
    public string IslandLayoutMonitor { get; set; } = string.Empty;

    /// <summary>D0: относительная позиция острова на мониторе. int.MinValue — не задано.</summary>
    public int IslandLayoutX { get; set; } = int.MinValue;

    /// <summary>D0: относительная позиция острова на мониторе. int.MinValue — не задано.</summary>
    public int IslandLayoutY { get; set; } = int.MinValue;

    // ---- Поведение ----
    /// <summary>Скрывать остров, когда какое-то окно развернуто на весь экран (игры, видео).</summary>
    public bool HideInFullscreen { get; set; } = true;

    /// <summary>Сколько записей хранить в истории буфера обмена (0 = до перезагрузки, без лимита).</summary>
    public int ClipboardMaxItems { get; set; } = 500;

    /// <summary>Хранить буфер обмена между перезагрузками.</summary>
    public bool ClipboardPersist { get; set; } = false;

    /// <summary>Запускать вместе с Windows.</summary>
    public bool RunAtStartup { get; set; } = false;

    /// <summary>Прятать иконки рабочего стола (программы живут в острове и на виджетах).</summary>
    public bool HideDesktopIcons { get; set; } = false;

    /// <summary>Показывать подсказки хоткеев активной программы при зажатых Ctrl/Alt/Win.</summary>
    public bool HotkeyHudEnabled { get; set; } = false;

    // ---- Обои / авто-цвет ----
    /// <summary>Как часто брать кадр рабочего стола для подбора цвета, мс.</summary>
    public int AccentSampleIntervalMs { get; set; } = 8000;

    /// <summary>Насколько "лениво" цвет догоняет новый (0..1, меньше = плавнее).</summary>
    public double AccentSmoothing { get; set; } = 0.25;

    /// <summary>
    /// Прозрачность ЧЁРНОГО фона острова в процентах (30..100).
    /// Влияет только на подложку: акцент, текст и точки остаются плотными.
    /// </summary>
    // 97 вместо 92: при 92 % строки текста из окна позади просвечивали сквозь
    // капсулу и читались как «горизонтальные выцветшие полосы».
    public int IslandOpacity { get; set; } = 97;

    // ---- Shell / режимы рабочего стола (D0, подготовка перехода) ----
    /// <summary>Версия схемы настроек для миграций. Увеличивается при несовместимых изменениях.</summary>
    public int ConfigVersion { get; set; } = 2;

    /// <summary>Режим оболочки: island (текущий), coexist (остров+desktop-слой), shell (opt-in, будущее).</summary>
    public string ShellMode { get; set; } = "island";

    /// <summary>Включить управляемый desktop host (виджеты/слой рабочего стола, D1). По умолчанию выключено.</summary>
    public bool DesktopHostEnabled { get; set; }

    /// <summary>Режим панели: dock (текущий док) или taskbar (эволюция в Shell Bar, D3).</summary>
    public string ShellBarMode { get; set; } = "dock";

    /// <summary>Включить полноформатный Start/Launcher (D2). По умолчанию выключено до готовности.</summary>
    public bool StartLauncherEnabled { get; set; }

    /// <summary>Включить менеджер окон/снаппинг (D5, рискованный). По умолчанию выключено.</summary>
    public bool WindowManagerEnabled { get; set; }

    /// <summary>Единый центр уведомлений (D4). По умолчанию выключено до готовности.</summary>
    public bool NotificationCenterUnified { get; set; }

    /// <summary>Хранить и применять раскладки поверхностей отдельно для каждого монитора (D0/D1).</summary>
    public bool PerMonitorLayouts { get; set; }


    [JsonIgnore]
    public static string SettingsDirectory =>
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "DotShell");

    [JsonIgnore]
    public static string SettingsPath => Path.Combine(SettingsDirectory, "settings.json");

    /// <summary>
    /// Переключить режим оформления до старта сервисов (вызывает установщик
    /// флагом `--style=full|island`). Читает и пишет settings.json напрямую.
    /// </summary>
    public static void SetSystemStyle(bool full)
    {
        try
        {
            Directory.CreateDirectory(SettingsDirectory);

            AppSettings settings;
            if (File.Exists(SettingsPath))
            {
                var json = File.ReadAllText(SettingsPath);
                settings = System.Text.Json.JsonSerializer.Deserialize<AppSettings>(json) ?? new AppSettings();
            }
            else
            {
                settings = new AppSettings();
            }

            settings.SystemStyleFull = full;

            File.WriteAllText(SettingsPath, System.Text.Json.JsonSerializer.Serialize(settings,
                new System.Text.Json.JsonSerializerOptions { WriteIndented = true }));
        }
        catch { }
    }
}




