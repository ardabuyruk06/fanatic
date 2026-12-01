using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Windows.Forms;

namespace Fanatic.UI
{
    // Yeni güncelleme gelince sağdan açılan uyarı paneli: her öğe için "İndir…" (izin penceresi), "Tümünü gördüm".
    class UpdateAlertPanel : Panel
    {
        readonly List<UpdateItem> items = new List<UpdateItem>();
        readonly FlowLayoutPanel list = new FlowLayoutPanel();
        readonly Label header = new Label();
        public event EventHandler Changed;

        public int Count { get { return items.Count; } }

        public UpdateAlertPanel()
        {
            Dock = DockStyle.Right;
            Width = Theme.S(360);
            BackColor = Theme.Rail;
            Padding = new Padding(Theme.S(22), Theme.S(22), Theme.S(18), Theme.S(18));
            Visible = false;

            var top = new Panel { Dock = DockStyle.Top, Height = Theme.S(70), BackColor = Theme.Rail };
            header.Font = Theme.H2;
            header.ForeColor = Theme.Text;
            header.AutoSize = true;
            header.Location = new Point(0, 0);
            var sub = new Label { Text = L.T("ASUS'tan yeni sürümler geldi."), Font = Theme.Small, ForeColor = Theme.Muted, AutoSize = true, Location = new Point(0, Theme.S(30)) };
            var close = new Label { Text = "✕", Font = Theme.H2, ForeColor = Theme.Muted, AutoSize = true, Cursor = Cursors.Hand, Anchor = AnchorStyles.Top | AnchorStyles.Right };
            close.Location = new Point(top.Width - Theme.S(24), 0);
            top.Resize += delegate { close.Left = top.Width - close.Width; };
            close.Click += delegate { Visible = false; };
            top.Controls.Add(header);
            top.Controls.Add(sub);
            top.Controls.Add(close);

            var bottom = new Panel { Dock = DockStyle.Bottom, Height = Theme.S(48), BackColor = Theme.Rail };
            var seen = new FlatButton(L.T("Tümünü gördüm")) { Width = Theme.S(160), Height = Theme.S(36), Location = new Point(0, Theme.S(10)) };
            seen.Click += delegate { Clear(); Visible = false; };
            bottom.Controls.Add(seen);

            list.Dock = DockStyle.Fill;
            list.FlowDirection = FlowDirection.TopDown;
            list.WrapContents = false;
            list.AutoScroll = true;
            list.BackColor = Theme.Rail;
            Theme.DarkScroll(list);

            Controls.Add(list);
            Controls.Add(bottom);
            Controls.Add(top);
            Render();
        }

        public void Add(IEnumerable<UpdateItem> fresh)
        {
            foreach (var i in fresh)
                if (!items.Any(x => UpdateTracker.Key(x) == UpdateTracker.Key(i))) items.Add(i);
            Render();
        }

        public void Clear()
        {
            items.Clear();
            Render();
        }

        void Remove(UpdateItem i)
        {
            items.Remove(i);
            Render();
            if (items.Count == 0) Visible = false;
        }

        void Render()
        {
            header.Text = items.Count == 1 ? L.T("1 yeni güncelleme") : L.F("{0} yeni güncelleme", items.Count);
            list.SuspendLayout();
            foreach (Control c in list.Controls.Cast<Control>().ToList()) c.Dispose();
            list.Controls.Clear();
            foreach (var item in items)
            {
                var it = item;
                var row = new Panel { Width = Width - Padding.Horizontal - Theme.S(20), Height = Theme.S(96), BackColor = Theme.Panel, Margin = new Padding(0, 0, 0, Theme.S(10)) };
                row.Paint += delegate (object s, PaintEventArgs e)
                {
                    using (var p = new Pen(Theme.Border)) e.Graphics.DrawRectangle(p, 0, 0, row.Width - 1, row.Height - 1);
                    using (var b = new SolidBrush(Theme.Signal)) e.Graphics.FillRectangle(b, 0, 0, Theme.S(3), row.Height);
                };
                var title = new Label { Text = SafeDownload.CleanText(it.Title), Font = Theme.Bold, ForeColor = Theme.Text, AutoEllipsis = true, Location = new Point(Theme.S(14), Theme.S(10)), Size = new Size(row.Width - Theme.S(28), Theme.S(22)) };
                var meta = new Label { Text = SafeDownload.CleanText(it.Version) + "  ·  " + it.ReleaseDate + "  ·  " + it.FileSize, Font = Theme.MonoSmall, ForeColor = Theme.Muted, AutoEllipsis = true, Location = new Point(Theme.S(14), Theme.S(34)), Size = new Size(row.Width - Theme.S(28), Theme.S(18)) };
                var get = new FlatButton(L.T("İndir…")) { Primary = true, Width = Theme.S(96), Height = Theme.S(30), Location = new Point(Theme.S(14), Theme.S(58)) };
                var later = new FlatButton(L.T("Gizle")) { Width = Theme.S(80), Height = Theme.S(30), Location = new Point(Theme.S(118), Theme.S(58)) };
                get.Click += delegate { using (var dlg = new DownloadDialog(it)) dlg.ShowDialog(FindForm()); };
                later.Click += delegate { Remove(it); };
                row.Controls.Add(title);
                row.Controls.Add(meta);
                row.Controls.Add(get);
                row.Controls.Add(later);
                list.Controls.Add(row);
            }
            list.ResumeLayout();
            if (Changed != null) Changed(this, EventArgs.Empty);
        }
    }

    // Sol menüdeki zil: bekleyen güncelleme sayısını rozetle gösterir; tıklayınca paneli açar.
    class BellButton : Control
    {
        int count;
        bool hover;
        public int Count { get { return count; } set { count = value; Invalidate(); } }

        public BellButton()
        {
            Size = new Size(Theme.S(34), Theme.S(34));
            Cursor = Cursors.Hand;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Theme.Rail;
        }

        protected override void OnMouseEnter(EventArgs e) { hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { hover = false; Invalidate(); base.OnMouseLeave(e); }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.Clear(hover ? Theme.Panel2 : Theme.Rail);
            Theme.Prepare(g);
            float s = Width / 34f;
            var color = count > 0 ? Theme.Text : Theme.Dim;
            using (var pen = new Pen(color, 1.6f * s))
            using (var path = new GraphicsPath())
            {
                // zil gövdesi
                path.AddArc(10 * s, 7 * s, 14 * s, 14 * s, 180, 180);
                path.AddLine(24 * s, 14 * s, 25 * s, 23 * s);
                path.AddLine(25 * s, 23 * s, 9 * s, 23 * s);
                path.AddLine(9 * s, 23 * s, 10 * s, 14 * s);
                path.CloseFigure();
                g.DrawPath(pen, path);
                g.DrawArc(pen, 14.5f * s, 23 * s, 5 * s, 4 * s, 0, 180);
            }
            if (count > 0)
            {
                var badge = new RectangleF(19 * s, 3 * s, 13 * s, 13 * s);
                using (var b = new SolidBrush(Theme.Signal)) g.FillEllipse(b, badge);
                string t = count > 9 ? "9+" : count.ToString();
                TextRenderer.DrawText(g, t, Theme.MonoSmall, Rectangle.Round(badge), Color.White, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
            }
        }
    }
}
