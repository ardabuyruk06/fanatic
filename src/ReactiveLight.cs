using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Linq;

namespace Fanatic
{
    // Fiziksel tuş konumu: klavye tarama kodu (set 1) -> önizlemedeki satır/sütun.
    // Tarama kodu fiziksel yeri gösterir; Türkçe Q, İngilizce ya da başka düzenlerde aynı tuş aynı yerde yanar.
    public static class KeyLayout
    {
        public const int Rows = 5;
        public static readonly int[] RowLengths = { 14, 14, 13, 12, 11 };

        static readonly Dictionary<int, int[]> Map = Build();

        static Dictionary<int, int[]> Build()
        {
            var m = new Dictionary<int, int[]>();
            Action<int, int, int> add = delegate (int scan, int row, int col) { m[scan] = new[] { row, col }; };
            add(0x29, 0, 0); for (int i = 0; i < 12; i++) add(0x02 + i, 0, 1 + i); add(0x0E, 0, 13);      // ` 1..= Backspace
            add(0x0F, 1, 0); for (int i = 0; i < 12; i++) add(0x10 + i, 1, 1 + i); add(0x2B, 1, 13);      // Tab Q..] \
            add(0x3A, 2, 0); for (int i = 0; i < 11; i++) add(0x1E + i, 2, 1 + i); add(0x1C, 2, 12);      // Caps A..' Enter
            add(0x2A, 3, 0); for (int i = 0; i < 10; i++) add(0x2C + i, 3, 1 + i); add(0x36, 3, 11);      // LShift Z../ RShift
            add(0x1D, 4, 0); add(0x38, 4, 3); add(0x39, 4, 4);                                              // LCtrl LAlt Space
            add(0x1D | 0x100, 4, 9); add(0x38 | 0x100, 4, 8); add(0x5B | 0x100, 4, 2);                      // RCtrl RAlt Win
            add(0x4B | 0x100, 4, 10); add(0x4D | 0x100, 4, 10); add(0x48 | 0x100, 4, 10); add(0x50 | 0x100, 4, 10); // oklar
            add(0x56, 3, 0);                                                                                // ISO <> tuşu (Türkçe klavye)
            return m;
        }

        public static bool TryLocate(int scanCode, bool extended, out int row, out int col)
        {
            int[] rc;
            // Genişletilmiş tuşlar (sağ Ctrl/Alt, oklar) önce kendi kayıtlarında aranır, yoksa temel tarama koduna düşer.
            if ((extended && Map.TryGetValue(scanCode | 0x100, out rc)) || Map.TryGetValue(scanCode, out rc))
            {
                row = rc[0]; col = rc[1];
                return true;
            }
            row = col = -1;
            return false;
        }
    }

    // Son basışların zamanı. Hangi tuşa basıldığı saklanmaz; yalnızca konumu ve zamanı (ışık için).
    public class ReactiveState
    {
        readonly object sync = new object();
        readonly double[,] keyTimes = new double[KeyLayout.Rows, 14];
        readonly Queue<double> recent = new Queue<double>();
        double lastAny = double.NegativeInfinity;
        double lastRelease = double.NegativeInfinity;
        int held;   // şu an basılı tuş sayısı (KeyHook basış/bırakma eşleştirir)
        readonly double[,] heat = new double[KeyLayout.Rows, 14];      // ısı haritası: değer ve son güncelleme zamanı
        readonly double[,] heatAt = new double[KeyLayout.Rows, 14];
        int lastRow = 2, lastCol = 7;
        public const double HeatTau = 6.0;   // ısının 1/e'ye soğuma süresi (sn)

        public int LastRow { get { lock (sync) return lastRow; } }
        public int LastCol { get { lock (sync) return lastCol; } }
        public double KeyTime(int row, int col) { lock (sync) return keyTimes[row, col]; }
        public double Heat(int row, int col, double now)
        {
            lock (sync) return heat[row, col] * Math.Exp(-Math.Max(0, now - heatAt[row, col]) / HeatTau);
        }

        public ReactiveState() { Clear(); }

        public double LastPress { get { lock (sync) return lastAny; } }
        public double LastRelease { get { lock (sync) return lastRelease; } }
        public bool Held { get { lock (sync) return held > 0; } }

        // Bir tuş bırakıldı (yalnızca zaman; hangi tuş olduğu saklanmaz).
        public void Release(double now)
        {
            lock (sync)
            {
                lastRelease = now;
                if (held > 0) held--;
            }
        }

        // Kanca kapanınca: basılı sayılan tuş kalmasın.
        public void ReleaseAll()
        {
            lock (sync) held = 0;
        }

        public void Clear()
        {
            lock (sync)
            {
                for (int r = 0; r < KeyLayout.Rows; r++)
                    for (int c = 0; c < 14; c++) { keyTimes[r, c] = double.NegativeInfinity; heat[r, c] = 0; heatAt[r, c] = 0; }
                recent.Clear();
                lastAny = double.NegativeInfinity;
                lastRelease = double.NegativeInfinity;
                held = 0;
            }
        }

        public void Press(int scanCode, bool extended, double now)
        {
            lock (sync)
            {
                int r, c;
                if (!KeyLayout.TryLocate(scanCode, extended, out r, out c)) { r = 2; c = 7; }   // tanımsız tuş: merkez
                keyTimes[r, c] = now;
                lastRow = r; lastCol = c;
                double h = heat[r, c] * Math.Exp(-Math.Max(0, now - heatAt[r, c]) / HeatTau);
                heat[r, c] = Math.Min(1, h + 0.2); heatAt[r, c] = now;
                lastAny = now;
                held++;
                recent.Enqueue(now);
                while (recent.Count > 64) recent.Dequeue();
            }
        }

        static double Fade(double pressedAt, double now, double fade)
        {
            double age = now - pressedAt;
            if (age < 0 || double.IsInfinity(age)) return age < 0 ? 1 : 0;
            return Math.Max(0, 1 - age / fade);
        }

        public double KeyIntensity(int row, int col, double now, double fade)
        {
            if (row < 0 || row >= KeyLayout.Rows || col < 0 || col >= 14) return 0;
            lock (sync) return Fade(keyTimes[row, col], now, fade);
        }

        public double RowIntensity(int row, double now, double fade)
        {
            double best = 0;
            for (int c = 0; c < 14; c++) best = Math.Max(best, KeyIntensity(row, c, now, fade));
            return best;
        }

        public double GlobalIntensity(double now, double fade)
        {
            lock (sync) return Fade(lastAny, now, fade);
        }

        // Son 3 saniyedeki tuş/saniye
        public double TypingRate(double now)
        {
            lock (sync) return recent.Count(t => now - t <= 3.0 && now >= t) / 3.0;
        }
    }

    // Işık sekmesinin gösterdiği tüm efektler: RGB motorunun 26 efekti + tepki efektleri.
    public static class Lights
    {
        public static IList<RgbEffect> All { get { return RgbEffects.All.Concat(ReactiveEffects.All).ToList(); } }
        public static RgbEffect Find(string id) { return RgbEffects.Find(id) ?? ReactiveEffects.Find(id); }
    }

    public static class ReactiveLight
    {
        public static readonly ReactiveState State = new ReactiveState();
        static readonly Stopwatch Clock = Stopwatch.StartNew();
        public static double Now() { return Clock.Elapsed.TotalSeconds; }

        public static double FadeSeconds(double speed)
        {
            return 0.7 / Math.Max(0.25, Math.Min(3, double.IsNaN(speed) ? 1 : speed));
        }

        public static Color Lerp(Color a, Color b, double t)
        {
            t = Math.Max(0, Math.Min(1, t));
            return Color.FromArgb(255, (int)(a.R + (b.R - a.R) * t), (int)(a.G + (b.G - a.G) * t), (int)(a.B + (b.B - a.B) * t));
        }

        public static Color Dim(Color c, double f)
        {
            return Color.FromArgb(255, (int)(c.R * f), (int)(c.G * f), (int)(c.B * f));
        }

        // Yazma hızı: 0 tuş/sn soğuk mavi -> 4 amber -> 8+ kırmızı
        public static Color Heat(double rate)
        {
            var cool = Color.FromArgb(46, 168, 255);
            var warm = Color.FromArgb(255, 197, 61);
            var hot = Color.FromArgb(255, 59, 31);
            return rate < 4 ? Lerp(cool, warm, rate / 4) : Lerp(warm, hot, (rate - 4) / 4);
        }
    }

    // Tuşa basınca tepki veren efektler. Tek bölgeli klavyelerde (ör. TUF F15) bütün klavye parlar;
    // önizleme tek tuşu ya da satırı gösterir (bkz. KeyFrame/RowFrame).
    public static class ReactiveEffects
    {
        public const string Group = "Tepki";
        static readonly List<RgbEffect> all = Build();
        public static IList<RgbEffect> All { get { return all; } }

        public static RgbEffect Find(string id)
        {
            return all.FirstOrDefault(e => e.Id == id);
        }

        static RgbContext Safe(RgbContext ctx)
        {
            return ctx ?? new RgbContext { Primary = Color.White, Secondary = Color.FromArgb(46, 168, 255), Speed = 1, CpuTemp = -1 };
        }

        static Color Opaque(Color c) { return Color.FromArgb(255, c.R, c.G, c.B); }

        static Color Flash(RgbContext ctx)
        {
            ctx = Safe(ctx);
            double now = ReactiveLight.Now();
            double k = ReactiveLight.State.GlobalIntensity(now, ReactiveLight.FadeSeconds(ctx.Speed));
            return ReactiveLight.Lerp(ReactiveLight.Dim(Opaque(ctx.Secondary), 0.12), Opaque(ctx.Primary), k);
        }

        static List<RgbEffect> Build()
        {
            return new List<RgbEffect>
            {
                new RgbEffect("tus-parlamasi", "Tuşa basınca parla", Group, true, delegate (double t, RgbContext ctx) { return Flash(ctx); }),
                new RgbEffect("tek-tus", "Tek tuş", Group, true, delegate (double t, RgbContext ctx) { return Flash(ctx); }),
                new RgbEffect("satir", "Satır", Group, true, delegate (double t, RgbContext ctx) { return Flash(ctx); }),
                new RgbEffect("yazma-isisi", "Yazma ısısı", Group, false, delegate (double t, RgbContext ctx)
                {
                    ctx = Safe(ctx);
                    double now = ReactiveLight.Now();
                    var baseColor = ReactiveLight.Heat(ReactiveLight.State.TypingRate(now));
                    double k = ReactiveLight.State.GlobalIntensity(now, ReactiveLight.FadeSeconds(ctx.Speed));
                    return ReactiveLight.Lerp(ReactiveLight.Dim(baseColor, 0.45), baseColor, k);
                }),
            };
        }

        // Önizleme: belirli bir tuşun rengi. Tek bölgeli klavyede donanıma Flash gider; önizleme tuş/satır gösterir.
        public static Color KeyFrame(RgbEffect e, int row, int col, RgbContext ctx)
        {
            ctx = Safe(ctx);
            double now = ReactiveLight.Now(), fade = ReactiveLight.FadeSeconds(ctx.Speed);
            var dim = ReactiveLight.Dim(Opaque(ctx.Secondary), 0.12);
            if (e.Id == "tek-tus") return ReactiveLight.Lerp(dim, Opaque(ctx.Primary), ReactiveLight.State.KeyIntensity(row, col, now, fade));
            if (e.Id == "satir") return ReactiveLight.Lerp(dim, Opaque(ctx.Primary), ReactiveLight.State.RowIntensity(row, now, fade));
            return e.Frame(now, ctx);
        }

        public static bool IsReactive(RgbEffect e)
        {
            return e != null && e.Group == Group;
        }
    }
}
