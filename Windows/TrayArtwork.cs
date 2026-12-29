using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;

namespace FreeDisplay
{
    public enum TrayIconStyle { Monitor, Sun, Half, Color }

    internal static class TrayArtwork
    {
        internal static Bitmap Render(TrayIconStyle style, int size)
        {
            var image = new Bitmap(size, size, PixelFormat.Format32bppArgb);
            using (var g = Graphics.FromImage(image))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.PixelOffsetMode = PixelOffsetMode.Half;
                float unit = size / 16f;
                if (style == TrayIconStyle.Monitor || style == TrayIconStyle.Color)
                {
                    bool color = style == TrayIconStyle.Color;
                    if (color)
                    {
                        var area = new Rectangle(0, 0, size, size);
                        using (var fill = new LinearGradientBrush(area, Color.FromArgb(45, 192, 204),
                            Color.FromArgb(31, 77, 177), 65f))
                        using (var tile = Rounded(area, 4 * unit))
                            g.FillPath(fill, tile);
                    }
                    Monitor(g, size, color);
                }
                else
                {
                    g.ScaleTransform(unit, unit);
                    using (var pen = new Pen(Color.White, size == 16 ? 1.55f : 1.3f))
                    {
                        if (style == TrayIconStyle.Sun)
                        {
                            g.DrawEllipse(pen, 4, 4, 8, 8);
                            pen.StartCap = pen.EndCap = LineCap.Round;
                            for (int i = 0; i < 8; i++)
                            {
                                float x = (float)Math.Cos(i * Math.PI / 4), y = (float)Math.Sin(i * Math.PI / 4);
                                g.DrawLine(pen, 8 + 6*x, 8 + 6*y, 8 + 7.3f*x, 8 + 7.3f*y);
                            }
                        }
                        else
                        {
                            g.FillPie(Brushes.White, 1, 1, 14, 14, 90, 180);
                            g.DrawEllipse(pen, 1, 1, 14, 14);
                        }
                    }
                }
            }
            return image;
        }

        static void Monitor(Graphics g, int size, bool tile)
        {
            // Snap edges to pixels. Center the entire silhouette, including the foot.
            int inset = tile ? (int)Math.Round(size / 12.0) : size / 32;
            int top = (int)Math.Round(size / (tile ? 8.0 : 16.0));
            int line = Math.Max(1, (int)Math.Round(size / 13.0));
            int stem = Math.Max(2, size / 8);
            int bottom = size - top - line;
            var screen = new Rectangle(inset, top, size - 2 * inset, bottom - stem - top);
            using (var outline = Rounded(screen, 1.8f * line))
            {
                screen.Inflate(-line, -line);
                using (var inside = Rounded(screen, .8f * line)) outline.AddPath(inside, false);
                g.FillPath(Brushes.White, outline);
            }
            g.FillRectangle(Brushes.White, size / 2 - line, bottom - stem, 2 * line, stem);
            int foot = (int)Math.Round(size * (tile ? .19 : .25));
            g.FillRectangle(Brushes.White, size / 2 - foot, bottom, 2 * foot, line);
        }

        static GraphicsPath Rounded(Rectangle rect, float radius)
        {
            var path = new GraphicsPath();
            float d = Math.Min(2 * radius, Math.Min(rect.Width, rect.Height));
            path.AddArc(rect.Left, rect.Top, d, d, 180, 90);
            path.AddArc(rect.Right - d, rect.Top, d, d, 270, 90);
            path.AddArc(rect.Right - d, rect.Bottom - d, d, d, 0, 90);
            path.AddArc(rect.Left, rect.Bottom - d, d, d, 90, 90);
            path.CloseFigure();
            return path;
        }

        internal static Icon CreateIcon(TrayIconStyle style, int size)
        {
            using (var bitmap = Render(style, size))
            using (var stream = new MemoryStream())
            {
                // Loading the PNG directly preserves translucent edges on the
                // smallest tray glyphs, particularly the sun's fine rays.
                bitmap.Save(stream, ImageFormat.Png);
                IntPtr handle = CreateIconFromResourceEx(stream.GetBuffer(), (int)stream.Length,
                    true, 0x00030000, size, size, 0);
                if (handle == IntPtr.Zero) handle = bitmap.GetHicon();
                try { return (Icon)Icon.FromHandle(handle).Clone(); }
                finally { DestroyIcon(handle); }
            }
        }

        [DllImport("user32.dll")]
        static extern IntPtr CreateIconFromResourceEx(byte[] data, int length, bool icon, uint version,
            int width, int height, uint flags);
        [DllImport("user32.dll")]
        static extern bool DestroyIcon(IntPtr icon);
    }
}
