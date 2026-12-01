using System;
using System.Drawing;
using System.Windows.Forms;

namespace Fanatic.UI
{
    // Kısayolla mod değişince ekranın altında beliren, odağı çalmayan küçük bildirim.
    class Osd : Form
    {
        static Osd instance;
        string title = "", caption = "";
        readonly Timer hold = new Timer { Interval = 1500 };
        readonly Timer fade = new Timer { Interval = 30 };

        Osd()
        {
            FormBorderStyle = FormBorderStyle.None;
            TopMost = true;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.Manual;
            BackColor = Theme.Bg;
            Size = new Size(Theme.S(280), Theme.S(74));
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint, true);
            hold.Tick += delegate { hold.Stop(); fade.Start(); };
            fade.Tick += delegate
            {
                Opacity = Math.Max(0, Opacity - 0.08);
                if (Opacity <= 0) { fade.Stop(); Hide(); }
            };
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

        public static void ShowMessage(string title, string caption)
        {
            if (instance == null || instance.IsDisposed) instance = new Osd();
            instance.title = title;
            instance.caption = caption;
            var area = Screen.PrimaryScreen.WorkingArea;
            instance.Location = new Point(area.Left + (area.Width - instance.Width) / 2, area.Bottom - instance.Height - Theme.S(80));
            instance.fade.Stop();
            instance.Opacity = 0.96;
            instance.Show();
            instance.Invalidate();
            instance.hold.Stop();
            instance.hold.Start();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.Clear(Theme.Bg);
            Theme.Prepare(g);
            var r = new Rectangle(0, 0, Width - 1, Height - 1);
            Theme.Fill(g, r, Theme.Panel, Theme.S(10));
            using (var p = Logo.RoundedRect(r, Theme.S(10)))
            using (var pen = new Pen(Theme.Border)) g.DrawPath(pen, p);
            using (var b = new SolidBrush(Theme.Signal)) g.FillRectangle(b, Theme.S(1), Theme.S(14), Theme.S(3), Height - Theme.S(28));
            TextRenderer.DrawText(g, title, Theme.H2, new Point(Theme.S(22), Theme.S(12)), Theme.Text);
            TextRenderer.DrawText(g, caption, Theme.Small, new Point(Theme.S(22), Theme.S(44)), Theme.Muted);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) { hold.Dispose(); fade.Dispose(); }
            base.Dispose(disposing);
        }
    }
}
