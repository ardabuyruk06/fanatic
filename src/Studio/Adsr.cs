using System;

namespace Fanatic.Studio
{
    // Tuş zarfı: Attack (sn) -> Decay (sn) -> Sustain (seviye, basılı tutulurken) -> Release (sn).
    // Bırakma, bırakıldığı andaki seviyeden doğrusal olarak 0'a iner.
    public class Adsr
    {
        public double Attack = 0.02, Decay = 0.25, Sustain = 0.35, Release = 0.6;

        public static Adsr Default() { return new Adsr(); }

        public Adsr Clone()
        {
            var a = new Adsr();
            a.Attack = Attack; a.Decay = Decay; a.Sustain = Sustain; a.Release = Release;
            return a;
        }

        static double Pos(double v) { return double.IsNaN(v) || v < 0 ? 0 : v; }
        static double Clamp01(double v) { return double.IsNaN(v) ? 0 : Math.Max(0, Math.Min(1, v)); }

        // Basılı tutulurken (t = basıştan beri geçen süre) seviye.
        double Held(double t)
        {
            double a = Pos(Attack), d = Pos(Decay), s = Clamp01(Sustain);
            if (t < 0) return 0;
            if (t < a) return t / a;
            if (t < a + d) return 1 - (1 - s) * (t - a) / d;
            return s;
        }

        // 0..1. Bırakma olayı yoksa (lastRelease < lastPress ve held = false; KeyHook yalnızca basış kaydediyorsa böyledir)
        // tuş "dokunuş" sayılır: Attack + Decay bitince bırakılmış kabul edilir.
        public double Level(double now, double lastPress, double lastRelease, bool held)
        {
            if (double.IsNaN(now) || double.IsNaN(lastPress) || double.IsInfinity(lastPress)) return 0;
            double t = now - lastPress;
            if (t < 0) return 0;
            if (held) return Held(t);

            double releaseAt;
            if (!double.IsNaN(lastRelease) && !double.IsInfinity(lastRelease) && lastRelease >= lastPress) releaseAt = lastRelease;
            else releaseAt = lastPress + Pos(Attack) + Pos(Decay);
            if (now < releaseAt) return Held(t);   // o anda tuş hâlâ basılıydı

            double from = Held(releaseAt - lastPress);
            double r = Pos(Release);
            if (r <= 0) return 0;
            return Clamp01(from * (1 - (now - releaseAt) / r));
        }

        // Çizim için: attack -> decay -> sustain düzlüğü -> release; zaman 0..1'e normalize.
        public double[] Curve(int points)
        {
            if (points < 2) points = 2;
            double a = Pos(Attack), d = Pos(Decay), r = Pos(Release);
            double hold = Math.Max(0.05, 0.3 * (a + d + r));
            double total = a + d + hold + r;
            double releaseAt = a + d + hold;
            double from = Held(releaseAt);
            var c = new double[points];
            for (int i = 0; i < points; i++)
            {
                double t = total * i / (points - 1);
                if (t < releaseAt) c[i] = Held(t);
                else c[i] = r <= 0 ? 0 : Clamp01(from * (1 - (t - releaseAt) / r));
            }
            return c;
        }
    }
}
