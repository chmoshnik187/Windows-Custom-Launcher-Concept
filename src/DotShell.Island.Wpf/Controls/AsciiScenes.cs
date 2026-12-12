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

    /// <summary>Текущая сцена. Ставится вызывающим (настройки/виджет/оверлей).</summary>
    public AsciiSceneKind Scene { get; set; } = AsciiSceneKind.Donut;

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
        var f = new Frame(cols, rows, time, dt, pulse, spectrum, gazeX, gazeY);

        switch (Scene)
        {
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

        public Frame(int cols, int rows, double t, double dt, float pulse,
            float[]? spectrum, double gazeX, double gazeY)
        {
            Cols = cols;
            Rows = rows;
            T = t;
            Dt = dt;
            Pulse = pulse < 0 ? 0 : pulse > 1 ? 1 : pulse;
            Spectrum = spectrum;
            GazeX = gazeX;
            GazeY = gazeY;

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

    private static int[] PaletteFor(AsciiSceneKind kind) => kind switch
    {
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
}
