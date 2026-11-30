using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace Fanatic.UI
{
    // Son N örneği çizen basit çizgi grafiği (örneğin son 2 dakikanın fan devri).
    class LiveChart : Control
    {
        class Series
        {
            public string Name;
            public Color Color;
            public float[] Values;
        }

        readonly List<Series> series = new List<Series>();
        readonly int capacity;
        int count;
        public string Title = "";
        public string Unit = "";
        public float MinMax = 100f;    // Y ekseninin en az üst sınırı
        public bool AutoMax;

        public LiveChart(int capacity)
        {
            this.capacity = capacity;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
            BackColor = Theme.Panel;
        }

        public void AddSeries(string name, Color color)
        {
            var v = new float[capacity];
            for (int i = 0; i < capacity; i++) v[i] = float.NaN;
            series.Add(new Series { Name = name, Color = color, Values = v });
        }

        // Her seri için bir değer; okunamayan değer için negatif ver.
        public void Push(params float[] values)
        {
            for (int s = 0; s < series.Count; s++)
            {
                var arr = series[s].Values;
                Array.Copy(arr, 1, arr, 0, capacity - 1);
                arr[capacity - 1] = s < values.Length && values[s] >= 0 ? values[s] : float.NaN;
            }
            count = Math.Min(capacity, count + 1);
            Invalidate();
        }

        float CurrentMax()
        {
            float max = MinMax;
            if (!AutoMax) return max;
            foreach (var s in series)
                foreach (var v in s.Values)
                    if (!float.IsNaN(v) && v > max) max = v;
            return (float)(Math.Ceiling(max / 1000.0) * 1000.0);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.Clear(BackColor);
            Theme.Prepare(g);

            int left = Theme.S(46), top = Theme.S(30), right = Theme.S(8), bottom = Theme.S(8);
            var plot = new Rectangle(left, top, Width - left - right, Height - top - bottom);
            if (plot.Width < 10 || plot.Height < 10) return;

            TextRenderer.DrawText(g, Title, Theme.Bold, new Point(0, 0), Theme.Text);
            int lx = Width - right;
            for (int i = series.Count - 1; i >= 0; i--)
            {
                var sz = TextRenderer.MeasureText(series[i].Name, Theme.Small);
                lx -= sz.Width;
                TextRenderer.DrawText(g, series[i].Name, Theme.Small, new Point(lx, Theme.S(2)), Theme.Muted);
                using (var b = new SolidBrush(series[i].Color))
                    g.FillEllipse(b, lx - Theme.S(10), Theme.S(6), Theme.S(8), Theme.S(8));
                lx -= Theme.S(20);
            }

            float max = CurrentMax();
            using (var grid = new Pen(Theme.Border))
            {
                grid.DashStyle = DashStyle.Dot;
                for (int i = 0; i <= 4; i++)
                {
                    int y = plot.Top + plot.Height * i / 4;
                    g.DrawLine(grid, plot.Left, y, plot.Right, y);
                    var label = ((int)(max * (4 - i) / 4)).ToString();
                    var sz = TextRenderer.MeasureText(label, Theme.Small);
                    TextRenderer.DrawText(g, label, Theme.Small, new Point(plot.Left - sz.Width - Theme.S(4), y - sz.Height / 2), Theme.Muted);
                }
            }

            foreach (var s in series)
            {
                var pts = new List<PointF>();
                for (int i = 0; i < capacity; i++)
                {
                    float v = s.Values[i];
                    if (float.IsNaN(v)) { DrawLine(g, s.Color, pts); pts.Clear(); continue; }
                    float x = plot.Left + plot.Width * i / (float)(capacity - 1);
                    float y = plot.Bottom - plot.Height * Math.Min(1f, v / max);
                    pts.Add(new PointF(x, y));
                }
                DrawLine(g, s.Color, pts);
            }

            if (count == 0)
                TextRenderer.DrawText(g, L.T("Veri bekleniyor…"), Theme.Small, plot, Theme.Muted, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
        }

        static void DrawLine(Graphics g, Color c, List<PointF> pts)
        {
            if (pts.Count < 2) return;
            using (var pen = new Pen(c, Theme.S(2)))
            {
                pen.LineJoin = LineJoin.Round;
                g.DrawLines(pen, pts.ToArray());
            }
        }
    }
}
