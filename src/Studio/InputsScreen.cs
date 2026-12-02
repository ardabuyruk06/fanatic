using System;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Threading;

namespace Fanatic.Studio
{
    // Ana ekranın ortadaki %50'lik bölümünün baskın rengini ~20 FPS okur (ekran ambiyansı).
    // GDI: ekran DC'si -> 32x18'lik DIB'e HALFTONE StretchBlt. Bellek DC'si ve DIB iş parçacığı boyunca bir kez açılır,
    // ekran DC'si her karede alınıp bırakılır; GDI tutamağı sızmaz. Stop() iş parçacığı bitene kadar bekler.
    public class ScreenSampler : IDisposable
    {
        public const int SampleW = 32, SampleH = 18;
        const double SatBoost = 1.35, Alpha = 0.25;
        const int FrameMs = 50;

        readonly object gate = new object();
        Thread thread;
        ManualResetEvent stopEvt;
        volatile int argb = unchecked((int)0xFF000000);

        public Color Current { get { return Color.FromArgb(argb); } }

        public bool Running
        {
            get { lock (gate) return thread != null && thread.IsAlive; }
        }

        public void Start()
        {
            lock (gate)
            {
                if (thread != null && thread.IsAlive) return;
                stopEvt = new ManualResetEvent(false);
                thread = new Thread(Loop) { IsBackground = true, Name = "Fanatic ScreenSampler" };
                thread.Start(stopEvt);
            }
        }

        public void Stop()
        {
            Thread t; ManualResetEvent e;
            lock (gate) { t = thread; e = stopEvt; thread = null; stopEvt = null; }
            if (t == null) return;
            e.Set();
            if (t != Thread.CurrentThread) t.Join();
            e.Close();
        }

        public void Dispose() { Stop(); }

        void Loop(object state)
        {
            var stop = (ManualResetEvent)state;
            IntPtr memDc = IntPtr.Zero, dib = IntPtr.Zero, oldBmp = IntPtr.Zero, bits;
            var buf = new byte[SampleW * SampleH * 4];
            double r = 0, g = 0, b = 0;
            bool first = true;
            try
            {
                memDc = CreateCompatibleDC(IntPtr.Zero);
                var bmi = new BITMAPINFOHEADER
                {
                    biSize = (uint)Marshal.SizeOf(typeof(BITMAPINFOHEADER)),
                    biWidth = SampleW, biHeight = -SampleH, biPlanes = 1, biBitCount = 32, biCompression = 0
                };
                dib = CreateDIBSection(memDc, ref bmi, 0, out bits, IntPtr.Zero, 0);
                if (memDc == IntPtr.Zero || dib == IntPtr.Zero || bits == IntPtr.Zero) return;
                oldBmp = SelectObject(memDc, dib);
                SetStretchBltMode(memDc, HALFTONE);
                SetBrushOrgEx(memDc, 0, 0, IntPtr.Zero);

                do
                {
                    if (!Grab(memDc)) continue;   // güvenli masaüstü (UAC) vb.: önceki renk kalır
                    GdiFlush();
                    Marshal.Copy(bits, buf, 0, buf.Length);
                    var target = Boost(Dominant(buf, SampleW, SampleH), SatBoost);
                    if (first) { r = target.R; g = target.G; b = target.B; first = false; }
                    else
                    {
                        r += (target.R - r) * Alpha;
                        g += (target.G - g) * Alpha;
                        b += (target.B - b) * Alpha;
                    }
                    argb = Color.FromArgb(255, Clamp255(r), Clamp255(g), Clamp255(b)).ToArgb();
                }
                while (!stop.WaitOne(FrameMs));
            }
            catch (Exception) { }
            finally
            {
                if (oldBmp != IntPtr.Zero) SelectObject(memDc, oldBmp);
                if (dib != IntPtr.Zero) DeleteObject(dib);
                if (memDc != IntPtr.Zero) DeleteDC(memDc);
            }
        }

        static bool Grab(IntPtr memDc)
        {
            var screen = GetDC(IntPtr.Zero);
            if (screen == IntPtr.Zero) return false;
            try
            {
                // DESKTOPHORZRES/VERTRES fiziksel çözünürlüğü verir; DPI'den habersiz süreçte de merkez doğru kalır.
                int w = GetDeviceCaps(screen, DESKTOPHORZRES), h = GetDeviceCaps(screen, DESKTOPVERTRES);
                if (w <= 0 || h <= 0) return false;
                return StretchBlt(memDc, 0, 0, SampleW, SampleH, screen, w / 4, h / 4, w / 2, h / 2, SRCCOPY);
            }
            finally { ReleaseDC(IntPtr.Zero, screen); }
        }

        // Doygunluk ağırlıklı ortalama: ağırlık = s² + 0.05. Gri/siyah alanlar rengi soldurmaz ama tamamen gri ekran griyi verir.
        public static Color Dominant(byte[] bgra, int w, int h)
        {
            int n = Math.Min(w * h, bgra == null ? 0 : bgra.Length / 4);
            double sr = 0, sg = 0, sb = 0, sw = 0;
            for (int i = 0; i < n; i++)
            {
                int b = bgra[i * 4], g = bgra[i * 4 + 1], r = bgra[i * 4 + 2];
                int max = Math.Max(r, Math.Max(g, b)), min = Math.Min(r, Math.Min(g, b));
                double s = max == 0 ? 0 : (max - min) / (double)max;
                double wt = s * s + 0.05;
                sr += r * wt; sg += g * wt; sb += b * wt; sw += wt;
            }
            if (sw <= 0) return Color.FromArgb(255, 0, 0, 0);
            return Color.FromArgb(255, Clamp255(sr / sw), Clamp255(sg / sw), Clamp255(sb / sw));
        }

        // HSV doygunluğunu sat ile çarpar (0..1'e sıkıştırır); ton ve parlaklık aynı kalır.
        public static Color Boost(Color c, double sat)
        {
            double r = c.R / 255.0, g = c.G / 255.0, b = c.B / 255.0;
            double max = Math.Max(r, Math.Max(g, b)), min = Math.Min(r, Math.Min(g, b)), d = max - min;
            if (max <= 0 || d <= 0) return Color.FromArgb(255, c.R, c.G, c.B);
            double hue;
            if (max == r) hue = ((g - b) / d) % 6;
            else if (max == g) hue = (b - r) / d + 2;
            else hue = (r - g) / d + 4;
            if (hue < 0) hue += 6;
            double s = Math.Max(0, Math.Min(1, d / max * sat)), v = max;

            int i = (int)Math.Floor(hue) % 6;
            double f = hue - Math.Floor(hue);
            double p = v * (1 - s), q = v * (1 - s * f), t = v * (1 - s * (1 - f));
            double ro, go, bo;
            switch (i)
            {
                case 0: ro = v; go = t; bo = p; break;
                case 1: ro = q; go = v; bo = p; break;
                case 2: ro = p; go = v; bo = t; break;
                case 3: ro = p; go = q; bo = v; break;
                case 4: ro = t; go = p; bo = v; break;
                default: ro = v; go = p; bo = q; break;
            }
            return Color.FromArgb(255, Clamp255(ro * 255), Clamp255(go * 255), Clamp255(bo * 255));
        }

        // Üstel yumuşatma: prev + (next - prev) * alpha, yuvarlanmış. (Örnekleyicinin kendisi birikmiş değeri double tutar.)
        public static Color Ema(Color prev, Color next, double alpha)
        {
            alpha = Math.Max(0, Math.Min(1, alpha));
            return Color.FromArgb(255,
                Clamp255(prev.R + (next.R - prev.R) * alpha),
                Clamp255(prev.G + (next.G - prev.G) * alpha),
                Clamp255(prev.B + (next.B - prev.B) * alpha));
        }

        static int Clamp255(double v)
        {
            if (double.IsNaN(v)) return 0;
            return (int)Math.Max(0, Math.Min(255, Math.Round(v)));
        }

        // --- Win32 ---
        const int HALFTONE = 4, DESKTOPVERTRES = 117, DESKTOPHORZRES = 118;
        const uint SRCCOPY = 0x00CC0020;

        [StructLayout(LayoutKind.Sequential)]
        struct BITMAPINFOHEADER
        {
            public uint biSize;
            public int biWidth, biHeight;
            public ushort biPlanes, biBitCount;
            public uint biCompression, biSizeImage;
            public int biXPelsPerMeter, biYPelsPerMeter;
            public uint biClrUsed, biClrImportant;
        }

        [DllImport("user32.dll")] static extern IntPtr GetDC(IntPtr hwnd);
        [DllImport("user32.dll")] static extern int ReleaseDC(IntPtr hwnd, IntPtr hdc);
        [DllImport("gdi32.dll")] static extern IntPtr CreateCompatibleDC(IntPtr hdc);
        [DllImport("gdi32.dll")] static extern bool DeleteDC(IntPtr hdc);
        [DllImport("gdi32.dll")] static extern IntPtr CreateDIBSection(IntPtr hdc, ref BITMAPINFOHEADER bmi, uint usage, out IntPtr bits, IntPtr section, uint offset);
        [DllImport("gdi32.dll")] static extern IntPtr SelectObject(IntPtr hdc, IntPtr obj);
        [DllImport("gdi32.dll")] static extern bool DeleteObject(IntPtr obj);
        [DllImport("gdi32.dll")] static extern int SetStretchBltMode(IntPtr hdc, int mode);
        [DllImport("gdi32.dll")] static extern bool SetBrushOrgEx(IntPtr hdc, int x, int y, IntPtr prev);
        [DllImport("gdi32.dll")] static extern int GetDeviceCaps(IntPtr hdc, int index);
        [DllImport("gdi32.dll")] static extern bool GdiFlush();
        [DllImport("gdi32.dll")]
        static extern bool StretchBlt(IntPtr dst, int dx, int dy, int dw, int dh, IntPtr src, int sx, int sy, int sw, int sh, uint rop);
    }
}
