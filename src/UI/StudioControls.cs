using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using Fanatic.Studio;

namespace Fanatic.UI
{
    // Işık Stüdyosu'nun özel çizilen parçaları. Hepsi tek renkli tema + ölçülü vurgu (Theme.Signal).

    // "Cam" kart: koyu, katmanlı; başlık bandında hafif aydınlık ve vurgu renginde çok soluk bir hale.
    // Çocuk denetimler başlığın altına (HeaderH) yerleşir ve arka planları Fill'dir.
    class GlassCard : Panel
    {
        public static readonly Color Fill = Color.FromArgb(0x14, 0x14, 0x16);
        public string Caption = "", Note = "";

        public static int HeaderH { get { return Theme.S(42); } }

        public GlassCard()
        {
            DoubleBuffered = true;
            ResizeRedraw = true;
            BackColor = Fill;
        }

        public void SetNote(string note)
        {
            if (note == Note) return;
            Note = note;
            Invalidate(new Rectangle(0, 0, Width, HeaderH));
        }

        protected override void OnPaintBackground(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.Clear(Parent != null ? Parent.BackColor : Theme.Bg);
            Theme.Prepare(g);
            var r = new Rectangle(0, 0, Width - 1, Height - 1);
            int rad = Theme.S(10);
            using (var path = Logo.RoundedRect(r, rad))
            {
                using (var b = new SolidBrush(Fill)) g.FillPath(b, path);
                g.SetClip(path);
                var head = new Rectangle(0, 0, Width, HeaderH);
                using (var b = new LinearGradientBrush(head, Color.FromArgb(14, 255, 255, 255), Color.FromArgb(0, 255, 255, 255), 90f))
                    g.FillRectangle(b, head);
                using (var halo = new GraphicsPath())
                {
                    halo.AddEllipse(-Theme.S(70), -Theme.S(40), Theme.S(240), Theme.S(80));
                    using (var b = new PathGradientBrush(halo) { CenterColor = Color.FromArgb(26, Theme.Signal), SurroundColors = new[] { Color.FromArgb(0, Theme.Signal) } })
                        g.FillPath(b, halo);
                }
                g.ResetClip();
                using (var pen = new Pen(Color.FromArgb(0x2A, 0x2A, 0x2E))) g.DrawPath(pen, path);
                using (var pen = new Pen(Color.FromArgb(18, 255, 255, 255))) g.DrawLine(pen, rad, 1, Width - rad, 1);
            }
            int x = Theme.S(18);
            using (var b = new SolidBrush(Theme.Signal)) g.FillRectangle(b, x, Theme.S(18), Theme.S(3), Theme.S(10));
            TextRenderer.DrawText(g, Caption.ToUpper(Theme.Turkish), Theme.Caps, new Point(x + Theme.S(10), Theme.S(14)), Theme.Muted);
            if (!string.IsNullOrEmpty(Note))
            {
                var size = TextRenderer.MeasureText(g, Note, Theme.MonoSmall);
                TextRenderer.DrawText(g, Note, Theme.MonoSmall, new Point(Width - Theme.S(18) - size.Width, Theme.S(15)), Theme.Dim);
            }
        }
    }

    // Kaydırılan sayfa: tıklanan denetimi görünür yapmak için kendiliğinden kaymaz.
    class StudioScroll : Panel
    {
        protected override Point ScrollToControl(Control activeControl) { return DisplayRectangle.Location; }
    }

    // Etiketli kaydırıcı: solda ad, sağda değer, altta iz ve tutamak.
    class StudioSlider : Control
    {
        public string Label = "";
        public double Min, Max = 1, Value;
        public Func<double, string> Format;
        public event Action<double> ValueChanged;
        bool drag, hover;

        public StudioSlider()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
            SetStyle(ControlStyles.Selectable, false);
            BackColor = GlassCard.Fill;
            Height = Theme.S(44);
            Cursor = Cursors.Hand;
        }

        double Clamp(double v)
        {
            if (double.IsNaN(v)) v = Min;
            return Math.Max(Min, Math.Min(Max, v));
        }

        // Programla değiştirme: olay yükseltmez.
        public void SetValue(double v)
        {
            v = Clamp(v);
            if (v == Value) return;
            Value = v;
            Invalidate();
        }

        int Pad { get { return Theme.S(8); } }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left && Enabled) { drag = true; Capture = true; Seek(e.X); }
            base.OnMouseDown(e);
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            if (drag) Seek(e.X);
            base.OnMouseMove(e);
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            drag = false;
            Capture = false;
            Invalidate();
            base.OnMouseUp(e);
        }

        protected override void OnMouseEnter(EventArgs e) { hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { hover = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnEnabledChanged(EventArgs e) { Invalidate(); base.OnEnabledChanged(e); }

        void Seek(int x)
        {
            double u = (x - Pad) / (double)Math.Max(1, Width - 2 * Pad);
            double v = Clamp(Min + (Max - Min) * u);
            if (Math.Abs(v - Value) < 1e-9) return;
            Value = v;
            Invalidate();
            var h = ValueChanged;
            if (h != null) h(v);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.Clear(BackColor);
            Theme.Prepare(g);
            Color text = Enabled ? Theme.Text : Theme.Dim;
            TextRenderer.DrawText(g, Label, Theme.Small, new Point(0, 0), Enabled ? Theme.Muted : Theme.Dim);
            string value = Format != null ? Format(Value) : Value.ToString("0.00");
            var vs = TextRenderer.MeasureText(g, value, Theme.MonoSmall);
            TextRenderer.DrawText(g, value, Theme.MonoSmall, new Point(Width - vs.Width, Theme.S(1)), text);

            int y = Height - Theme.S(13);
            float x0 = Pad, x1 = Width - Pad;
            float u = (float)((Value - Min) / Math.Max(1e-9, Max - Min));
            float xv = x0 + (x1 - x0) * u;
            using (var pen = new Pen(Theme.Panel2, Theme.S(4)) { StartCap = LineCap.Round, EndCap = LineCap.Round })
                g.DrawLine(pen, x0, y, x1, y);
            if (xv > x0 + 0.5f)
                using (var pen = new Pen(Enabled ? Theme.Signal : Theme.Dim, Theme.S(4)) { StartCap = LineCap.Round, EndCap = LineCap.Round })
                    g.DrawLine(pen, x0, y, xv, y);
            float r = Theme.S(drag || hover ? 7 : 6);
            if ((drag || hover) && Enabled)
                using (var b = new SolidBrush(Color.FromArgb(50, Theme.Signal))) g.FillEllipse(b, xv - r - 4, y - r - 4, 2 * r + 8, 2 * r + 8);
            using (var b = new SolidBrush(text)) g.FillEllipse(b, xv - r, y - r, 2 * r, 2 * r);
        }
    }

    // Açık/kapalı anahtarı: solda metin, sağda hap biçimli düğme.
    class ToggleSwitch : Control
    {
        bool on, hover;
        public event Action<bool> Toggled;

        public bool Checked
        {
            get { return on; }
            set { if (on != value) { on = value; Invalidate(); } }
        }

        public ToggleSwitch(string text)
        {
            Text = text;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
            SetStyle(ControlStyles.Selectable, false);
            BackColor = GlassCard.Fill;
            Height = Theme.S(30);
            Cursor = Cursors.Hand;
        }

        protected override void OnMouseEnter(EventArgs e) { hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { hover = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnEnabledChanged(EventArgs e) { Invalidate(); base.OnEnabledChanged(e); }

        protected override void OnMouseClick(MouseEventArgs e)
        {
            base.OnMouseClick(e);
            if (e.Button != MouseButtons.Left || !Enabled) return;
            on = !on;
            Invalidate();
            var h = Toggled;
            if (h != null) h(on);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.Clear(BackColor);
            Theme.Prepare(g);
            int pw = Theme.S(34), ph = Theme.S(18);
            var pill = new Rectangle(Width - pw - 1, (Height - ph) / 2, pw, ph);
            TextRenderer.DrawText(g, Text, Theme.Small, new Rectangle(0, 0, pill.X - Theme.S(8), Height),
                Enabled ? (hover ? Theme.Text : Theme.Mix(Theme.Muted, Theme.Text, 0.4f)) : Theme.Dim,
                TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
            Color fill = !Enabled ? Theme.Panel2 : on ? Theme.Signal : Theme.Panel2;
            Theme.Fill(g, pill, fill, ph / 2);
            using (var p = Logo.RoundedRect(pill, ph / 2))
            using (var pen = new Pen(on ? Color.FromArgb(60, 255, 255, 255) : Theme.Border)) g.DrawPath(pen, p);
            int k = ph - Theme.S(6);
            int kx = on ? pill.Right - k - Theme.S(3) : pill.X + Theme.S(3);
            using (var b = new SolidBrush(on ? Color.White : Theme.Muted)) g.FillEllipse(b, kx, pill.Y + Theme.S(3), k, k);
        }
    }

    // Mod döşemesi: üstte sıra numarası ve girdi etiketi, altta ad. Seçili = vurgu çerçevesi.
    class ModeTile : Control
    {
        public readonly string ModeId;
        readonly string number, tag;
        bool hover, selected;

        public bool Selected
        {
            get { return selected; }
            set { if (selected != value) { selected = value; Invalidate(); } }
        }

        public ModeTile(IStudioMode m, int index)
        {
            ModeId = m.Id;
            Text = L.T(m.Name);
            number = (index + 1).ToString("00");
            tag = m.NeedsAudio ? L.T("SES") : m.NeedsScreen ? L.T("EKRAN") : m.Reactive ? L.T("TUŞ") : "";
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
            SetStyle(ControlStyles.Selectable, false);
            BackColor = GlassCard.Fill;
            Cursor = Cursors.Hand;
        }

        protected override void OnMouseEnter(EventArgs e) { hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { hover = false; Invalidate(); base.OnMouseLeave(e); }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.Clear(BackColor);
            Theme.Prepare(g);
            var r = new Rectangle(0, 0, Width - 1, Height - 1);
            Color fill = selected ? Theme.Mix(Theme.Panel2, Theme.Signal, 0.14f) : hover ? Theme.Mix(Theme.Panel2, Color.White, 0.05f) : Color.FromArgb(0x1C, 0x1C, 0x1F);
            Theme.Fill(g, r, fill, Theme.S(6));
            using (var p = Logo.RoundedRect(new RectangleF(0.5f, 0.5f, Width - 2, Height - 2), Theme.S(6)))
            using (var pen = new Pen(selected ? Theme.Signal : Color.FromArgb(0x26, 0x26, 0x2A), selected ? Theme.S(1.5f) : 1f))
                g.DrawPath(pen, p);
            int pad = Theme.S(9);
            TextRenderer.DrawText(g, number, Theme.MonoSmall, new Point(pad, Theme.S(5)), selected ? Theme.Signal : Theme.Dim);
            if (tag != "")
            {
                var ts = TextRenderer.MeasureText(g, tag, Theme.MonoSmall);
                TextRenderer.DrawText(g, tag, Theme.MonoSmall, new Point(Width - pad - ts.Width + Theme.S(4), Theme.S(5)), Theme.Dim);
            }
            TextRenderer.DrawText(g, Text, Theme.Small, new Rectangle(pad - Theme.S(2), Theme.S(19), Width - pad, Theme.S(18)),
                selected ? Theme.Text : Theme.Mix(Theme.Muted, Theme.Text, 0.55f), TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding);
        }
    }

    // Atmosfer kartı: renk şeridi, ad ve mod. Seçili olanın çerçevesi kendi vurgu renginde.
    class VibeCard : Control
    {
        public readonly Vibe Vibe;
        bool hover, selected;

        public bool Selected
        {
            get { return selected; }
            set { if (selected != value) { selected = value; Invalidate(); } }
        }

        public VibeCard(Vibe v)
        {
            Vibe = v;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
            SetStyle(ControlStyles.Selectable, false);
            BackColor = GlassCard.Fill;
            Cursor = Cursors.Hand;
        }

        protected override void OnMouseEnter(EventArgs e) { hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { hover = false; Invalidate(); base.OnMouseLeave(e); }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.Clear(BackColor);
            Theme.Prepare(g);
            var r = new RectangleF(0.5f, 0.5f, Width - 2, Height - 2);
            int rad = Theme.S(8);
            using (var p = Logo.RoundedRect(r, rad))
            {
                using (var b = new LinearGradientBrush(r, hover ? Color.FromArgb(0x22, 0x22, 0x26) : Color.FromArgb(0x1C, 0x1C, 0x1F), Color.FromArgb(0x15, 0x15, 0x17), 90f))
                    g.FillPath(b, p);
                // renk şeridi (üstte)
                var band = new RectangleF(r.X + Theme.S(8), r.Y + Theme.S(8), r.Width - Theme.S(16), Theme.S(6));
                using (var bp = Logo.RoundedRect(band, Theme.S(3)))
                using (var b = new LinearGradientBrush(band, Vibe.Primary, Vibe.Secondary, 0f))
                {
                    if (Vibe.ModeId == "ambilight")
                    {
                        var blend = new ColorBlend(5);
                        blend.Colors = new[] { Color.FromArgb(255, 255, 80, 60), Color.FromArgb(255, 255, 200, 60), Color.FromArgb(255, 60, 200, 120), Color.FromArgb(255, 60, 140, 255), Color.FromArgb(255, 180, 80, 255) };
                        blend.Positions = new[] { 0f, 0.25f, 0.5f, 0.75f, 1f };
                        b.InterpolationColors = blend;
                    }
                    g.FillPath(b, bp);
                }
                // şeridin altına çok hafif ışık
                using (var glow = new GraphicsPath())
                {
                    glow.AddEllipse(band.X, band.Y - Theme.S(4), band.Width, Theme.S(26));
                    using (var b = new PathGradientBrush(glow) { CenterColor = Color.FromArgb(hover || selected ? 46 : 26, Vibe.Primary), SurroundColors = new[] { Color.FromArgb(0, Vibe.Primary) } })
                        g.FillPath(b, glow);
                }
                using (var pen = new Pen(selected ? Vibe.Accent : Color.FromArgb(0x2A, 0x2A, 0x2E), selected ? Theme.S(1.5f) : 1f)) g.DrawPath(pen, p);
            }
            int pad = Theme.S(10);
            var mode = StudioModes.Find(Vibe.ModeId);
            TextRenderer.DrawText(g, L.T(Vibe.Name), Theme.Bold, new Rectangle(pad, Theme.S(20), Width - 2 * pad, Theme.S(22)), Theme.Text, TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding);
            TextRenderer.DrawText(g, mode == null ? "" : L.T(mode.Name), Theme.Small, new Rectangle(pad, Theme.S(42), Width - 2 * pad, Theme.S(18)), Theme.Muted, TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding);
            if (selected)
                using (var b = new SolidBrush(Vibe.Accent)) g.FillEllipse(b, Width - pad - Theme.S(6), Theme.S(46), Theme.S(6), Theme.S(6));
        }
    }

    // Durum bandı (Ok değilse görünür).
    class StatusBanner : Control
    {
        public string Message = "";

        public StatusBanner()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
            SetStyle(ControlStyles.Selectable, false);
            BackColor = Theme.Bg;
        }

        public int TextRight = 0;   // sağdaki düğme için ayrılan genişlik

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.Clear(BackColor);
            Theme.Prepare(g);
            var r = new Rectangle(0, 0, Width - 1, Height - 1);
            Theme.Fill(g, r, Theme.Mix(Theme.Panel, Theme.Signal, 0.10f), Theme.S(8));
            using (var p = Logo.RoundedRect(r, Theme.S(8)))
            using (var pen = new Pen(Color.FromArgb(90, Theme.Signal))) g.DrawPath(pen, p);
            using (var b = new SolidBrush(Theme.Signal)) g.FillRectangle(b, Theme.S(1), Theme.S(10), Theme.S(3), Height - Theme.S(20));
            TextRenderer.DrawText(g, Message, Theme.Small, new Rectangle(Theme.S(18), 0, Width - Theme.S(28) - TextRight, Height), Theme.Text,
                TextFormatFlags.VerticalCenter | TextFormatFlags.WordBreak | TextFormatFlags.EndEllipsis);
        }
    }

    // Açılır menüler için koyu renk tablosu.
    class DarkMenuColors : ProfessionalColorTable
    {
        public override Color ToolStripDropDownBackground { get { return Theme.Panel; } }
        public override Color ImageMarginGradientBegin { get { return Theme.Panel; } }
        public override Color ImageMarginGradientMiddle { get { return Theme.Panel; } }
        public override Color ImageMarginGradientEnd { get { return Theme.Panel; } }
        public override Color MenuBorder { get { return Theme.Border; } }
        public override Color MenuItemBorder { get { return Theme.Border; } }
        public override Color MenuItemSelected { get { return Theme.Panel2; } }
        public override Color MenuItemSelectedGradientBegin { get { return Theme.Panel2; } }
        public override Color MenuItemSelectedGradientEnd { get { return Theme.Panel2; } }
        public override Color SeparatorDark { get { return Theme.Border; } }
        public override Color SeparatorLight { get { return Theme.Panel; } }
    }

    // ADSR zarf düzenleyicisi: atak tepesi, sönüş/sürdürme ve bırakma noktaları sürüklenir; eğri Adsr.Curve'den çizilir.
    class AdsrEditor : Control
    {
        Adsr env = Adsr.Default();
        int drag = -1, hover = -1;
        public event Action<Adsr> EnvelopeChanged;

        public AdsrEditor()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
            SetStyle(ControlStyles.Selectable, false);
            BackColor = GlassCard.Fill;
        }

        public Adsr Envelope
        {
            get { return env.Clone(); }
            set
            {
                var e = (value ?? Adsr.Default()).Clone();
                if (e.Attack == env.Attack && e.Decay == env.Decay && e.Sustain == env.Sustain && e.Release == env.Release) return;
                env = e;
                Invalidate();
            }
        }

        Rectangle Plot { get { return new Rectangle(Theme.S(10), Theme.S(8), Width - Theme.S(20), Height - Theme.S(34)); } }

        PointF HandlePoint(int handle)
        {
            double t, l;
            AdsrEdit.Handle(env, handle, out t, out l);
            var p = Plot;
            return new PointF(p.X + (float)AdsrEdit.TimeToX(t, p.Width), p.Bottom - (float)(l * p.Height));
        }

        int HitTest(Point pt)
        {
            int best = -1;
            double bestD = Theme.S(14);
            for (int h = 2; h >= 0; h--)
            {
                var c = HandlePoint(h);
                double d = Math.Sqrt((c.X - pt.X) * (c.X - pt.X) + (c.Y - pt.Y) * (c.Y - pt.Y));
                if (d < bestD) { bestD = d; best = h; }
            }
            return best;
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left) { drag = HitTest(e.Location); if (drag >= 0) Capture = true; }
            base.OnMouseDown(e);
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            if (drag >= 0)
            {
                var p = Plot;
                double t = AdsrEdit.XToTime(e.X - p.X, p.Width);
                double level = (p.Bottom - e.Y) / (double)Math.Max(1, p.Height);
                env = AdsrEdit.Drag(env, drag, t, level);
                Invalidate();
                var h = EnvelopeChanged;
                if (h != null) h(env.Clone());
            }
            else
            {
                int hv = HitTest(e.Location);
                if (hv != hover) { hover = hv; Cursor = hv >= 0 ? Cursors.Hand : Cursors.Default; Invalidate(); }
            }
            base.OnMouseMove(e);
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            drag = -1;
            Capture = false;
            Invalidate();
            base.OnMouseUp(e);
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            if (hover != -1) { hover = -1; Invalidate(); }
            base.OnMouseLeave(e);
        }

        static string Ms(double s)
        {
            return s < 1 ? ((int)Math.Round(s * 1000)) + " ms" : s.ToString("0.00", Theme.Turkish) + " s";
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.Clear(BackColor);
            Theme.Prepare(g);
            var p = Plot;
            if (p.Width < 40 || p.Height < 30) return;
            Theme.Fill(g, Rectangle.Inflate(p, Theme.S(6), Theme.S(4)), Color.FromArgb(0x0F, 0x0F, 0x11), Theme.S(6));

            // ızgara: zaman çizgileri (karekök ölçek) ve %50 seviye
            using (var grid = new Pen(Color.FromArgb(0x22, 0x22, 0x26)))
            {
                foreach (double s in new[] { 0.1, 0.5, 1.0, 2.0, 4.0 })
                {
                    float x = p.X + (float)AdsrEdit.TimeToX(s, p.Width);
                    g.DrawLine(grid, x, p.Y, x, p.Bottom);
                    TextRenderer.DrawText(g, s < 1 ? (s * 1000) + "ms" : s + "s", Theme.MonoSmall, new System.Drawing.Point((int)x + Theme.S(2), p.Y), Color.FromArgb(0x4A, 0x4A, 0x50));
                }
                g.DrawLine(grid, p.X, p.Y + p.Height / 2, p.Right, p.Y + p.Height / 2);
            }

            // eğri
            const int n = 480;   // karekök eksende kısa atak da pürüzsüz görünsün
            var curve = env.Curve(n);
            double total = AdsrEdit.Total(env);
            var pts = new PointF[n];
            for (int i = 0; i < n; i++)
            {
                double t = total * i / (n - 1);
                pts[i] = new PointF(p.X + (float)AdsrEdit.TimeToX(t, p.Width), p.Bottom - (float)(curve[i] * p.Height));
            }
            var area = new List<PointF>(pts);
            area.Add(new PointF(pts[n - 1].X, p.Bottom));
            area.Add(new PointF(pts[0].X, p.Bottom));
            using (var b = new LinearGradientBrush(new RectangleF(p.X, p.Y - 1, p.Width, p.Height + 2), Color.FromArgb(70, Theme.Signal), Color.FromArgb(0, Theme.Signal), 90f))
                g.FillPolygon(b, area.ToArray());
            using (var pen = new Pen(Theme.Signal, Theme.S(2)) { LineJoin = LineJoin.Round }) g.DrawLines(pen, pts);

            // tutamaklar
            for (int h = 0; h < 3; h++)
            {
                var c = HandlePoint(h);
                float r = Theme.S(h == drag || h == hover ? 7 : 5);
                if (h == drag || h == hover)
                    using (var b = new SolidBrush(Color.FromArgb(60, Theme.Signal))) g.FillEllipse(b, c.X - r - 4, c.Y - r - 4, 2 * r + 8, 2 * r + 8);
                using (var b = new SolidBrush(Theme.Text)) g.FillEllipse(b, c.X - r, c.Y - r, 2 * r, 2 * r);
                using (var pen = new Pen(Theme.Signal, Theme.S(1.5f))) g.DrawEllipse(pen, c.X - r, c.Y - r, 2 * r, 2 * r);
            }

            string text = "A " + Ms(env.Attack) + "    D " + Ms(env.Decay) + "    S " + (int)Math.Round(env.Sustain * 100) + "%    R " + Ms(env.Release);
            TextRenderer.DrawText(g, text, Theme.MonoSmall, new System.Drawing.Point(p.X - Theme.S(4), Height - Theme.S(18)), Theme.Muted);
        }
    }

    // Kareyle eşzamanlı küçük sahne: ses modunda plazma halkası, sakin modlarda mum alevi, enerjik modlarda zıplayan top.
    class StudioVisualizer : Control
    {
        VisualKind kind = VisualKind.Ball;
        Color color = Color.White;
        double bass, mid, treble, speed = 1, t, phase, lastNow = double.NaN, lastPress = double.NegativeInfinity;
        double bx, by, vx, vy;
        bool ballReady;
        readonly Queue<PointF> trail = new Queue<PointF>();
        readonly Random rnd = new Random(7);

        public StudioVisualizer()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
            SetStyle(ControlStyles.Selectable, false);
            BackColor = GlassCard.Fill;
        }

        public void Step(double now, Color c, VisualKind k, double bass, double mid, double treble, double press, double speed)
        {
            double dt = double.IsNaN(lastNow) ? 0.016 : Math.Max(0, Math.Min(0.05, now - lastNow));
            lastNow = now;
            t += dt;
            if (k != kind) { kind = k; ballReady = false; trail.Clear(); }
            color = c;
            this.bass = bass; this.mid = mid; this.treble = treble;
            this.speed = RgbMath.ClampSpeed(speed);
            bool pressed = !double.IsInfinity(press) && !double.IsNaN(press) && press > lastPress;
            if (pressed) lastPress = press;
            phase += dt * (0.8 + 4 * mid) * this.speed;
            if (kind == VisualKind.Ball) Physics(dt, pressed);
            Invalidate();
        }

        float Radius { get { return Math.Max(Theme.S(6), Math.Min(Width, Height) * 0.07f); } }

        void Physics(double dt, bool kick)
        {
            double w = Width, h = Height, r = Radius;
            if (w < 20 || h < 20) return;
            double floor = h - Theme.S(18) - r, left = r + Theme.S(10), right = w - r - Theme.S(10);
            double grav = h * 2.6;
            if (!ballReady) { bx = w * 0.3; by = h * 0.3; vx = w * 0.3; vy = 0; ballReady = true; }

            vy += grav * dt;
            bx += vx * dt;
            by += vy * dt;
            double vMin = Math.Sqrt(2 * grav * h * 0.22);
            if (by > floor)
            {
                by = floor;
                vy = -Math.Abs(vy) * 0.86;
                // enerji tükenince yeniden zıpla (yükseklik hıza bağlı)
                if (-vy < vMin) vy = -Math.Sqrt(2 * grav * h * (0.35 + 0.25 * rnd.NextDouble())) * Math.Min(1.15, 0.8 + 0.15 * speed);
            }
            if (by < r) { by = r; vy = Math.Abs(vy) * 0.5; }
            if (bx < left) { bx = left; vx = Math.Abs(vx) * 0.96; }
            if (bx > right) { bx = right; vx = -Math.Abs(vx) * 0.96; }
            double target = w * 0.22 * speed * (vx < 0 ? -1 : 1);
            vx += (target - vx) * 0.02;
            if (kick)
            {
                vy = -Math.Sqrt(2 * grav * h * 0.75);
                vx += (rnd.NextDouble() - 0.5) * w * 0.8;
            }
            trail.Enqueue(new PointF((float)bx, (float)by));
            while (trail.Count > 14) trail.Dequeue();
        }

        // Çok karanlık renkte sahne kaybolmasın: griye doğru karıştır.
        static Color Legible(Color c)
        {
            int m = Math.Max(c.R, Math.Max(c.G, c.B));
            if (m >= 48) return c;
            return Theme.Mix(Color.FromArgb(0x44, 0x44, 0x4A), c, m / 48f);
        }

        static void Glow(Graphics g, PointF c, float r, Color col, int alpha)
        {
            if (r < 2) return;
            using (var p = new GraphicsPath())
            {
                p.AddEllipse(c.X - r, c.Y - r, 2 * r, 2 * r);
                using (var b = new PathGradientBrush(p) { CenterColor = Color.FromArgb(Math.Max(0, Math.Min(255, alpha)), col), SurroundColors = new[] { Color.FromArgb(0, col) } })
                    g.FillPath(b, p);
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.Clear(BackColor);
            Theme.Prepare(g);
            var frame = new Rectangle(0, 0, Width - 1, Height - 1);
            Theme.Fill(g, frame, Color.FromArgb(0x0E, 0x0E, 0x10), Theme.S(8));
            if (Width < 40 || Height < 40) return;
            var c = Legible(color);
            var clip = Logo.RoundedRect(frame, Theme.S(8));
            g.SetClip(clip);
            if (kind == VisualKind.Ring) DrawRing(g, c);
            else if (kind == VisualKind.Flame) DrawFlame(g, c);
            else DrawBall(g, c);
            g.ResetClip();
            clip.Dispose();
            using (var p = Logo.RoundedRect(frame, Theme.S(8)))
            using (var pen = new Pen(Color.FromArgb(0x26, 0x26, 0x2A))) g.DrawPath(pen, p);
        }

        void DrawBall(Graphics g, Color c)
        {
            float r = Radius;
            float floorY = Height - Theme.S(18);
            using (var pen = new Pen(Color.FromArgb(36, 255, 255, 255))) g.DrawLine(pen, Theme.S(12), floorY, Width - Theme.S(12), floorY);
            if (!ballReady) return;
            // zemine düşen ışık (top alçaldıkça güçlenir)
            float near = 1 - (float)Math.Min(1, (floorY - r - by) / Math.Max(1, Height * 0.8));
            using (var p = new GraphicsPath())
            {
                p.AddEllipse((float)bx - r * 2.4f, floorY - r * 0.35f, r * 4.8f, r * 0.7f);
                using (var b = new PathGradientBrush(p) { CenterColor = Color.FromArgb((int)(30 + 90 * near), c), SurroundColors = new[] { Color.FromArgb(0, c) } })
                    g.FillPath(b, p);
            }
            int i = 0, n = trail.Count;
            foreach (var pt in trail)
            {
                float k = (i + 1) / (float)Math.Max(1, n);
                float tr = r * (0.25f + 0.6f * k);
                using (var b = new SolidBrush(Color.FromArgb((int)(10 + 60 * k * k), c))) g.FillEllipse(b, pt.X - tr, pt.Y - tr, 2 * tr, 2 * tr);
                i++;
            }
            var center = new PointF((float)bx, (float)by);
            Glow(g, center, r * 3.4f, c, 90);
            using (var b = new SolidBrush(c)) g.FillEllipse(b, center.X - r, center.Y - r, 2 * r, 2 * r);
            using (var b = new SolidBrush(Color.FromArgb(150, 255, 255, 255))) g.FillEllipse(b, center.X - r * 0.55f, center.Y - r * 0.6f, r * 0.7f, r * 0.55f);
        }

        void DrawFlame(Graphics g, Color c)
        {
            float cx = Width / 2f;
            float baseY = Height * 0.60f;
            float cw = Math.Max(Theme.S(16), Width * 0.10f);
            // mum gövdesi
            var body = new RectangleF(cx - cw / 2, baseY, cw, Height - baseY - Theme.S(12));
            using (var b = new LinearGradientBrush(new RectangleF(body.X - 1, body.Y, body.Width + 2, body.Height), Color.FromArgb(0x30, 0x30, 0x34), Color.FromArgb(0x16, 0x16, 0x19), 0f))
                g.FillRectangle(b, body);
            Glow(g, new PointF(cx, baseY), cw * 0.9f, c, 70);   // erimiş mumun üstüne düşen ışık
            using (var b = new SolidBrush(Color.FromArgb(0x3A, 0x3A, 0x3F))) g.FillEllipse(b, body.X, baseY - Theme.S(3), body.Width, Theme.S(6));

            double flick = 0.86 + 0.08 * Math.Sin(t * 13.1) * Math.Sin(t * 7.3) + 0.06 * Math.Sin(t * 23.7 + Math.Sin(t * 3.1));
            float sway = (float)((Math.Sin(t * 2.1) * 0.6 + Math.Sin(t * 5.3) * 0.25) * Theme.S(5));
            float fh = (float)(Height * 0.34 * flick), fw = Math.Min(fh * 0.36f, Width * 0.08f);
            float by0 = baseY - Theme.S(4);
            // hale
            Glow(g, new PointF(cx + sway * 0.4f, by0 - fh * 0.45f), fh * 1.35f, c, 60);
            Glow(g, new PointF(cx + sway * 0.4f, by0 - fh * 0.40f), fh * 0.7f, c, 70);
            // fitil
            using (var pen = new Pen(Color.FromArgb(0x10, 0x10, 0x12), Theme.S(2))) g.DrawLine(pen, cx, baseY, cx, by0 - Theme.S(2));

            using (var outer = Flame(cx, by0, fw, fh, sway))
            using (var b = new PathGradientBrush(outer))
            {
                b.CenterPoint = new PointF(cx, by0 - fh * 0.28f);
                b.CenterColor = Color.FromArgb(245, Theme.Mix(c, Color.White, 0.55f));
                b.SurroundColors = new[] { Color.FromArgb(120, c) };
                g.FillPath(b, outer);
            }
            using (var inner = Flame(cx, by0, fw * 0.45f, fh * 0.5f, sway * 0.5f))
            using (var b = new SolidBrush(Color.FromArgb(200, Theme.Mix(c, Color.White, 0.8f))))
                g.FillPath(b, inner);
        }

        static GraphicsPath Flame(float cx, float by, float fw, float fh, float sway)
        {
            var tip = new PointF(cx + sway, by - fh);
            var bottom = new PointF(cx, by);
            var p = new GraphicsPath();
            p.AddBezier(bottom, new PointF(cx - fw * 1.15f, by - Theme.S(1)), new PointF(cx - fw * 0.95f + sway * 0.3f, by - fh * 0.55f), tip);
            p.AddBezier(tip, new PointF(cx + fw * 0.95f + sway * 0.3f, by - fh * 0.55f), new PointF(cx + fw * 1.15f, by - Theme.S(1)), bottom);
            p.CloseFigure();
            return p;
        }

        void DrawRing(Graphics g, Color c)
        {
            var center = new PointF(Width / 2f, Height / 2f);
            float r0 = Math.Min(Width, Height) * 0.27f;
            float R = r0 * (float)(0.86 + 0.42 * bass + 0.025 * Math.Sin(t * 1.7));
            Glow(g, center, R * 1.8f, c, (int)(30 + 90 * bass));
            Glow(g, center, R * 0.95f, c, (int)(20 + 40 * mid));

            double h, s, v;
            StudioModes.ToHsv(c, out h, out s, out v);
            int[] alpha = { 235, 140, 80 };
            float[] width = { Theme.S(2.6f), Theme.S(1.6f), Theme.S(1f) };
            const int n = 120;
            for (int j = 0; j < 3; j++)
            {
                Color cj = j == 0 ? c : RgbMath.Hsv(h + (j * 16 + 50 * mid) * (j % 2 == 0 ? 1 : -1), Math.Max(0.3, s), Math.Max(0.5, v));
                double amp = Theme.S(2) + R * (0.13 * treble + 0.02 * j);
                int k = 3 + j + (int)(mid * 5);
                var pts = new PointF[n];
                for (int i = 0; i < n; i++)
                {
                    double th = 2 * Math.PI * i / n;
                    double rr = R * (1 + 0.08 * j) + amp * Math.Sin(k * th + phase * (1 + 0.5 * j)) + amp * 0.5 * Math.Sin((k + 2) * th - phase * 1.3);
                    pts[i] = new PointF(center.X + (float)(Math.Cos(th) * rr), center.Y + (float)(Math.Sin(th) * rr));
                }
                using (var pen = new Pen(Color.FromArgb(alpha[j], cj), width[j]) { LineJoin = LineJoin.Round }) g.DrawPolygon(pen, pts);
            }
            // tiz kıvılcımları
            for (int i = 0; i < 10; i++)
            {
                double th = phase * 0.6 + i * Math.PI / 5;
                float rr = R * (1.3f + 0.1f * (float)Math.Sin(phase * 2 + i));
                float pr = Theme.S(1.5f) + (float)(treble * Theme.S(2));
                using (var b = new SolidBrush(Color.FromArgb((int)(40 + 160 * treble), c)))
                    g.FillEllipse(b, center.X + (float)Math.Cos(th) * rr - pr, center.Y + (float)Math.Sin(th) * rr - pr, 2 * pr, 2 * pr);
            }
        }
    }
}
