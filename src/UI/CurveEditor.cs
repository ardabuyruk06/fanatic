using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace Pervane.UI
{
    // Fareyle sürüklenen 8 noktalı fan eğrisi. X: 20..110 °C, Y: 0..100 %.
    class CurveEditor : Control
    {
        FanCurve curve = FanCurve.FullSpeed();
        int dragIndex = -1;
        public Color LineColor = Theme.Accent;
        public string Title = "";
        public float CurrentTemp = -1;
        public event EventHandler CurveChanged;

        public FanCurve Curve
        {
            get { return curve.Clone(); }
            set { curve = value.Fixed(); Invalidate(); }
        }

        public CurveEditor()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
            BackColor = Theme.Panel;
        }

        Rectangle Plot()
        {
            int left = Theme.S(42), top = Theme.S(30), right = Theme.S(14), bottom = Theme.S(28);
            return new Rectangle(left, top, Width - left - right, Height - top - bottom);
        }

        PointF ToScreen(int temp, int speed)
        {
            var p = Plot();
            return new PointF(
                p.Left + p.Width * (temp - FanCurve.MinTemp) / (float)(FanCurve.MaxTemp - FanCurve.MinTemp),
                p.Bottom - p.Height * speed / 100f);
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            for (int i = 0; i < FanCurve.Points; i++)
            {
                var pt = ToScreen(curve.Temps[i], curve.Speeds[i]);
                if (Math.Abs(pt.X - e.X) < Theme.S(12) && Math.Abs(pt.Y - e.Y) < Theme.S(12)) { dragIndex = i; Capture = true; return; }
            }
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            if (dragIndex < 0)
            {
                bool near = false;
                for (int i = 0; i < FanCurve.Points; i++)
                {
                    var pt = ToScreen(curve.Temps[i], curve.Speeds[i]);
                    if (Math.Abs(pt.X - e.X) < Theme.S(12) && Math.Abs(pt.Y - e.Y) < Theme.S(12)) near = true;
                }
                Cursor = near ? Cursors.Hand : Cursors.Default;
                return;
            }
            var p = Plot();
            int t = (int)Math.Round(FanCurve.MinTemp + (e.X - p.Left) * (FanCurve.MaxTemp - FanCurve.MinTemp) / (float)p.Width);
            int s = (int)Math.Round((p.Bottom - e.Y) * 100f / p.Height);
            int minT = dragIndex == 0 ? FanCurve.MinTemp : curve.Temps[dragIndex - 1] + 1;
            int maxT = dragIndex == FanCurve.Points - 1 ? FanCurve.MaxTemp : curve.Temps[dragIndex + 1] - 1;
            int minS = dragIndex == 0 ? 0 : curve.Speeds[dragIndex - 1];
            int maxS = dragIndex == FanCurve.Points - 1 ? 100 : curve.Speeds[dragIndex + 1];
            curve.Temps[dragIndex] = (byte)Math.Max(minT, Math.Min(maxT, t));
            curve.Speeds[dragIndex] = (byte)Math.Max(minS, Math.Min(maxS, s));
            Invalidate();
            if (CurveChanged != null) CurveChanged(this, EventArgs.Empty);
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            dragIndex = -1;
            Capture = false;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.Clear(BackColor);
            Theme.Prepare(g);
            var p = Plot();
            if (p.Width < 20 || p.Height < 20) return;
            TextRenderer.DrawText(g, Title, Theme.Bold, new Point(0, 0), Theme.Text);

            using (var grid = new Pen(Theme.Border))
            {
                grid.DashStyle = DashStyle.Dot;
                for (int s = 0; s <= 100; s += 25)
                {
                    var y = ToScreen(FanCurve.MinTemp, s).Y;
                    g.DrawLine(grid, p.Left, y, p.Right, y);
                    var lbl = s + "%";
                    var sz = TextRenderer.MeasureText(lbl, Theme.Small);
                    TextRenderer.DrawText(g, lbl, Theme.Small, new Point(p.Left - sz.Width - Theme.S(4), (int)y - sz.Height / 2), Theme.Muted);
                }
                for (int t = 30; t <= 110; t += 20)
                {
                    var x = ToScreen(t, 0).X;
                    g.DrawLine(grid, x, p.Top, x, p.Bottom);
                    TextRenderer.DrawText(g, t + "°", Theme.Small, new Point((int)x - Theme.S(10), p.Bottom + Theme.S(6)), Theme.Muted);
                }
            }

            if (CurrentTemp >= FanCurve.MinTemp && CurrentTemp <= FanCurve.MaxTemp)
                using (var pen = new Pen(Color.FromArgb(160, Theme.Text), Theme.S(1)))
                {
                    pen.DashStyle = DashStyle.Dash;
                    var x = ToScreen((int)CurrentTemp, 0).X;
                    g.DrawLine(pen, x, p.Top, x, p.Bottom);
                }

            var pts = new PointF[FanCurve.Points];
            for (int i = 0; i < FanCurve.Points; i++) pts[i] = ToScreen(curve.Temps[i], curve.Speeds[i]);

            using (var area = new GraphicsPath())
            {
                area.AddLine(pts[0].X, p.Bottom, pts[0].X, pts[0].Y);
                area.AddLines(pts);
                area.AddLine(pts[FanCurve.Points - 1].X, pts[FanCurve.Points - 1].Y, pts[FanCurve.Points - 1].X, p.Bottom);
                area.CloseFigure();
                using (var b = new SolidBrush(Color.FromArgb(40, LineColor))) g.FillPath(b, area);
            }
            using (var pen = new Pen(LineColor, Theme.S(2.5f))) g.DrawLines(pen, pts);

            for (int i = 0; i < FanCurve.Points; i++)
            {
                float r = Theme.S(i == dragIndex ? 7 : 5.5f);
                using (var b = new SolidBrush(Theme.Panel)) g.FillEllipse(b, pts[i].X - r, pts[i].Y - r, 2 * r, 2 * r);
                using (var pen = new Pen(LineColor, Theme.S(2.5f))) g.DrawEllipse(pen, pts[i].X - r, pts[i].Y - r, 2 * r, 2 * r);
                if (i == dragIndex)
                    TextRenderer.DrawText(g, curve.Temps[i] + "° → " + curve.Speeds[i] + "%", Theme.Small,
                        new Point((int)pts[i].X + Theme.S(10), (int)pts[i].Y - Theme.S(22)), Theme.Text);
            }
        }
    }
}
