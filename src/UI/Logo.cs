using System;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace Pervane.UI
{
    // Pervane logosu: koyu yuvarlak kare üstünde üç turuncu kanat. assets/logo.svg ile aynı geometri.
    // tools/make-icon.ps1 bu dosyayı doğrudan kullanır.
    public static class Logo
    {
        public static void Draw(Graphics g, RectangleF r, bool background)
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            float s = r.Width / 100f;

            if (background)
            {
                using (var path = RoundedRect(r, 22 * s))
                using (var bg = new LinearGradientBrush(r, Color.FromArgb(0x2A, 0x2E, 0x38), Color.FromArgb(0x14, 0x16, 0x1A), 90f))
                    g.FillPath(bg, path);
            }

            var state = g.Save();
            g.TranslateTransform(r.X, r.Y);
            g.ScaleTransform(s, s);

            using (var blade = new GraphicsPath())
            using (var brush = new LinearGradientBrush(new RectangleF(35, 10, 40, 45), Color.FromArgb(0xFF, 0x9A, 0x4D), Color.FromArgb(0xFF, 0x5A, 0x0A), 90f))
            {
                blade.AddBezier(50f, 50f, 64.7f, 41.6f, 68.9f, 20.6f, 56.3f, 14.3f);
                blade.AddBezier(56.3f, 14.3f, 45.8f, 12.2f, 39.5f, 35.3f, 50f, 50f);
                blade.CloseFigure();
                for (int i = 0; i < 3; i++)
                {
                    var m = new Matrix();
                    m.RotateAt(i * 120f, new PointF(50f, 50f));
                    using (var p = (GraphicsPath)blade.Clone())
                    {
                        p.Transform(m);
                        g.FillPath(brush, p);
                    }
                    m.Dispose();
                }
            }

            using (var hub = new SolidBrush(Color.FromArgb(0x14, 0x16, 0x1A)))
                g.FillEllipse(hub, 42f, 42f, 16f, 16f);
            using (var ring = new Pen(Color.FromArgb(0xFF, 0x6A, 0x1A), 3.2f))
                g.DrawEllipse(ring, 43.6f, 43.6f, 12.8f, 12.8f);

            g.Restore(state);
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
