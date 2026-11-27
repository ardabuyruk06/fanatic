using System;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace Fanatic.UI
{
    // Fanatic logosu: mat siyah yuvarlak kare üstünde geometrik "F". assets/logo.svg ile aynı geometri (100x100).
    // tools/make-icon.ps1 bu dosyayı doğrudan kullanır.
    public static class Logo
    {
        public static void Draw(Graphics g, RectangleF r, bool background)
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            float s = r.Width / 100f;
            var state = g.Save();
            g.TranslateTransform(r.X, r.Y);
            g.ScaleTransform(s, s);

            if (background)
            {
                var tile = new RectangleF(0.5f, 0.5f, 99f, 99f);
                using (var path = RoundedRect(tile, 24))
                {
                    using (var bg = new LinearGradientBrush(tile, Color.FromArgb(0x1A, 0x1A, 0x1C), Color.FromArgb(0x0A, 0x0A, 0x0B), 90f))
                        g.FillPath(bg, path);
                    using (var edge = new Pen(Color.FromArgb(0x2E, 0x2E, 0x32), 1.2f))
                        g.DrawPath(edge, path);
                }
            }

            using (var f = LetterF())
            using (var brush = new SolidBrush(Color.FromArgb(0xE4, 0xE4, 0xE6)))
                g.FillPath(brush, f);

            g.Restore(state);
        }

        // Kalın geometrik F: gövde + üst kol + kısa orta kol, köşeleri hafif yuvarlatılmış.
        static GraphicsPath LetterF()
        {
            var p = new GraphicsPath();
            p.AddPath(RoundedRect(new RectangleF(33, 24, 13, 52), 3), false);
            p.AddPath(RoundedRect(new RectangleF(33, 24, 36, 13), 3), false);
            p.AddPath(RoundedRect(new RectangleF(33, 45, 28, 12), 3), false);
            p.FillMode = FillMode.Winding;
            return p;
        }

        public static GraphicsPath RoundedRect(RectangleF r, float radius)
        {
            var p = new GraphicsPath();
            float d = Math.Max(1f, Math.Min(radius * 2, Math.Min(r.Width, r.Height)));
            p.AddArc(r.X, r.Y, d, d, 180, 90);
            p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            p.CloseFigure();
            return p;
        }
    }
}
