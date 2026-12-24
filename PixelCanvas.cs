using System.Drawing.Imaging;
using System.Runtime.InteropServices;

namespace PixelToad;

/// <summary>
/// Fast 32bpp premultiplied ARGB pixel buffer for crisp pixel-art rendering
/// compatible with Win32 UpdateLayeredWindow (AC_SRC_ALPHA).
/// </summary>
internal sealed class PixelCanvas : IDisposable
{
    public int Width { get; }
    public int Height { get; }
    private readonly int[] _pixels;
    private readonly GCHandle _handle;
    private readonly Bitmap _bitmap;

    public PixelCanvas(int width, int height)
    {
        Width = width;
        Height = height;
        _pixels = new int[width * height];
        _handle = GCHandle.Alloc(_pixels, GCHandleType.Pinned);
        _bitmap = new Bitmap(width, height, width * 4, PixelFormat.Format32bppPArgb, _handle.AddrOfPinnedObject());
    }

    public Bitmap Bitmap => _bitmap;

    public void Clear()
    {
        Array.Clear(_pixels, 0, _pixels.Length);
    }

    public void Clear(Color color)
    {
        int p = Premultiply(color);
        Array.Fill(_pixels, p);
    }

    public void FillRect(int x, int y, int w, int h, Color color)
    {
        if (color.A == 0 || w <= 0 || h <= 0) return;

        int x0 = Math.Max(0, x);
        int y0 = Math.Max(0, y);
        int x1 = Math.Min(Width, x + w);
        int y1 = Math.Min(Height, y + h);
        if (x0 >= x1 || y0 >= y1) return;

        if (color.A == 255)
        {
            int p = unchecked((int)(0xFF000000u | ((uint)color.R << 16) | ((uint)color.G << 8) | color.B));
            for (int row = y0; row < y1; row++)
            {
                int offset = row * Width + x0;
                int count = x1 - x0;
                for (int i = 0; i < count; i++)
                    _pixels[offset + i] = p;
            }
        }
        else
        {
            int sa = color.A;
            int invSa = 255 - sa;
            int sr = (color.R * sa + 127) / 255;
            int sg = (color.G * sa + 127) / 255;
            int sb = (color.B * sa + 127) / 255;

            for (int row = y0; row < y1; row++)
            {
                int offset = row * Width + x0;
                int count = x1 - x0;
                for (int i = 0; i < count; i++)
                {
                    int dst = _pixels[offset + i];
                    int da = (dst >> 24) & 0xFF;
                    int dr = (dst >> 16) & 0xFF;
                    int dg = (dst >> 8) & 0xFF;
                    int db = dst & 0xFF;

                    int oa = sa + (da * invSa + 127) / 255;
                    int or_ = sr + (dr * invSa + 127) / 255;
                    int og = sg + (dg * invSa + 127) / 255;
                    int ob = sb + (db * invSa + 127) / 255;

                    _pixels[offset + i] = (oa << 24) | (or_ << 16) | (og << 8) | ob;
                }
            }
        }
    }

    /// <summary>
    /// Draws a crisp pixel-art frog tongue snapped to the pixel scale grid,
    /// complete with dark outline, coral-pink core, light highlight, and a bulbous sticky tip.
    /// </summary>
    public void DrawPixelTongue(int startX, int startY, int endX, int endY, int scale)
    {
        Color outline = Color.FromArgb(255, 132, 26, 62);
        Color body = Color.FromArgb(255, 244, 96, 142);
        Color highlight = Color.FromArgb(255, 255, 162, 192);

        // Snap endpoints to logical pixel grid
        int gx0 = startX / scale;
        int gy0 = startY / scale;
        int gx1 = endX / scale;
        int gy1 = endY / scale;

        var points = new List<(int x, int y)>();
        int dx = Math.Abs(gx1 - gx0);
        int dy = Math.Abs(gy1 - gy0);
        int sx = gx0 < gx1 ? 1 : -1;
        int sy = gy0 < gy1 ? 1 : -1;
        int err = dx - dy;

        int cx = gx0;
        int cy = gy0;
        while (true)
        {
            points.Add((cx, cy));
            if (cx == gx1 && cy == gy1) break;
            int e2 = 2 * err;
            if (e2 > -dy) { err -= dy; cx += sx; }
            if (e2 < dx) { err += dx; cy += sy; }
        }

        // Pass 1: Dark outline around tongue shaft
        foreach (var (px, py) in points)
        {
            FillRect((px - 1) * scale, py * scale, scale * 3, scale, outline);
            FillRect(px * scale, (py - 1) * scale, scale, scale * 3, outline);
        }

        // Tip outline (bulbous 3x3 cross/rounded tip)
        FillRect((gx1 - 2) * scale, (gy1 - 1) * scale, scale * 5, scale * 3, outline);
        FillRect((gx1 - 1) * scale, (gy1 - 2) * scale, scale * 3, scale * 5, outline);

        // Pass 2: Main bright pink tongue shaft
        foreach (var (px, py) in points)
        {
            FillRect(px * scale, py * scale, scale, scale, body);
        }

        // Pass 3: Bulbous sticky tip fill + highlight glint
        FillRect((gx1 - 1) * scale, (gy1 - 1) * scale, scale * 3, scale * 3, body);
        FillRect((gx1 - 1) * scale, (gy1 - 1) * scale, scale, scale, highlight);

        // Pass 4: Subtle highlight along every other pixel of the shaft
        for (int i = 1; i < points.Count - 1; i += 2)
        {
            var (px, py) = points[i];
            FillRect(px * scale, py * scale, scale, Math.Max(1, scale / 2), highlight);
        }
    }

    public Bitmap ToBitmapCopy()
    {
        return (Bitmap)_bitmap.Clone();
    }

    private static int Premultiply(Color c)
    {
        int a = c.A;
        int r = (c.R * a + 127) / 255;
        int g = (c.G * a + 127) / 255;
        int b = (c.B * a + 127) / 255;
        return (a << 24) | (r << 16) | (g << 8) | b;
    }

    public void Dispose()
    {
        _bitmap.Dispose();
        if (_handle.IsAllocated)
            _handle.Free();
    }
}
