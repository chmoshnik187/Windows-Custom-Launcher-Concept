namespace DotShell.Island.Wpf.Controls;

using System.Globalization;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

/// <summary>
/// Общий рендер ASCII-глаза в массив пикселей. Используется и WPF-контролом,
/// и нативным layered-оверлеем на рабочем столе: WPF перерисовка большого
/// виджета стоит целого ядра, а нативный оверлей обновляется дёшево.
/// </summary>
public static class FamiliarEyeRenderer
{
    public const int MaskW = 8;
    public const int MaskH = 12;

    private static readonly Dictionary<char, byte[]> Masks = new();

    public static void Render(
        int[] pixels, int bw, int bh,
        int cols, int rows,
        double gazeX, double gazeY,
        double blink, double phase,
        bool glitch, int glitchSeed)
    {
        Array.Clear(pixels, 0, pixels.Length);

        int glitchRowA = glitch ? 1 + (glitchSeed % Math.Max(1, rows - 2)) : -1;
        int glitchRowB = glitch ? 1 + ((glitchSeed >> 8) % Math.Max(1, rows - 2)) : -1;

        for (int row = 0; row < rows; row++)
        {
            for (int col = 0; col < cols; col++)
            {
                double nx = (col + 0.5) / cols * 2 - 1;
                double ny = (row + 0.5) / rows * 2 - 1;

                double open = Math.Max(0.018, (1 - 0.64 * nx * nx) * (1 - blink * 0.96));
                double absY = Math.Abs(ny);

                if (absY > open + 0.30) continue;

                char glyph;
                (int R, int G, int B) color;

                if (absY > open + 0.12)
                {
                    if ((col * 7 + row * 5) % 9 != 0) continue;
                    Blit(pixels, bw, bh, cols, rows, col, row, '.', (56, 12, 14));
                    continue;
                }

                if (absY > open)
                {
                    if ((col + row) % 3 != 0) continue;
                    char lash = ny < 0
                        ? (col % 2 == 0 ? '/' : '|')
                        : (col % 3 == 0 ? '\\' : '.');
                    Blit(pixels, bw, bh, cols, rows, col, row, lash, ny < 0 ? (120, 24, 26) : (82, 18, 20));
                    continue;
                }

                double iy = ny / open;
                double iyNorm = iy;

                // Белок
                double sx = nx / 0.92;
                double sy = iy / 0.92;
                double scleraR = Math.Sqrt(sx * sx + sy * sy);

                double irisR = 0.43;
                double dx = nx - gazeX;
                double dy = (iy - gazeY) * 0.9;
                double r = Math.Sqrt(dx * dx + dy * dy);

                if (r < 0.13)
                {
                    glyph = RandomHash(col, row, 11) % 3 == 0 ? '@' : '#';
                    color = (7, 5, 7);
                }
                else if (r < irisR)
                {
                    double angle = Math.Atan2(dy, dx);
                    double fibers = 0.5 + 0.5 * Math.Sin(angle * 24 + phase * 1.8 + r * 70);
                    double fibers2 = 0.5 + 0.5 * Math.Sin(angle * 7 - phase * 0.7 + r * 18);
                    if (r > irisR - 0.055)
                    {
                        glyph = fibers > 0.5 ? '=' : '-';
                        color = (82, 14, 18);
                    }
                    else
                    {
                        glyph = fibers > 0.78 ? '#' : fibers > 0.55 ? '%' : fibers > 0.3 ? '*' : fibers2 > 0.6 ? '+' : '=';
                        int g = (int)(30 + 55 * fibers);
                        color = (150 + g, 16 + g / 3, 16 + g / 3);
                    }
                }
                else
                {
                    bool vein = RandomHash(col, row, 3) % 8 == 0
                                || (absY > open * 0.72 && (col + row) % 4 == 0);
                    glyph = vein
                        ? ((col + row) % 2 == 0 ? '~' : '=')
                        : RandomHash(col, row, 5) % 4 == 0 ? ':' : '.';
                    color = vein ? (120, 24, 30) : (186, 178, 166);
                    if (iyNorm < -0.45) color = (150, 132, 126);
                    else if (scleraR > 0.9) color = (110, 100, 96);
                }

                double hx = nx - (gazeX - 0.11);
                double hy = iy - (gazeY - 0.13);
                if (hx * hx + hy * hy < 0.0018 && r < irisR)
                {
                    glyph = 'o';
                    color = (244, 240, 232);
                }

                if (glitch && (row == glitchRowA || row == glitchRowB))
                {
                    int shift = (RandomHash(col, row, glitchSeed) % 3) - 1;
                    col = Math.Clamp(col + shift, 0, cols - 1);
                    color = (color.R, Math.Min(255, color.G + 80), Math.Min(255, color.B + 50));
                }

                Blit(pixels, bw, bh, cols, rows, col, row, glyph, color);
            }
        }
    }

    private static void Blit(int[] pixels, int bw, int bh, int cols, int rows,
        int col, int row, char glyph, (int R, int G, int B) color)
    {
        if (glyph == ' ') return;
        if (!Masks.TryGetValue(glyph, out var mask))
        {
            mask = BuildMask(glyph);
            Masks[glyph] = mask;
        }

        int baseX = col * MaskW;
        int baseY = row * MaskH;
        int argb = (255 << 24) | (color.R << 16) | (color.G << 8) | color.B;

        for (int y = 0; y < MaskH; y++)
        {
            int destRow = baseY + y;
            if (destRow < 0 || destRow >= bh) continue;
            int dest = destRow * bw + baseX;
            int maskRow = y * MaskW;
            for (int x = 0; x < MaskW; x++)
            {
                if (mask[maskRow + x] == 0) continue;
                int px = baseX + x;
                if (px < 0 || px >= bw) continue;
                pixels[dest + x] = argb;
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

    private static int RandomHash(int x, int y, int seed)
    {
        unchecked
        {
            int h = x * 374761393 + y * 668265263 + seed * 69069;
            h = (h ^ (h >> 13)) * 1274126177;
            return (h ^ (h >> 16)) & 0x7FFFFFFF;
        }
    }
}
