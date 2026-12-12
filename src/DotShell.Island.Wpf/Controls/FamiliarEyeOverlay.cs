namespace DotShell.Island.Wpf.Controls;

using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;

/// <summary>
/// Нативный layered-оверлей с живым ASCII-глазом поверх виджета-портрета.
///
/// Зачем отдельное окно: перерисовка большого WPF-виджета в layered-режиме
/// стоит целого ядра, а UpdateLayeredWindow с готовым DIB обновляется дёшево.
/// Окно клики пропускает (WS_EX_TRANSPARENT) и не забирает фокус.
/// </summary>
public sealed class FamiliarEyeOverlay : IDisposable
{
    private const int WS_POPUP = unchecked((int)0x80000000);
    private const int WS_EX_LAYERED = 0x00080000;
    private const int WS_EX_TRANSPARENT = 0x00000020;
    private const int WS_EX_NOACTIVATE = 0x08000000;
    private const int WS_EX_TOOLWINDOW = 0x00000080;
    private const uint ULW_ALPHA = 0x00000002;
    private const int SWP_NOACTIVATE = 0x0010;

    private readonly Window _owner;
    private HwndSource? _source;
    private DispatcherTimer? _timer;
    private IntPtr _hwnd;
    private IntPtr _memDc;
    private IntPtr _dib;
    private IntPtr _bits;
    private int[] _pixels = Array.Empty<int>();
    private int _pxW;
    private int _pxH;
    private int _cols;
    private int _rows;

    private double _gazeX, _gazeY, _targetGazeX, _targetGazeY;
    private DateTime _nextBlink = DateTime.UtcNow.AddSeconds(2.5);
    private DateTime _blinkStart;
    private double _blink;
    private DateTime _nextGlitch = DateTime.UtcNow.AddSeconds(4);
    private DateTime _glitchUntil;
    private int _glitchSeed;
    private DateTime _nextSaccade = DateTime.UtcNow.AddMilliseconds(900);
    private Point _lastCursor;
    private DateTime _started = DateTime.UtcNow;
    private int _ticks;
    private readonly System.Diagnostics.Stopwatch _tickWatch = new();

    public FamiliarEyeOverlay(Window owner)
    {
        _owner = owner;
        _owner.LocationChanged += (_, _) => SyncBounds();
        _owner.SizeChanged += (_, _) => SyncBounds();
        _owner.IsVisibleChanged += (_, _) =>
        {
            if (_owner.IsVisible) { Show(); SyncBounds(); }
            else Hide();
        };
        _owner.Closed += (_, _) => Dispose();
    }

    public void Start()
    {
        if (_source is not null) { SyncBounds(); return; }

        var parameters = new HwndSourceParameters("DotShell Familiar Eye")
        {
            WindowStyle = WS_POPUP,
            ExtendedWindowStyle = WS_EX_LAYERED | WS_EX_TRANSPARENT | WS_EX_NOACTIVATE | WS_EX_TOOLWINDOW,
            Width = 400,
            Height = 300,
            PositionX = -32000,
            PositionY = -32000,
        };

        _source = new HwndSource(parameters) { RootVisual = null };
        _hwnd = _source.Handle;
        if (_hwnd == IntPtr.Zero) return;

        SetWindowLongPtr(_hwnd, -20, (IntPtr)(WS_EX_LAYERED | WS_EX_TRANSPARENT | WS_EX_NOACTIVATE | WS_EX_TOOLWINDOW));

        if (!string.Equals(Environment.GetEnvironmentVariable("DOTSHELL_OVERLAY_NOANIM"), "1", StringComparison.Ordinal))
        {
            _timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(1000) };
            _timer.Tick += (_, _) => Tick();
            _timer.Start();
        }

        SyncBounds();
    }

    public void Hide()
    {
        if (_hwnd != IntPtr.Zero) ShowWindow(_hwnd, 0);
    }

    public void Show()
    {
        if (_hwnd == IntPtr.Zero) return;
        ShowWindow(_hwnd, 4); // SW_SHOWNOACTIVATE
        SyncBounds();
    }

    private void SyncBounds()
    {
        if (_hwnd == IntPtr.Zero || !_owner.IsVisible) return;

        try
        {
            var ownerHwnd = new WindowInteropHelper(_owner).Handle;
            if (ownerHwnd == IntPtr.Zero) return;

            double w = _owner.ActualWidth - 16;
            double h = _owner.ActualHeight - 56;
            if (w < 80 || h < 60) { Hide(); return; }

            var topLeft = _owner.PointToScreen(new Point(8, 8));
            var dpi = VisualTreeHelper.GetDpi(_owner);
            int px = (int)Math.Round(topLeft.X);
            int py = (int)Math.Round(topLeft.Y);
            int pw = (int)Math.Round(w * dpi.DpiScaleX);
            int ph = (int)Math.Round(h * dpi.DpiScaleY);

            if (pw != _pxW || ph != _pxH)
            {
                Resize(pw, ph);
            }

            SetWindowPos(_hwnd, ownerHwnd, px, py, pw, ph, SWP_NOACTIVATE);
            ShowWindow(_hwnd, 4);
        }
        catch
        {
            // Виджет мог закрыться между событиями — оверлей просто ждёт.
        }
    }

    private void Resize(int width, int height)
    {
        ReleaseBuffer();
        _pxW = Math.Max(32, width);
        _pxH = Math.Max(32, height);
        _pixels = new int[_pxW * _pxH];

        _rows = Math.Clamp((int)Math.Round(_pxH / 12.0), 18, 64);
        double cellH = (double)_pxH / _rows;
        double cellW = cellH * 0.62;
        _cols = Math.Max(12, (int)Math.Floor(_pxW / cellW));

        var bmi = new BITMAPINFO
        {
            bmiHeader = new BITMAPINFOHEADER
            {
                biSize = Marshal.SizeOf<BITMAPINFOHEADER>(),
                biWidth = _pxW,
                biHeight = -_pxH,
                biPlanes = 1,
                biBitCount = 32,
                biCompression = 0,
            },
        };

        _memDc = CreateCompatibleDC(IntPtr.Zero);
        _dib = CreateDIBSection(_memDc, ref bmi, 0, out _bits, IntPtr.Zero, 0);
        SelectObject(_memDc, _dib);
    }

    private void Tick()
    {
        _tickWatch.Restart();
        if (_hwnd == IntPtr.Zero || _pxW == 0) return;

        var now = DateTime.UtcNow;
        if (!GetCursorPos(out var cursor)) return;
        int dx = (int)(cursor.X - _lastCursor.X);
        int dy = (int)(cursor.Y - _lastCursor.Y);
        _lastCursor = new Point(cursor.X, cursor.Y);

        if (dx * dx + dy * dy > 4)
        {
            _targetGazeX = Math.Clamp(dx / 40.0, -0.22, 0.22);
            _targetGazeY = Math.Clamp(dy / 40.0, -0.16, 0.16);
        }

        if (now >= _nextSaccade)
        {
            _nextSaccade = now.AddMilliseconds(600 + Random.Shared.Next(1400));
            _targetGazeX += (Random.Shared.NextDouble() - 0.5) * 0.05;
            _targetGazeY += (Random.Shared.NextDouble() - 0.5) * 0.04;
        }

        _gazeX += (_targetGazeX - _gazeX) * 0.10;
        _gazeY += (_targetGazeY - _gazeY) * 0.10;

        if (now >= _nextBlink)
        {
            _blinkStart = now;
            _nextBlink = now.AddMilliseconds(2600 + Random.Shared.Next(3800));
            if (Random.Shared.NextDouble() < 0.3) _nextBlink = now.AddMilliseconds(400);
        }

        double blinkT = (now - _blinkStart).TotalMilliseconds;
        _blink = blinkT >= 0 && blinkT < 160
            ? (blinkT / 160 < 0.5 ? blinkT / 160 * 2 : (1 - blinkT / 160) * 2)
            : 0;

        if (now >= _nextGlitch)
        {
            _glitchSeed = Random.Shared.Next();
            _glitchUntil = now.AddMilliseconds(90 + Random.Shared.Next(120));
            _nextGlitch = now.AddMilliseconds(2800 + Random.Shared.Next(5200));
        }

        FamiliarEyeRenderer.Render(
            _pixels, _pxW, _pxH, _cols, _rows,
            _gazeX, _gazeY, _blink,
            (now - _started).TotalSeconds,
            now < _glitchUntil, _glitchSeed);

        Marshal.Copy(_pixels, 0, _bits, _pixels.Length);
        UpdateWindow();

        _ticks++;
        if (_ticks % 5 == 0)
        {
            _tickWatch.Stop();
            DotShell.Island.Wpf.Log.Info($"eye overlay tick {_tickWatch.ElapsedMilliseconds} ms {_pxW}x{_pxH}");
        }
    }

    private void UpdateWindow()
    {
        try
        {
            var screenDc = GetDC(IntPtr.Zero);
            var dst = new POINT { X = 0, Y = 0 };
            var src = new POINT { X = 0, Y = 0 };
            var size = new SIZE { CX = _pxW, CY = _pxH };
            var blend = new BLENDFUNCTION
            {
                BlendOp = 0,
                BlendFlags = 0,
                SourceConstantAlpha = 255,
                AlphaFormat = 1, // AC_SRC_ALPHA
            };

            GetWindowRect(_hwnd, out var rect);
            dst.X = rect.Left;
            dst.Y = rect.Top;

            UpdateLayeredWindow(_hwnd, screenDc, ref dst, ref size, _memDc, ref src, 0, ref blend, ULW_ALPHA);
            ReleaseDC(IntPtr.Zero, screenDc);
        }
        catch { }
    }

    public void Dispose()
    {
        try { _timer?.Stop(); } catch { }
        _timer = null;
        try { _source?.Dispose(); } catch { }
        _source = null;
        _hwnd = IntPtr.Zero;
        ReleaseBuffer();
    }

    private void ReleaseBuffer()
    {
        try { if (_dib != IntPtr.Zero) DeleteObject(_dib); } catch { }
        try { if (_memDc != IntPtr.Zero) DeleteDC(_memDc); } catch { }
        _dib = IntPtr.Zero;
        _memDc = IntPtr.Zero;
        _bits = IntPtr.Zero;
        _pixels = Array.Empty<int>();
        _pxW = _pxH = 0;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct POINT { public int X, Y; }

    [StructLayout(LayoutKind.Sequential)]
    private struct SIZE { public int CX, CY; }

    [StructLayout(LayoutKind.Sequential)]
    private struct BLENDFUNCTION
    {
        public byte BlendOp;
        public byte BlendFlags;
        public byte SourceConstantAlpha;
        public byte AlphaFormat;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct RECT { public int Left, Top, Right, Bottom; }

    [StructLayout(LayoutKind.Sequential)]
    private struct BITMAPINFOHEADER
    {
        public int biSize;
        public int biWidth;
        public int biHeight;
        public short biPlanes;
        public short biBitCount;
        public int biCompression;
        public int biSizeImage;
        public int biXPelsPerMeter;
        public int biYPelsPerMeter;
        public int biClrUsed;
        public int biClrImportant;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct BITMAPINFO
    {
        public BITMAPINFOHEADER bmiHeader;
        public uint bmiColors;
    }

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern IntPtr FindWindow(string? cls, string? title);

    [DllImport("user32.dll")]
    private static extern bool GetCursorPos(out POINT point);

    [DllImport("user32.dll")]
    private static extern bool GetWindowRect(IntPtr hwnd, out RECT rect);

    [DllImport("user32.dll")]
    private static extern bool SetWindowPos(IntPtr hwnd, IntPtr insertAfter, int x, int y, int cx, int cy, uint flags);

    [DllImport("user32.dll")]
    private static extern bool ShowWindow(IntPtr hwnd, int cmd);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern IntPtr SetWindowLongPtr(IntPtr hwnd, int index, IntPtr value);

    [DllImport("user32.dll")]
    private static extern IntPtr GetDC(IntPtr hwnd);

    [DllImport("user32.dll")]
    private static extern int ReleaseDC(IntPtr hwnd, IntPtr dc);

    [DllImport("gdi32.dll")]
    private static extern IntPtr CreateCompatibleDC(IntPtr dc);

    [DllImport("gdi32.dll")]
    private static extern bool DeleteDC(IntPtr dc);

    [DllImport("gdi32.dll")]
    private static extern IntPtr CreateDIBSection(IntPtr dc, ref BITMAPINFO bmi, uint usage, out IntPtr bits, IntPtr section, uint offset);

    [DllImport("gdi32.dll")]
    private static extern IntPtr SelectObject(IntPtr dc, IntPtr obj);

    [DllImport("gdi32.dll")]
    private static extern bool DeleteObject(IntPtr obj);

    [DllImport("user32.dll")]
    private static extern bool UpdateLayeredWindow(
        IntPtr hwnd, IntPtr screenDc, ref POINT dst, ref SIZE size,
        IntPtr srcDc, ref POINT src, int colorKey, ref BLENDFUNCTION blend, uint flags);
}
