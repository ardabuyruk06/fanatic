using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace Fanatic.UI
{
    // Sol menü öğesi: "01  FAN" — seçiliyken solda beyaz çizgi.
    class NavItem : Control
    {
        readonly string number;
        bool hover, selected;
        public bool Selected { get { return selected; } set { selected = value; Invalidate(); } }

        public NavItem(string number, string text)
        {
            this.number = number;
            Text = text;
            Cursor = Cursors.Hand;
            Height = Theme.S(52);
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
        }

        protected override void OnMouseEnter(EventArgs e) { hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { hover = false; Invalidate(); base.OnMouseLeave(e); }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.Clear(selected ? Theme.Panel2 : hover ? Theme.Mix(Theme.Rail, Theme.Panel2, 0.6f) : Theme.Rail);
            Theme.Prepare(g);
            if (selected)
                using (var b = new SolidBrush(Theme.Signal)) g.FillRectangle(b, 0, 0, Theme.S(3), Height);
            var color = selected ? Theme.Text : Theme.Muted;
            TextRenderer.DrawText(g, number, Theme.MonoSmall, new Rectangle(Theme.S(26), 0, Theme.S(30), Height), selected ? Theme.Signal : Theme.Dim, TextFormatFlags.VerticalCenter);
            TextRenderer.DrawText(g, Text.ToUpper(Theme.Turkish), Theme.Caps, new Rectangle(Theme.S(60), 0, Width, Height), color, TextFormatFlags.VerticalCenter);
        }
    }

    // Araç göstergesi gibi devir kadranı: 240°'lik yay, 1000 RPM'de bir çentik, oturum zirvesi işareti.
    class RpmGauge : Control
    {
        public string Title = "";
        public Color Accent = Theme.Accent;
        int rpm = -1, peak = -1, temp = -1;
        float shown;   // yumuşak geçiş için gösterilen değer

        readonly Timer anim = new Timer { Interval = 33 };

        public RpmGauge()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
            BackColor = Theme.Panel;
            anim.Tick += delegate
            {
                float target = Math.Max(0, rpm);
                shown += (target - shown) * 0.18f;
                if (Math.Abs(target - shown) < 2) { shown = target; anim.Stop(); }
                Invalidate();
            };
        }

        public void Set(int rpm, int peak, int temp)
        {
            this.rpm = rpm; this.peak = peak; this.temp = temp;
            anim.Start();
            Invalidate();
        }

        float Max()
        {
            float m = Math.Max(6000, Math.Max(peak, rpm));
            return (float)(Math.Ceiling(m / 1000.0) * 1000);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) anim.Dispose();
            base.Dispose(disposing);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.Clear(BackColor);
            Theme.Prepare(g);

            float size = Math.Min(Width, Height - Theme.S(30)) - Theme.S(36);
            if (size < 40) return;
            var r = new RectangleF((Width - size) / 2f, Theme.S(26), size, size);
            const float start = 150f, sweep = 240f;
            float max = Max();
            float thick = Theme.S(9);

            using (var track = new Pen(Theme.Panel2, thick) { StartCap = LineCap.Round, EndCap = LineCap.Round })
                g.DrawArc(track, r, start, sweep);
            if (rpm >= 0 && shown > 0)
                using (var val = new Pen(Accent, thick) { StartCap = LineCap.Round, EndCap = LineCap.Round })
                    g.DrawArc(val, r, start, Math.Max(0.5f, sweep * Math.Min(1f, shown / max)));

            // çentikler ve etiketler (×1000)
            var c = new PointF(r.X + r.Width / 2, r.Y + r.Height / 2);
            float rad = r.Width / 2;
            using (var tick = new Pen(Theme.Dim, Theme.S(1)))
                for (int k = 0; k <= (int)(max / 1000); k++)
                {
                    double a = (start + sweep * (k * 1000f / max)) * Math.PI / 180;
                    var p1 = new PointF(c.X + (float)Math.Cos(a) * (rad + thick), c.Y + (float)Math.Sin(a) * (rad + thick));
                    var p2 = new PointF(c.X + (float)Math.Cos(a) * (rad + thick + Theme.S(6)), c.Y + (float)Math.Sin(a) * (rad + thick + Theme.S(6)));
                    g.DrawLine(tick, p1, p2);
                    if (k % 2 == 0)
                    {
                        var lp = new Point((int)(c.X + Math.Cos(a) * (rad - thick - Theme.S(12))) - Theme.S(5), (int)(c.Y + Math.Sin(a) * (rad - thick - Theme.S(12))) - Theme.S(7));
                        TextRenderer.DrawText(g, k.ToString(), Theme.MonoSmall, lp, Theme.Dim);
                    }
                }

            // oturum zirvesi: yayın dışında küçük beyaz üçgen
            if (peak > 0)
            {
                double a = (start + sweep * Math.Min(1f, peak / max)) * Math.PI / 180;
                float pr = rad + thick + Theme.S(9);
                var tip = new PointF(c.X + (float)Math.Cos(a) * (rad + thick * 0.6f), c.Y + (float)Math.Sin(a) * (rad + thick * 0.6f));
                var b1 = new PointF(c.X + (float)Math.Cos(a - 0.05) * pr, c.Y + (float)Math.Sin(a - 0.05) * pr);
                var b2 = new PointF(c.X + (float)Math.Cos(a + 0.05) * pr, c.Y + (float)Math.Sin(a + 0.05) * pr);
                using (var b = new SolidBrush(Theme.Signal)) g.FillPolygon(b, new[] { tip, b1, b2 });
            }

            // ortada büyük sayı
            string value = rpm < 0 ? "—" : ((int)Math.Round(shown / 10) * 10).ToString();
            var vs = TextRenderer.MeasureText(g, value, Theme.Gauge);
            TextRenderer.DrawText(g, value, Theme.Gauge, new Point((int)c.X - vs.Width / 2, (int)c.Y - vs.Height / 2 - Theme.S(6)), Theme.Text);
            var us = TextRenderer.MeasureText(g, "RPM", Theme.MonoSmall);
            TextRenderer.DrawText(g, "RPM", Theme.MonoSmall, new Point((int)c.X - us.Width / 2, (int)c.Y + vs.Height / 2 - Theme.S(6)), Theme.Muted);

            // altta: başlık · sıcaklık · zirve
            string foot = Title + "   " + (temp < 0 ? "—" : temp + " °C") + "   " + L.T("zirve") + " " + (peak < 0 ? "—" : peak.ToString());
            var fs = TextRenderer.MeasureText(g, foot, Theme.MonoSmall);
            TextRenderer.DrawText(g, foot, Theme.MonoSmall, new Point((Width - fs.Width) / 2, (int)(r.Bottom - size * 0.12f)), temp >= 90 ? Theme.Text : Theme.Muted);
        }
    }

    // Laptop klavyesinin stilize ikizi: gövde, işlev sırası + 5 tuş sırası, dokunmatik yüzey ve çevresine yayılan ışık (bloom).
    // Tek bölgeli klavye: bütün tuşlar aynı renkte parlar.
    class KeyboardPreview : Control
    {
        Color color = Color.White;
        public Color KeyColor { get { return color; } set { if (value != color) { color = value; Invalidate(); } } }
        static readonly int[] Rows = { 14, 14, 14, 13, 12, 11 };   // ilki ince işlev sırası
        // Doluysa (modlar 21–28) 5×14 matristeki her tuş kendi rengini alır: (satır, sütun) -> renk. İşlev sırası KeyColor kalır.
        public Func<int, int, Color> KeyColorAt;

        public KeyboardPreview()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
            BackColor = Theme.Panel;
        }

        void Bloom(Graphics g, RectangleF r, float sx, float sy, int alpha)
        {
            float w = r.Width * sx, h = r.Height * sy;
            using (var path = new GraphicsPath())
            {
                path.AddEllipse(r.X + r.Width / 2 - w / 2, r.Y + r.Height / 2 - h / 2, w, h);
                using (var b = new PathGradientBrush(path) { CenterColor = Color.FromArgb(Math.Max(0, Math.Min(255, alpha)), color), SurroundColors = new[] { Color.FromArgb(0, color) } })
                    g.FillPath(b, path);
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.Clear(BackColor);
            Theme.Prepare(g);
            int pad = Theme.S(16);
            float aw = Width - 2 * pad, ah = Height - 2 * pad;
            if (aw < 80 || ah < 50) return;
            float dw = Math.Min(aw, ah * 2.05f), dh = dw / 2.05f;
            var deck = new RectangleF((Width - dw) / 2, (Height - dh) / 2, dw, dh);
            float lum = Math.Max(color.R, Math.Max(color.G, color.B)) / 255f;

            // gövdenin çevresine taşan ışık
            Bloom(g, deck, 1.5f, 2.0f, (int)(14 + 50 * lum));
            Bloom(g, deck, 1.15f, 1.4f, (int)(10 + 45 * lum));

            using (var p = Logo.RoundedRect(deck, Theme.S(12)))
            {
                using (var b = new LinearGradientBrush(deck, Color.FromArgb(0x1E, 0x1E, 0x22), Color.FromArgb(0x10, 0x10, 0x12), 90f)) g.FillPath(b, p);
                using (var pen = new Pen(Color.FromArgb(0x32, 0x32, 0x37))) g.DrawPath(pen, p);
            }
            using (var pen = new Pen(Color.FromArgb(26, 255, 255, 255))) g.DrawLine(pen, deck.X + Theme.S(14), deck.Y + 1.5f, deck.Right - Theme.S(14), deck.Y + 1.5f);

            // tuş yuvası: tuşların arasından sızan ışık
            var kb = new RectangleF(deck.X + dw * 0.055f, deck.Y + dh * 0.08f, dw * 0.89f, dh * 0.58f);
            using (var p = Logo.RoundedRect(kb, Theme.S(5)))
            {
                using (var b = new SolidBrush(Color.FromArgb(0x0B, 0x0B, 0x0D))) g.FillPath(b, p);
                using (var b = new SolidBrush(Color.FromArgb((int)(12 + 80 * lum), color))) g.FillPath(b, p);
            }

            float gap = Math.Max(2f, kb.Width / 170f);
            float unit = (kb.Height - gap * (Rows.Length + 1)) / (Rows.Length - 1 + 0.6f);
            float y = kb.Y + gap;
            int keyAlpha = (int)Math.Min(150, 30 + 130 * lum);
            using (var keyFill = new SolidBrush(Color.FromArgb(0x1B, 0x1B, 0x1E)))
            using (var glowFill = new SolidBrush(Color.FromArgb(keyAlpha, color)))
            using (var edge = new Pen(Color.FromArgb((int)(60 + 170 * lum), color), Theme.S(1.2f)))
            {
                for (int r = 0; r < Rows.Length; r++)
                {
                    int n = Rows[r];
                    float rowH = r == 0 ? unit * 0.6f : unit;
                    float keyW = (kb.Width - gap * (n + 1)) / n;
                    bool last = r == Rows.Length - 1;
                    for (int k = 0; k < n; k++)
                    {
                        if (last && k > 4 && k < 8) continue;    // geniş boşluk tuşu
                        float x = kb.X + gap + k * (keyW + gap), w = keyW;
                        if (last && k == 4) w = keyW * 4 + gap * 3;
                        var key = new RectangleF(x, y, w, rowH);
                        using (var p = Logo.RoundedRect(key, Theme.S(2.5f)))
                        {
                            g.FillPath(keyFill, p);
                            if (KeyColorAt != null && r > 0)
                            {
                                Color kc = KeyColorAt(r - 1, k);
                                float kl = Math.Max(kc.R, Math.Max(kc.G, kc.B)) / 255f;
                                using (var kf = new SolidBrush(Color.FromArgb((int)Math.Min(200, 20 + 180 * kl), kc)))
                                using (var ke = new Pen(Color.FromArgb((int)(40 + 200 * kl), kc), Theme.S(1.2f)))
                                {
                                    g.FillPath(kf, p);
                                    g.DrawPath(ke, p);
                                }
                            }
                            else
                            {
                                g.FillPath(glowFill, p);
                                g.DrawPath(edge, p);
                            }
                        }
                    }
                    y += rowH + gap;
                }
            }

            // dokunmatik yüzey
            var tp = new RectangleF(deck.X + dw * 0.355f, kb.Bottom + dh * 0.075f, dw * 0.29f, dh * 0.21f);
            using (var p = Logo.RoundedRect(tp, Theme.S(5)))
            {
                using (var b = new SolidBrush(Color.FromArgb(0x17, 0x17, 0x1A))) g.FillPath(b, p);
                using (var b = new SolidBrush(Color.FromArgb((int)(4 + 14 * lum), color))) g.FillPath(b, p);
                using (var pen = new Pen(Color.FromArgb(0x2C, 0x2C, 0x31))) g.DrawPath(pen, p);
            }
        }
    }
}
