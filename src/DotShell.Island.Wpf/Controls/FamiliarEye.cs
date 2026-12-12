namespace DotShell.Island.Wpf.Controls;

using System.Globalization;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

/// <summary>
/// Фамильяр-глаз: детализированный ASCII-глаз в капсуле острова и в большом окне.
///
/// По мотивам Crimson ASCII Eye, но нативно: сетка глифов, радиальные волокна
/// радужки, зрачок следит за курсором, веки моргают, иногда пробегает глитч.
///
/// Производительность: глаз собирается в маленький WriteableBitmap из готовых
/// масок глифов и рисуется одной картинкой. Попытка рисовать сотни FormattedText
/// в layered-окне съедала целое ядро — кадр теперь стоит копейки.
/// </summary>
public sealed class FamiliarEye : FrameworkElement
{
    private const int MaskW = 8;
    private const int MaskH = 12;

    private readonly Dictionary<char, byte[]> _masks = new();

    private WriteableBitmap? _bitmap;
    private int[]? _pixels;
    private int _bufferW;
    private int _bufferH;
    private int _cols;
    private int _rows;
    private double _cellW;
    private double _cellH;

    private DateTime _started = DateTime.UtcNow;
    private bool _running;
    private bool _animate = true;

    /// <summary>Только моргание/глитч без слежения за курсором: большой кадр
    /// в layered-окне дорогой, а мигающий глаз уже выглядит живым.</summary>
    public bool BlinkOnly { get; set; }

    private double _gazeX;
    private double _gazeY;
    private double _targetGazeX;
    private double _targetGazeY;

    private DateTime _nextBlink = DateTime.UtcNow.AddSeconds(2.5);
    private DateTime _blinkStart;
    private double _blink;

    private DateTime _nextGlitch = DateTime.UtcNow.AddSeconds(4);
    private DateTime _glitchUntil;
    private int _glitchSeed;

    private DateTime _nextSaccade = DateTime.UtcNow.AddMilliseconds(900);
    private DateTime _lastFrame = DateTime.MinValue;
    private DateTime _activeUntil = DateTime.UtcNow.AddSeconds(1.5);
    private DateTime _lastIdleRender = DateTime.MinValue;
    private POINT _lastCursor;
    private bool _centerValid;
    private Point _screenCenter;
    private double _dpiScale = 1.0;
    private int _centerFrame;

    /// <summary>Анимация. В island-окне дорогая (layered-перерисовка), поэтому
    /// включаем её только в большом окне фамильяра.</summary>
    public bool Animate
    {
        get => _animate;
        set
        {
            if (_animate == value) return;
            _animate = value;
            if (!_animate) { Stop(); InvalidateVisual(); }
            else if (IsLoaded && IsVisible) Start();
        }
    }

    public FamiliarEye()
    {
        SnapsToDevicePixels = true;
        IsHitTestVisible = false;
        Loaded += (_, _) => { if (_animate) Start(); else InvalidateVisual(); };
        Unloaded += (_, _) => Stop();
        IsVisibleChanged += (_, _) =>
        {
            if (IsVisible) { if (_animate) Start(); else InvalidateVisual(); }
            else Stop();
        };
        SizeChanged += (_, _) => { _centerValid = false; InvalidateVisual(); };
    }

    private void Start()
    {
        if (_running || !_animate) return;
        _running = true;
        CompositionTarget.Rendering += OnFrame;
    }

    private void Stop()
    {
        if (!_running) return;
        _running = false;
        CompositionTarget.Rendering -= OnFrame;
    }

    private void OnFrame(object? sender, EventArgs e)
    {
        if (!IsVisible) return;

        var now = DateTime.UtcNow;
        if ((now - _lastFrame).TotalMilliseconds < 50) return;
        _lastFrame = now;

        if (GetCursorPos(out var cursor))
        {
            int dx = cursor.X - _lastCursor.X;
            int dy = cursor.Y - _lastCursor.Y;
            if (dx * dx + dy * dy > 4) _activeUntil = now.AddSeconds(1.2);
            _lastCursor = cursor;
        }

        if (now >= _nextSaccade)
        {
            _nextSaccade = now.AddMilliseconds(600 + Random.Shared.Next(1400));
            _targetGazeX += (Random.Shared.NextDouble() - 0.5) * 0.06;
            _targetGazeY += (Random.Shared.NextDouble() - 0.5) * 0.04;
        }

        if (TryCursorRelative(out double cx, out double cy))
        {
            _targetGazeX = Math.Clamp(cx * 0.30, -0.22, 0.22);
            _targetGazeY = Math.Clamp(cy * 0.22, -0.16, 0.16);
        }

        _gazeX += (_targetGazeX - _gazeX) * 0.12;
        _gazeY += (_targetGazeY - _gazeY) * 0.12;

        if (now >= _nextBlink)
        {
            _blinkStart = now;
            _nextBlink = now.AddMilliseconds(2600 + Random.Shared.Next(3800));
            if (Random.Shared.NextDouble() < 0.3) _nextBlink = now.AddMilliseconds(400);
        }

        double blinkT = (now - _blinkStart).TotalMilliseconds;
        if (blinkT >= 0 && blinkT < 160)
        {
            double p = blinkT / 160;
            _blink = p < 0.5 ? p * 2 : (1 - p) * 2;
        }
        else
        {
            _blink = 0;
        }

        if (now >= _nextGlitch)
        {
            _glitchSeed = Random.Shared.Next();
            _glitchUntil = now.AddMilliseconds(90 + Random.Shared.Next(120));
            _nextGlitch = now.AddMilliseconds(2800 + Random.Shared.Next(5200));
        }

        bool animating = _blink > 0
                         || now < _glitchUntil
                         || _blinkStart.AddMilliseconds(180) > now;
        if (!BlinkOnly) animating |= now < _activeUntil;

        if (!animating && (now - _lastIdleRender).TotalMilliseconds < 450)
            return;

        _lastIdleRender = now;
        InvalidateVisual();
    }

    private bool TryCursorRelative(out double x, out double y)
    {
        x = y = 0;
        try
        {
            if (!GetCursorPos(out var pt)) return false;

            if (!_centerValid || ++_centerFrame > 120)
            {
                _centerFrame = 0;
                _screenCenter = PointToScreen(new Point(ActualWidth / 2, ActualHeight / 2));
                _dpiScale = VisualTreeHelper.GetDpi(this).DpiScaleX;
                _centerValid = true;
            }

            double dx = pt.X / _dpiScale - _screenCenter.X;
            double dy = pt.Y / _dpiScale - _screenCenter.Y;
            x = Math.Clamp(dx / 260.0, -1.5, 1.5);
            y = Math.Clamp(dy / 180.0, -1.5, 1.5);
            return true;
        }
        catch
        {
            return false;
        }
    }

    protected override void OnRender(DrawingContext dc)
    {
        double w = ActualWidth, h = ActualHeight;
        if (w < 12 || h < 10) return;

        // Портрет на столе должен быть реально детализированным: держим
        // ~50–65 строк глифов по высоте, а не крупную «мозаику».
        int rows = Math.Clamp((int)Math.Round(h / 12.0), 20, 64);
        double cellH = h / rows;
        double cellW = cellH * 0.62;
        int cols = Math.Max(12, (int)Math.Floor(w / cellW));
        _cellW = w / cols;
        _cellH = h / rows;
        _cols = cols;
        _rows = rows;

        EnsureBuffer(cols, rows);
        Array.Clear(_pixels!, 0, _pixels!.Length);

        double phase = (DateTime.UtcNow - _started).TotalSeconds;
        bool glitch = DateTime.UtcNow < _glitchUntil;
        int glitchRowA = glitch ? 1 + (_glitchSeed % Math.Max(1, rows - 2)) : -1;
        int glitchRowB = glitch ? 1 + ((_glitchSeed >> 8) % Math.Max(1, rows - 2)) : -1;

        for (int row = 0; row < rows; row++)
        {
            for (int col = 0; col < cols; col++)
            {
                double nx = (col + 0.5) / cols * 2 - 1;
                double ny = (row + 0.5) / rows * 2 - 1;

                double open = Math.Max(0.018, (1 - 0.64 * nx * nx) * (1 - _blink * 0.96));
                double absY = Math.Abs(ny);

                if (absY > open + 0.30) continue;

                char glyph;
                (int R, int G, int B) color;

                if (absY > open + 0.12)
                {
                    if ((col * 7 + row * 5) % 9 != 0) continue;
                    Blit(col, row, '.', (56, 12, 14));
                    continue;
                }

                if (absY > open)
                {
                    if ((col + row) % 3 != 0) continue;
                    char lash = ny < 0
                        ? (col % 2 == 0 ? '/' : '|')
                        : (col % 3 == 0 ? '\\' : '.');
                    Blit(col, row, lash, ny < 0 ? (120, 24, 26) : (82, 18, 20));
                    continue;
                }

                double iy = ny / open;
                double irisR = 0.44;
                double dx = nx - _gazeX;
                double dy = (iy - _gazeY) * 0.9;
                double r = Math.Sqrt(dx * dx + dy * dy);

                if (r < 0.14)
                {
                    glyph = RandomHash(col, row, 11) % 3 == 0 ? '@' : '#';
                    color = (7, 5, 7);
                }
                else if (r < irisR)
                {
                    double angle = Math.Atan2(dy, dx);
                    double fibers = 0.5 + 0.5 * Math.Sin(angle * 22 + phase * 1.6 + r * 55);
                    if (r > irisR - 0.055)
                    {
                        glyph = fibers > 0.5 ? '=' : '-';
                        color = (84, 16, 20);
                    }
                    else
                    {
                        glyph = fibers > 0.75 ? '#' : fibers > 0.5 ? '%' : fibers > 0.25 ? '*' : '+';
                        int g = (int)(34 + 46 * fibers);
                        color = (168 + g, 20 + g / 3, 20 + g / 3);
                    }
                }
                else
                {
                    bool vein = RandomHash(col, row, 3) % 9 == 0
                                || (absY > open * 0.72 && (col + row) % 4 == 0);
                    glyph = vein
                        ? ((col + row) % 2 == 0 ? '~' : '=')
                        : RandomHash(col, row, 5) % 4 == 0 ? ':' : '.';
                    color = vein ? (118, 26, 30) : (198, 190, 178);
                    if (iy < -0.45) color = (168, 150, 142);
                    if (Math.Abs(nx) > 0.8) color = (150, 138, 128);
                }

                double hx = nx - (_gazeX - 0.11);
                double hy = iy - (_gazeY - 0.13);
                if (hx * hx + hy * hy < 0.0018 && r < irisR)
                {
                    glyph = 'o';
                    color = (244, 240, 232);
                }

                if (glitch && (row == glitchRowA || row == glitchRowB))
                {
                    int shift = (RandomHash(col, row, _glitchSeed) % 3) - 1;
                    col = Math.Clamp(col + shift, 0, cols - 1);
                    color = (color.R, Math.Min(255, color.G + 80), Math.Min(255, color.B + 50));
                }

                Blit(col, row, glyph, color);
            }
        }

        _bitmap!.WritePixels(
            new Int32Rect(0, 0, _bufferW, _bufferH),
            _pixels!,
            _bufferW * 4,
            0);

        dc.DrawImage(_bitmap, new Rect(0, 0, w, h));
    }

    private void EnsureBuffer(int cols, int rows)
    {
        int bw = cols * MaskW;
        int bh = rows * MaskH;
        if (_bitmap is not null && _bufferW == bw && _bufferH == bh) return;

        _bufferW = bw;
        _bufferH = bh;
        _pixels = new int[bw * bh];
        _bitmap = new WriteableBitmap(bw, bh, 96, 96, PixelFormats.Bgra32, null);
    }

    private void Blit(int col, int row, char glyph, (int R, int G, int B) color)
    {
        if (_pixels is null || glyph == ' ') return;
        if (!_masks.TryGetValue(glyph, out var mask))
        {
            mask = BuildMask(glyph);
            _masks[glyph] = mask;
        }

        int baseX = col * MaskW;
        int baseY = row * MaskH;
        int argb = (255 << 24) | (color.R << 16) | (color.G << 8) | color.B;

        for (int y = 0; y < MaskH; y++)
        {
            int destRow = baseY + y;
            if (destRow < 0 || destRow >= _bufferH) continue;
            int dest = destRow * _bufferW + baseX;
            int maskRow = y * MaskW;
            for (int x = 0; x < MaskW; x++)
            {
                if (mask[maskRow + x] == 0) continue;
                int px = baseX + x;
                if (px < 0 || px >= _bufferW) continue;
                _pixels[dest + x] = argb;
            }
        }
    }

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
                24,
                Brushes.White,
                1.0);

            int pw = Math.Max(1, (int)Math.Ceiling(text.Width));
            int ph = Math.Max(1, (int)Math.Ceiling(text.Height));
            var visual = new DrawingVisual();
            using (var dc = visual.RenderOpen())
                dc.DrawText(text, new Point(0, 0));

            var bitmap = new RenderTargetBitmap(pw, ph, 96, 96, PixelFormats.Pbgra32);
            bitmap.Render(visual);

            var pixels = new byte[pw * ph * 4];
            bitmap.CopyPixels(pixels, pw * 4, 0);

            for (int y = 0; y < MaskH; y++)
            {
                int sy = Math.Min(ph - 1, y * ph / MaskH);
                for (int x = 0; x < MaskW; x++)
                {
                    int sx = Math.Min(pw - 1, x * pw / MaskW);
                    byte alpha = pixels[(sy * pw + sx) * 4 + 3];
                    mask[y * MaskW + x] = alpha > 40 ? (byte)1 : (byte)0;
                }
            }
        }
        catch { }
        return mask;
    }

    private static int RandomHash(int x, int y, int seed)
    {
        unchecked
        {
            int h = x * 374761393 + y * 668265263 + seed * 69069;
            h = (h ^ (h >> 13)) * 1274126177;
            return (h ^ (h >> 16)) & 0x7FFFFFFF;
        }
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct POINT
    {
        public int X, Y;
    }

    [DllImport("user32.dll")]
    private static extern bool GetCursorPos(out POINT point);
}
