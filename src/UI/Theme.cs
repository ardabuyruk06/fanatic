using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace Fanatic.UI
{
    static class Theme
    {
        // Yalnızca siyah, gri tonları ve beyaz.
        public static readonly Color Bg = Color.FromArgb(0x0D, 0x0D, 0x0E);
        public static readonly Color Panel = Color.FromArgb(0x16, 0x16, 0x18);
        public static readonly Color Panel2 = Color.FromArgb(0x20, 0x20, 0x23);
        public static readonly Color Border = Color.FromArgb(0x2B, 0x2B, 0x2F);
        public static readonly Color Text = Color.FromArgb(0xED, 0xED, 0xEF);
        public static readonly Color Muted = Color.FromArgb(0x86, 0x86, 0x8C);
        public static readonly Color Accent = Color.FromArgb(0xF4, 0xF4, 0xF5);   // vurgu: beyaz
        public static readonly Color SignalDefault = Color.FromArgb(0xE5, 0x48, 0x4D);
        public static Color Signal = SignalDefault;   // sinyal kırmızısı: yalnızca etkin/seçili işaretler (atmosfer seçilince ölçülü bir tona döner)
        public static readonly Color Gpu = Color.FromArgb(0x8E, 0x8E, 0x94);      // GPU serisi: gri
        public static readonly Color Good = Color.FromArgb(0xC9, 0xC9, 0xCD);
        public static readonly Color Warn = Color.FromArgb(0xE2, 0xE2, 0xE5);
        public static readonly Color Bad = Color.FromArgb(0xFF, 0xFF, 0xFF);
        public static readonly Color Rail = Color.FromArgb(0x0A, 0x0A, 0x0B);     // sol menü zemini
        public static readonly Color Dim = Color.FromArgb(0x5C, 0x5C, 0x62);      // ikincil etiketler

        public static readonly Font Body = new Font("Segoe UI", 10f);
        public static readonly Font Small = new Font("Segoe UI", 8.5f);
        public static readonly Font Bold = new Font("Segoe UI Semibold", 10f);
        public static readonly Font H2 = new Font("Segoe UI Semibold", 12f);
        public static readonly Font Title = new Font("Segoe UI Semibold", 17f);
        public static readonly Font Big = new Font("Segoe UI Semibold", 22f);
        public static readonly Font Mono = MonoFont(9.5f);
        public static readonly Font MonoSmall = MonoFont(8.5f);
        public static readonly Font MonoBig = MonoFont(17f);
        public static readonly Font Gauge = MonoFont(30f);
        public static readonly Font Caps = new Font("Segoe UI Semibold", 8.5f);
        public static readonly Font Display = new Font("Segoe UI Light", 30f);

        // Harf aralıklı başlık (ör. F A N A T I C)
        public static void DrawSpaced(Graphics g, string text, Font font, Color color, int x, int y, float spacing)
        {
            float cx = x;
            foreach (var ch in text)
            {
                var s = ch.ToString();
                TextRenderer.DrawText(g, s, font, new Point((int)cx, y), color, TextFormatFlags.NoPadding);
                cx += TextRenderer.MeasureText(g, s, font, Size.Empty, TextFormatFlags.NoPadding).Width + spacing;
            }
        }

        public static Font MonoFont(float size)
        {
            foreach (var name in new[] { "Cascadia Mono", "Consolas" })
                using (var f = new Font(name, size)) if (f.Name == name) return new Font(name, size);
            return new Font(FontFamily.GenericMonospace, size);
        }

        // Büyük harfe çevirme kültürü: seçili dile göre (Türkçede i -> İ, İngilizcede i -> I).
        static readonly System.Globalization.CultureInfo TrCulture = new System.Globalization.CultureInfo("tr-TR");
        static readonly System.Globalization.CultureInfo EnCulture = new System.Globalization.CultureInfo("en-US");
        public static System.Globalization.CultureInfo Turkish { get { return L.Lang == "tr" ? TrCulture : EnCulture; } }

        public static float ScaleFactor = 1f;
        public static int S(float v) { return (int)Math.Round(v * ScaleFactor); }

        public static void Init(Control c)
        {
            using (var g = c.CreateGraphics()) ScaleFactor = g.DpiX / 96f;
        }

        public static void Prepare(Graphics g)
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
        }

        public static void Fill(Graphics g, Rectangle r, Color c, int radius)
        {
            using (var p = Logo.RoundedRect(r, radius))
            using (var b = new SolidBrush(c))
                g.FillPath(b, p);
        }

        public static Color Mix(Color a, Color b, float t)
        {
            return Color.FromArgb((int)(a.R + (b.R - a.R) * t), (int)(a.G + (b.G - a.G) * t), (int)(a.B + (b.B - a.B) * t));
        }

        [DllImport("dwmapi.dll")]
        static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int value, int size);

        // Windows 11: pencere kenar rengi (DWMWA_BORDER_COLOR, COLORREF). Eski sürümlerde sessizce yok sayılır.
        public static void SetBorderColor(IntPtr hwnd, int colorRef)
        {
            try { DwmSetWindowAttribute(hwnd, 34, ref colorRef, 4); }
            catch (Exception) { }
        }

        public static void DarkTitleBar(IntPtr hwnd)
        {
            try
            {
                int on = 1;
                DwmSetWindowAttribute(hwnd, 20, ref on, 4);
            }
            catch (Exception) { }
        }

        [DllImport("uxtheme.dll", CharSet = CharSet.Unicode)]
        static extern int SetWindowTheme(IntPtr hwnd, string app, string idList);

        // Koyu kaydırma çubukları ve liste başlıkları (Windows 10 1809 ve sonrası).
        public static void DarkScroll(Control c)
        {
            EventHandler apply = delegate { try { SetWindowTheme(c.Handle, "DarkMode_Explorer", null); } catch (Exception) { } };
            if (c.IsHandleCreated) apply(c, EventArgs.Empty); else c.HandleCreated += apply;
        }

        public static void DoubleBuffer(Control c)
        {
            typeof(Control).GetProperty("DoubleBuffered", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)
                .SetValue(c, true, null);
        }
    }

    // Yuvarlak köşeli, koyu kart. Arka planı OnPaintBackground'da çizer ki şeffaf etiketler doğru görünsün.
    class Card : Panel
    {
        public Color Fill = Theme.Panel;

        public Card()
        {
            DoubleBuffered = true;
            ResizeRedraw = true;
            BackColor = Theme.Bg;
            Padding = new Padding(Theme.S(16));
        }

        protected override void OnPaintBackground(PaintEventArgs e)
        {
            e.Graphics.Clear(Parent != null ? Parent.BackColor : Theme.Bg);
            Theme.Prepare(e.Graphics);
            var r = new Rectangle(0, 0, Width - 1, Height - 1);
            Theme.Fill(e.Graphics, r, Fill, Theme.S(8));
            using (var p = Logo.RoundedRect(r, Theme.S(8)))
            using (var pen = new Pen(Theme.Border)) e.Graphics.DrawPath(pen, p);
        }
    }

    class FlatButton : Control
    {
        bool hover, selected;
        public string SubText;
        public Color AccentColor = Color.Empty;   // boşsa o anki Theme.Signal
        public bool Primary;

        public bool Selected { get { return selected; } set { selected = value; Invalidate(); } }

        public FlatButton(string text)
        {
            Text = text;
            Font = Theme.Bold;
            ForeColor = Theme.Text;
            Cursor = Cursors.Hand;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint
                     | ControlStyles.ResizeRedraw | ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.Transparent;
            Size = new Size(Theme.S(120), Theme.S(36));
        }

        protected override void OnMouseEnter(EventArgs e) { hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { hover = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnEnabledChanged(EventArgs e) { Invalidate(); base.OnEnabledChanged(e); }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            Theme.Prepare(g);
            var r = new Rectangle(0, 0, Width - 1, Height - 1);
            Color accent = AccentColor.IsEmpty ? Theme.Signal : AccentColor;
            Color fill = Primary ? Theme.Accent : selected ? Theme.Mix(Theme.Panel2, accent, 0.10f) : Theme.Panel2;
            if (hover && Enabled) fill = Theme.Mix(fill, Color.White, 0.08f);
            if (!Enabled) fill = Theme.Mix(fill, Theme.Bg, 0.5f);
            Theme.Fill(g, r, fill, Theme.S(6));
            if (selected)
                using (var p = Logo.RoundedRect(new RectangleF(1, 1, Width - 3, Height - 3), Theme.S(6)))
                using (var pen = new Pen(accent, Theme.S(2)))
                    g.DrawPath(pen, p);

            var textColor = Enabled ? (Primary ? Theme.Bg : Theme.Text) : Theme.Muted;
            if (string.IsNullOrEmpty(SubText))
            {
                TextRenderer.DrawText(g, Text, Font, r, textColor, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
            }
            else
            {
                var top = new Rectangle(0, Height / 2 - Theme.S(20), Width, Theme.S(22));
                var bottom = new Rectangle(0, Height / 2 + Theme.S(1), Width, Theme.S(20));
                TextRenderer.DrawText(g, Text, Theme.H2, top, textColor, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
                TextRenderer.DrawText(g, SubText, Theme.Small, bottom, Theme.Muted, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
            }
        }
    }

    // Tek bir canlı değer kutucuğu: başlık, büyük değer, alt satır.
    class StatTile : Control
    {
        public string Caption = "", Value = "—", Unit = "", Footer = "";
        public Color ValueColor = Theme.Text;

        public StatTile()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
            BackColor = Theme.Bg;
        }

        public void Set(string value, string footer, Color color)
        {
            Value = value; Footer = footer; ValueColor = color;
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.Clear(Theme.Bg);
            Theme.Prepare(g);
            Theme.Fill(g, new Rectangle(0, 0, Width - 1, Height - 1), Theme.Panel, Theme.S(12));
            int pad = Theme.S(14);
            TextRenderer.DrawText(g, Caption, Theme.Small, new Point(pad, pad), Theme.Muted);
            var size = TextRenderer.MeasureText(g, Value, Theme.Big);
            TextRenderer.DrawText(g, Value, Theme.Big, new Point(pad - Theme.S(4), pad + Theme.S(16)), ValueColor);
            TextRenderer.DrawText(g, Unit, Theme.Body, new Point(pad - Theme.S(8) + size.Width, pad + Theme.S(30)), Theme.Muted);
            TextRenderer.DrawText(g, Footer, Theme.Small, new Point(pad, Height - pad - Theme.S(14)), Theme.Muted);
        }
    }
}
