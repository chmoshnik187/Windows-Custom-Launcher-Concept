namespace DotShell.Island.Wpf;

using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using DotShell.Core;
using DotShell.Island.Wpf.Controls;
using System.Runtime.InteropServices;

/// <summary>
/// Большое окно фамильяра: детализированный ASCII-глаз в полный размер.
/// Открывается из меню острова, перетаскивается за фон, закрывается ESC.
/// </summary>
public sealed class FamiliarWindow : Window
{
    private static FamiliarWindow? _open;

    [DllImport("dwmapi.dll")]
    private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int value, int size);

    public static void Toggle()
    {
        if (_open is not null)
        {
            _open.Close();
            return;
        }

        _open = new FamiliarWindow();
        _open.Show();
    }

    private FamiliarWindow()
    {
        Title = "DotShell — фамильяр";
        WindowStyle = WindowStyle.None;
        AllowsTransparency = false;
        Background = new SolidColorBrush(Color.FromRgb(0x0B, 0x0B, 0x0E));
        ShowInTaskbar = false;
        Topmost = true;
        ResizeMode = ResizeMode.NoResize;
        WindowStartupLocation = WindowStartupLocation.CenterScreen;
        Width = 720;
        Height = 470;

        var accent = ColorPalette.Accent;

        var caption = new TextBlock
        {
            Text = "ФАМИЛЬЯР · ASCII EYE",
            FontFamily = new FontFamily("Bahnschrift"),
            FontSize = 11,
            FontWeight = FontWeights.SemiBold,
            Foreground = new SolidColorBrush(Color.FromRgb(0xEC, 0xEC, 0xF2)),
            Margin = new Thickness(2, 0, 0, 0),
        };

        var hint = new TextBlock
        {
            Text = "ESC — закрыть",
            FontFamily = new FontFamily("Bahnschrift"),
            FontSize = 9,
            Foreground = new SolidColorBrush(Color.FromRgb(0x7E, 0x7E, 0x8A)),
            HorizontalAlignment = HorizontalAlignment.Right,
        };

        var header = new Grid { Margin = new Thickness(0, 0, 0, 6) };
        header.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        header.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        header.Children.Add(caption);
        Grid.SetColumn(hint, 1);
        header.Children.Add(hint);

        var eye = new FamiliarEye
        {
            Width = 640,
            Height = 360,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
            IsHitTestVisible = false,
            BlinkOnly = true,
            Animate = false,
        };

        var root = new Border
        {
            CornerRadius = new CornerRadius(20),
            Background = new SolidColorBrush(Color.FromArgb(0xF7, 0x0A, 0x0A, 0x0D)),
            BorderThickness = new Thickness(1),
            BorderBrush = new SolidColorBrush(Color.FromArgb(0x30, accent.R, accent.G, accent.B)),
            Padding = new Thickness(22, 18, 22, 16),
        };

        var stack = new StackPanel();
        stack.Children.Add(header);
        stack.Children.Add(eye);
        root.Child = stack;

        root.MouseLeftButtonDown += (_, e) =>
        {
            if (e.ChangedButton == MouseButton.Left)
            {
                try { DragMove(); } catch { }
            }
        };

        Content = root;

        SourceInitialized += (_, _) =>
        {
            try
            {
                var hwnd = new System.Windows.Interop.WindowInteropHelper(this).Handle;
                int round = 2; // DWMWCP_ROUND
                DwmSetWindowAttribute(hwnd, 33, ref round, sizeof(int));
                int dark = 1;
                DwmSetWindowAttribute(hwnd, 20, ref dark, sizeof(int));
            }
            catch { }
        };

        PreviewKeyDown += (_, e) =>
        {
            if (e.Key == Key.Escape) Close();
        };

        Closed += (_, _) =>
        {
            if (ReferenceEquals(_open, this)) _open = null;
        };
    }
}
