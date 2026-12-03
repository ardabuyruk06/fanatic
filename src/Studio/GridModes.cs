using System;
using System.Drawing;

namespace Fanatic.Studio
{
    // Modlar 21–28: çift katmanlı haritalama.
    //  - Key(): 5×14 sanal klavye matrisinde tek bir tuşun rengi (arayüzdeki klavye ikizi, 60 FPS).
    //  - Global(): aynı efektin tek bölgeli fiziksel klavye için tek (R,G,B) karşılığı (25 FPS donanım döngüsü).
    // Basış zamanları ReactiveState'ten okunur (konum + zaman; hangi karakter yazıldığı saklanmaz).
    public static class GridModes
    {
        public const int Rows = KeyLayout.Rows, Cols = 14;
        public static readonly string[] Ids = { "perkey", "rowstrike", "colbeam", "diagwave", "xburst", "scanner", "shockwave", "heatmap" };
        public static readonly string[] Names = { "Basılan tuş", "Satır vuruşu", "Sütun ışını", "Çapraz dalga", "X patlaması", "Çapraz tarayıcı", "Şok halkası", "Isı haritası" };

        public static bool IsGrid(string id) { return Array.IndexOf(Ids, id) >= 0; }
        public static bool IsReactive(string id) { return id != "diagwave" && id != "scanner"; }

        static double Clamp01(double v) { return double.IsNaN(v) ? 0 : Math.Max(0, Math.Min(1, v)); }
        static double Spd(StudioParams p) { return RgbMath.ClampSpeed(p.Speed); }
        static double Frac(double v) { return v - Math.Floor(v); }
        static double Exp(double age, double tau) { return age < 0 || double.IsInfinity(age) ? 0 : Math.Exp(-age / tau); }
        static double PingPong(double t) { double f = Frac(t / 2) * 2; return f < 1 ? f : 2 - f; }
        static Color Mix(StudioParams p, double t) { return RgbMath.Lerp(RgbMath.Opaque(p.Primary), RgbMath.Opaque(p.Secondary), Clamp01(t)); }
        static Color Lit(StudioParams p, double t, double k) { return RgbMath.Scale(Mix(p, t), Clamp01(k)); }

        // Basılan tuşlar (kaynaklar) üzerinden hücre yoğunluğu: en güçlü katkı alınır.
        static double FromSources(ReactiveState st, int row, int col, double now, Func<int, int, double, double> f)
        {
            double best = 0;
            for (int r = 0; r < Rows; r++)
                for (int c = 0; c < Cols; c++)
                {
                    double age = now - st.KeyTime(r, c);
                    if (age < 0 || age > 3 || double.IsInfinity(age)) continue;
                    best = Math.Max(best, f(row - r, col - c, age));
                    if (best >= 1) return 1;
                }
            return best;
        }

        // 24 ve 26 için ortak: çapraz faz 0..1 (sol üst 0, sağ alt 1).
        static double Diag(int row, int col) { return (row / (double)(Rows - 1) + col / (double)(Cols - 1)) / 2; }

        public static Color Key(string id, int row, int col, double now, ReactiveState st, StudioParams p)
        {
            if (st == null) st = ReactiveLight.State;
            if (p == null) p = new StudioParams();
            double s = Spd(p);
            var env = p.Envelope ?? Adsr.Default();
            double hue = col / (double)(Cols - 1);
            switch (id)
            {
                case "perkey":    // yalnızca basılan tuş, ADSR ile bağımsız söner
                    return Lit(p, hue, env.Level(now, st.KeyTime(row, col), double.NegativeInfinity, false));
                case "rowstrike": // satır boydan boya parlar; uzak tuşlar önce söner
                    return Lit(p, row / 4.0, FromSources(st, row, col, now, delegate (int dr, int dc, double age)
                        { return dr != 0 ? 0 : Exp(age * s + Math.Abs(dc) * 0.035, 0.35); }));
                case "colbeam":   // sütun yukarıdan aşağı lazer gibi iner, üstel söner
                    return Lit(p, hue, FromSources(st, row, col, now, delegate (int dr, int dc, double age)
                        { return dc != 0 ? 0 : Exp(age * s - row * 0.03, 0.18); }));
                case "diagwave":  // sol üstten sağ alta akan dalga, arkası sönümlü kuyruk
                {
                    double d = Diag(row, col), behind = Frac(now * s * 0.4 - d);
                    return Lit(p, d, 0.06 + 0.94 * Math.Exp(-behind * 6));
                }
                case "xburst":    // dört çapraza genişleyen X izi
                    return Lit(p, hue, FromSources(st, row, col, now, delegate (int dr, int dc, double age)
                    {
                        int dist = Math.Abs(dr);
                        if (dist != Math.Abs(dc)) return 0;
                        double front = age * s * 25;   // hücre/sn: 240 ms'de ~6 hücre
                        return dist > front ? 0 : Math.Exp(-(front - dist) * 0.6);
                    }));
                case "scanner":   // iki çapraz köşe arasında gidip gelen tarayıcı + kuyruk
                {
                    double t = now * s * 0.5, pos = PingPong(t), d = Diag(row, col);
                    bool forward = Frac(t / 2) < 0.5;
                    double behind = forward ? pos - d : d - pos;
                    return Lit(p, d, behind < -0.04 ? 0.04 : 0.04 + 0.96 * Math.Exp(-Math.Max(0, behind) * 8));
                }
                case "shockwave": // basılan tuştan dışa genişleyen halka
                    return Lit(p, hue, FromSources(st, row, col, now, delegate (int dr, int dc, double age)
                    {
                        double life = 0.8 / s; if (age > life) return 0;
                        double rad = age / life * 16, d = Math.Sqrt(dr * dr + dc * dc);
                        return Math.Exp(-(d - rad) * (d - rad) / 1.2) * (1 - age / life);
                    }));
                case "heatmap":   // sık basılan tuşlar soğuk tabandan sıcak renge ısınır
                {
                    double h = Clamp01(st.Heat(row, col, now));
                    return Lit(p, h, 0.12 + 0.88 * h);
                }
            }
            return RgbMath.Opaque(p.Primary);
        }

        // Tek bölgeli fiziksel klavye çevirici: son basılan tuşun konumu, dalga fazı ve sönümleme eğrisi -> tek renk.
        public static Color Global(string id, double now, StudioInputs inp, StudioParams p)
        {
            if (p == null) p = new StudioParams();
            var st = (inp != null ? inp.Keys : null) ?? ReactiveLight.State;
            double s = Spd(p);
            var env = p.Envelope ?? Adsr.Default();
            double age = now - st.LastPress;
            int r0 = st.LastRow, c0 = st.LastCol;
            switch (id)
            {
                case "perkey":    return Lit(p, c0 / 13.0, 0.06 + 0.94 * env.Level(now, st.LastPress, st.LastRelease, st.Held));
                case "rowstrike": return Lit(p, r0 / 4.0, 0.06 + 0.94 * Exp(age * s, 0.35));
                case "colbeam":   return Lit(p, c0 / 13.0, 0.04 + 0.96 * Exp(age * s, 0.12));
                case "diagwave":
                {
                    double w = now * s * 0.4, behind = Frac(w - Diag(2, 7));
                    return Lit(p, 0.5 + 0.5 * Math.Sin(2 * Math.PI * w), 0.25 + 0.75 * Math.Exp(-behind * 6));
                }
                case "xburst":
                {
                    double a = age * s;
                    if (a < 0 || double.IsInfinity(a)) return Lit(p, 0, 0.06);
                    if (a < 0.24) return RgbMath.Lerp(RgbMath.Opaque(p.Secondary), RgbMath.Opaque(p.Primary), a / 0.24);
                    return Lit(p, 0, 0.06 + 0.94 * Math.Exp(-(a - 0.24) / 0.15));
                }
                case "scanner":
                {
                    double pos = PingPong(now * s * 0.5);
                    return Lit(p, pos, 0.2 + 0.8 * Math.Pow(Math.Abs(2 * pos - 1), 3));
                }
                case "shockwave":
                {
                    double a = age * s;
                    if (a < 0 || double.IsInfinity(a)) return Lit(p, 0, 0.06);
                    double near = Math.Exp(-Math.Pow((a - 0.08) / 0.06, 2)), far = 0.6 * Math.Exp(-Math.Pow((a - 0.35) / 0.1, 2));
                    return Lit(p, far > near ? 1 : 0, 0.06 + 0.94 * Clamp01(near + far));
                }
                case "heatmap":
                {
                    double rate = inp == null || double.IsNaN(inp.TypingRate) ? 0 : inp.TypingRate;
                    double h = Clamp01(rate / 8.0);
                    return Lit(p, h, 0.25 + 0.75 * h);
                }
            }
            return RgbMath.Opaque(p.Primary);
        }
    }
}
