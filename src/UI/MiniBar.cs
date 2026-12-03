using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using Fanatic.Studio;

namespace Fanatic.UI
{
    // Ekranın üst ortasında yarı saydam, hap biçimli "mini çubuk". Hiçbir zaman odak almaz.
    // Kapalıyken: canlı renk şeridi + mod adı. Fare üstüne gelince açılır: önceki/sonraki mod ve parlaklık.
    // Tam ekran oyun açıkken gizlenir. Çocuk denetim yok: her şey çizilir, tıklamalar elle ayrılır.
    class MiniBar : Form
    {
        readonly StudioController ctl;
        readonly Settings settings;
        readonly Timer timer = new Timer { Interval = 30 };
        float expand;          // 0 kapalı .. 1 açık
        int ticks;
        bool gameHidden, dragging, hoverPrev, hoverNext;
        Rectangle prevRect, nextRect, sliderRect;

        public MiniBar(StudioController ctl, Settings settings)
        {
            this.ctl = ctl;
            this.settings = settings;
            Text = "Fanatic";
            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            TopMost = true;
            StartPosition = FormStartPosition.Manual;
            BackColor = Color.FromArgb(0x0E, 0x0E, 0x10);
            Opacity = 0.94;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
            timer.Tick += delegate { OnTick(); };
            ApplyBounds(true);
        }

        protected override bool ShowWithoutActivation { get { return true; } }

        protected override CreateParams CreateParams
        {
            get
            {
                var cp = base.CreateParams;
                cp.ExStyle |= 0x08000000 | 0x80 | 0x8;   // NOACTIVATE | TOOLWINDOW | TOPMOST
                return cp;
            }
        }

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == 0x21) { m.Result = (IntPtr)3; return; }   // WM_MOUSEACTIVATE -> MA_NOACTIVATE: tıklayınca da odak alma
            base.WndProc(ref m);
        }

        public void Start()
        {
            CheckGame();
            if (!gameHidden) Show();
            timer.Start();
        }

        static float Ease(float k) { return 1 - (1 - k) * (1 - k) * (1 - k); }
        static int Lerp(int a, int b, float k) { return (int)Math.Round(a + (b - a) * k); }
        int RowH { get { return Theme.S(36); } }

        void ApplyBounds(bool force)
        {
            float k = Ease(expand);
            var size = new Size(Lerp(Theme.S(240), Theme.S(400), k), Lerp(RowH, Theme.S(94), k));
            var wa = Screen.PrimaryScreen.WorkingArea;
            var loc = new Point(wa.Left + (wa.Width - size.Width) / 2, wa.Top + Theme.S(8));
            if (!force && size == Size && loc == Location) return;
            SetBounds(loc.X, loc.Y, size.Width, size.Height);
            float rad = Lerp(RowH / 2, Theme.S(22), k);
            using (var p = Logo.RoundedRect(new RectangleF(0, 0, size.Width, size.Height), rad))
            {
                var old = Region;
                Region = new Region(p);
                if (old != null) old.Dispose();
            }
        }

        void CheckGame()
        {
            bool game = GameDetector.IsGame(GameDetector.QueryState(), GameDetector.ForegroundProcessName(), settings.GameList);
            if (game == gameHidden) return;
            gameHidden = game;
            if (game) Hide(); else Show();
        }

        void OnTick()
        {
            ticks++;
            if (ticks % 66 == 0) CheckGame();   // ~2 sn'de bir
            if (gameHidden || !Visible) return;
            bool inside = dragging || Bounds.Contains(Control.MousePosition);
            float target = inside ? 1 : 0;
            if (Math.Abs(target - expand) > 0.001f)
            {
                expand += (target - expand) * 0.22f;
                if (Math.Abs(target - expand) < 0.01f) expand = target;
                ApplyBounds(false);
                Invalidate();
            }
            else if (expand > 0.5f || ticks % 3 == 0) Invalidate();   // kapalıyken ~10 fps yeter
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button != MouseButtons.Left || expand < 0.9f) return;
            if (prevRect.Contains(e.Location)) ctl.Step(-1, null);
            else if (nextRect.Contains(e.Location)) ctl.Step(1, null);
            else if (sliderRect.Contains(e.Location)) { dragging = true; Capture = true; Seek(e.X); }
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            if (dragging) Seek(e.X);
            hoverPrev = prevRect.Contains(e.Location);
            hoverNext = nextRect.Contains(e.Location);
            Cursor = expand > 0.9f && (hoverPrev || hoverNext || sliderRect.Contains(e.Location)) ? Cursors.Hand : Cursors.Default;
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            dragging = false;
            Capture = false;
        }

        void Seek(int x)
        {
            if (sliderRect.Width <= 0) return;
            double u = (x - sliderRect.X) / (double)sliderRect.Width;
            ctl.SetBrightness(Math.Max(0, Math.Min(1, u)));
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.Clear(BackColor);
            Theme.Prepare(g);
            float k = Ease(expand);
            var bounds = new RectangleF(0, 0, Width - 1, Height - 1);
            float rad = Lerp(RowH / 2, Theme.S(22), k);
            using (var path = Logo.RoundedRect(bounds, rad))
            {
                using (var b = new LinearGradientBrush(new RectangleF(0, -1, Width, Height + 2), Color.FromArgb(0x20, 0x20, 0x24), Color.FromArgb(0x0D, 0x0D, 0x0F), 90f))
                    g.FillPath(b, path);
                using (var pen = new Pen(Color.FromArgb(0x36, 0x36, 0x3C))) g.DrawPath(pen, path);
            }
            using (var pen = new Pen(Color.FromArgb(22, 255, 255, 255))) g.DrawLine(pen, rad, 1, Width - rad, 1);

            var p = ctl.Params;
            var mode = StudioModes.Find(p.ModeId) ?? StudioModes.All[0];
            Color c = ctl.CurrentColor;
            int lum = Math.Max(c.R, Math.Max(c.G, c.B));
            Color strip = lum < 40 ? Theme.Mix(Color.FromArgb(0x40, 0x40, 0x46), c, lum / 40f) : c;

            // canlı renk şeridi
            var sr = new RectangleF(Theme.S(16), RowH / 2f - Theme.S(4), Theme.S(42), Theme.S(8));
            using (var glow = new GraphicsPath())
            {
                glow.AddEllipse(sr.X - Theme.S(10), sr.Y - Theme.S(10), sr.Width + Theme.S(20), sr.Height + Theme.S(20));
                using (var b = new PathGradientBrush(glow) { CenterColor = Color.FromArgb((int)(30 + 90 * lum / 255f), strip), SurroundColors = new[] { Color.FromArgb(0, strip) } })
                    g.FillPath(b, glow);
            }
            using (var sp = Logo.RoundedRect(sr, Theme.S(4)))
            using (var b = new SolidBrush(strip)) g.FillPath(b, sp);

            string pct = (int)Math.Round(p.Brightness * 100) + "%";
            TextRenderer.DrawText(g, L.T(mode.Name).ToUpper(Theme.Turkish), Theme.Caps, new Rectangle(Theme.S(70), 0, Width - Theme.S(70) - Theme.S(60), RowH), Theme.Text,
                TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding);
            TextRenderer.DrawText(g, pct, Theme.MonoSmall, new Rectangle(Width - Theme.S(60), 0, Theme.S(44), RowH), Theme.Muted,
                TextFormatFlags.VerticalCenter | TextFormatFlags.Right);

            if (k < 0.05f) { prevRect = nextRect = sliderRect = Rectangle.Empty; return; }

            // açık hal: önceki / sonraki ve parlaklık
            Color fg = Theme.Mix(BackColor, Theme.Text, k);
            int y = RowH + Theme.S(6);
            int bs = Theme.S(38);
            prevRect = new Rectangle(Theme.S(16), y, bs, bs);
            nextRect = new Rectangle(prevRect.Right + Theme.S(8), y, bs, bs);
            DrawRound(g, prevRect, hoverPrev, k, false, fg);
            DrawRound(g, nextRect, hoverNext, k, true, fg);

            sliderRect = new Rectangle(nextRect.Right + Theme.S(18), y + bs / 2 - Theme.S(12), Width - nextRect.Right - Theme.S(36), Theme.S(24));
            float cy = sliderRect.Y + sliderRect.Height / 2f;
            float xv = sliderRect.X + (float)(sliderRect.Width * Math.Max(0, Math.Min(1, p.Brightness)));
            using (var pen = new Pen(Theme.Mix(BackColor, Theme.Panel2, k), Theme.S(4)) { StartCap = LineCap.Round, EndCap = LineCap.Round })
                g.DrawLine(pen, sliderRect.X, cy, sliderRect.Right, cy);
            using (var pen = new Pen(Theme.Mix(BackColor, Theme.Signal, k), Theme.S(4)) { StartCap = LineCap.Round, EndCap = LineCap.Round })
                if (xv > sliderRect.X + 0.5f) g.DrawLine(pen, sliderRect.X, cy, xv, cy);
            float r = Theme.S(7);
            using (var b = new SolidBrush(fg)) g.FillEllipse(b, xv - r, cy - r, 2 * r, 2 * r);
            TextRenderer.DrawText(g, L.T("Parlaklık"), Theme.Small, new Point(sliderRect.X, sliderRect.Y - Theme.S(14)), Theme.Mix(BackColor, Theme.Muted, k));
        }

        void DrawRound(Graphics g, Rectangle r, bool hover, float k, bool next, Color fg)
        {
            Color fill = Theme.Mix(BackColor, hover ? Theme.Mix(Theme.Panel2, Color.White, 0.08f) : Theme.Panel2, k);
            using (var b = new SolidBrush(fill)) g.FillEllipse(b, r);
            float cx = r.X + r.Width / 2f, cy = r.Y + r.Height / 2f, s = Theme.S(5);
            float dx = next ? -s / 2 : s / 2;
            using (var pen = new Pen(fg, Theme.S(2)) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round })
                g.DrawLines(pen, next
                    ? new[] { new PointF(cx + dx, cy - s), new PointF(cx + dx + s, cy), new PointF(cx + dx, cy + s) }
                    : new[] { new PointF(cx + dx, cy - s), new PointF(cx + dx - s, cy), new PointF(cx + dx, cy + s) });
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) timer.Dispose();
            base.Dispose(disposing);
        }
    }
}
