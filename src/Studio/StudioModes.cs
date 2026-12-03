using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;

namespace Fanatic.Studio
{
    // Girdiler (ekran, ses, tuş). Başka bileşen doldurur; motor yalnızca okur.
    public class StudioInputs
    {
        public Color Screen = Color.Black;   // ambilight örneği (yumuşatılmış, doygunluğu artırılmış)
        public double Bass, Mid, Treble;     // 0..1, kazanç uygulanmış
        public double TypingRate;            // tuş/sn (ReactiveLight.State.TypingRate)
        public double LastPress = double.NegativeInfinity;    // son tuş basışı (ReactiveLight.Now saati, sn)
        public double LastRelease = double.NegativeInfinity;  // son tuş bırakma
        public bool KeyHeld;
        public ReactiveState Keys;           // tuş başına basış zamanları (modlar 21–28); null = ReactiveLight.State
    }

    public class StudioParams
    {
        public string ModeId = "spectrum";
        public Color Primary = Color.FromArgb(255, 46, 168, 255), Secondary = Color.FromArgb(255, 255, 60, 90);
        public double Speed = 1.0;       // 0.25..3
        public double Brightness = 1.0;  // 0..1 (en son uygulanır)
        public string ReactiveLayerId;   // null = yok; tepki modlarından biri, temel modun üstüne karışır
        public double Blend = 0.6;       // 0..1 tepki katmanının ağırlığı
        public Adsr Envelope = Adsr.Default();
        public double AudioGain = 1.0;   // 0.2..4 (girdi tarafında uygulanır)

        public StudioParams Clone()
        {
            var p = (StudioParams)MemberwiseClone();
            p.Envelope = Envelope == null ? Adsr.Default() : Envelope.Clone();
            return p;
        }
    }

    public interface IStudioMode
    {
        string Id { get; }
        string Name { get; }          // Türkçe anahtar (arayüz L.T ile çevirir)
        bool Reactive { get; }
        bool NeedsScreen { get; }
        bool NeedsAudio { get; }
        Color Frame(double now, StudioInputs inp, StudioParams p);
    }

    // Tepki modları katman olarak kullanıldığında: katman rengi zarf (Envelope) seviyesiyle ölçeklenmiş olarak döner.
    public interface IReactiveLayer
    {
        Color Layer(double now, StudioInputs inp, StudioParams p);
    }

    class StudioMode : IStudioMode
    {
        readonly string id, name;
        readonly bool reactive, screen, audio;
        readonly Func<double, StudioInputs, StudioParams, Color> frame;

        public StudioMode(string id, string name, bool reactive, bool screen, bool audio, Func<double, StudioInputs, StudioParams, Color> frame)
        {
            this.id = id; this.name = name; this.reactive = reactive; this.screen = screen; this.audio = audio; this.frame = frame;
        }

        public string Id { get { return id; } }
        public string Name { get { return name; } }
        public bool Reactive { get { return reactive; } }
        public bool NeedsScreen { get { return screen; } }
        public bool NeedsAudio { get { return audio; } }

        public Color Frame(double now, StudioInputs inp, StudioParams p)
        {
            if (inp == null) inp = new StudioInputs();
            if (p == null) p = new StudioParams();
            try { return RgbMath.Opaque(frame(now, inp, p)); }
            catch { return RgbMath.Opaque(p.Primary); }
        }
    }

    class ReactiveMode : StudioMode, IReactiveLayer
    {
        readonly Func<double, StudioInputs, StudioParams, Color> layer;

        public ReactiveMode(string id, string name, Func<double, StudioInputs, StudioParams, Color> frame,
                            Func<double, StudioInputs, StudioParams, Color> layer)
            : base(id, name, true, false, false, frame)
        {
            this.layer = layer;
        }

        public Color Layer(double now, StudioInputs inp, StudioParams p)
        {
            if (inp == null) inp = new StudioInputs();
            if (p == null) p = new StudioParams();
            try { return RgbMath.Opaque(layer(now, inp, p)); }
            catch { return Color.FromArgb(255, 0, 0, 0); }
        }
    }

    public static class StudioModes
    {
        static readonly List<IStudioMode> all = Build();
        static readonly IList<IStudioMode> readOnly = all.AsReadOnly();

        public static IList<IStudioMode> All { get { return readOnly; } }

        public static IStudioMode Find(string id)
        {
            if (id == null) return null;
            foreach (var m in all) if (m.Id == id) return m;
            return null;
        }

        // Sıradaki mod (sonda başa döner). Bilinmeyen/null id -> ilk mod.
        public static IStudioMode Next(string currentId)
        {
            int i = all.FindIndex(m => m.Id == currentId);
            return all[(i + 1) % all.Count];
        }

        // ---- yardımcılar ----

        static double Speed(StudioParams p) { return RgbMath.ClampSpeed(p.Speed); }
        static double T(double now, StudioParams p) { return now * Speed(p); }
        static Color Op(Color c) { return RgbMath.Opaque(c); }
        static double Clamp01(double v) { return double.IsNaN(v) ? 0 : Math.Max(0, Math.Min(1, v)); }
        static readonly Color White = Color.FromArgb(255, 255, 255, 255);

        // Basıştan beri geçen süre (sn); basış yoksa +sonsuz.
        static double Age(double now, StudioInputs inp)
        {
            double lp = inp.LastPress;
            if (double.IsNaN(lp) || double.IsInfinity(lp)) return double.PositiveInfinity;
            return now - lp;
        }

        // Basışta 1'e sıçrar, tau saniyelik üstel söner. Gelecekteki/olmayan basış 0.
        static double Decay(double age, double tau)
        {
            if (age < 0 || double.IsInfinity(age) || double.IsNaN(age)) return 0;
            return Math.Exp(-age / tau);
        }

        static double Env(double now, StudioInputs inp, StudioParams p)
        {
            var e = p.Envelope ?? Adsr.Default();
            return Clamp01(e.Level(now, inp.LastPress, inp.LastRelease, inp.KeyHeld));
        }

        // RGB -> HSV (h 0..360, s,v 0..1)
        public static void ToHsv(Color c, out double h, out double s, out double v)
        {
            double r = c.R / 255.0, g = c.G / 255.0, b = c.B / 255.0;
            double max = Math.Max(r, Math.Max(g, b)), min = Math.Min(r, Math.Min(g, b)), d = max - min;
            v = max;
            s = max <= 0 ? 0 : d / max;
            if (d <= 0) h = 0;
            else if (max == r) h = 60 * (((g - b) / d) % 6);
            else if (max == g) h = 60 * ((b - r) / d + 2);
            else h = 60 * ((r - g) / d + 4);
            if (h < 0) h += 360;
        }

        static Color ShiftHue(Color c, double degrees, double brightness)
        {
            double h, s, v;
            ToHsv(c, out h, out s, out v);
            return RgbMath.Hsv(h + degrees, s, v * Clamp01(brightness));
        }

        static int Diff(Color a, Color b)
        {
            return Math.Abs(a.R - b.R) + Math.Abs(a.G - b.G) + Math.Abs(a.B - b.B);
        }

        static double Pulse(double x, double center, double width) { return Math.Exp(-Math.Pow((x - center) / width, 2)); }

        static List<IStudioMode> Build()
        {
            var l = new List<IStudioMode>();
            Func<string, string, Func<double, StudioInputs, StudioParams, Color>, StudioMode> M =
                delegate (string id, string name, Func<double, StudioInputs, StudioParams, Color> f) { return new StudioMode(id, name, false, false, false, f); };

            // 1 Spektrum: HSV ton döngüsü, 10 sn'de tam tur.
            l.Add(M("spectrum", "Spektrum döngüsü", delegate (double now, StudioInputs i, StudioParams p)
            {
                return RgbMath.Hsv(T(now, p) * 36, 1, 1);
            }));

            // 2 Nefes: ana renkte sinüs parlaklık; ikinci renk belirgin farklıysa nefesler arasında renk değişir (dipte).
            l.Add(M("breathing", "Nefes", delegate (double now, StudioInputs i, StudioParams p)
            {
                double t = T(now, p);
                long n = (long)Math.Floor(t / 4.0);
                Color c = (Diff(p.Primary, p.Secondary) > 60 && (n & 1) == 1) ? p.Secondary : p.Primary;
                return RgbMath.Scale(Op(c), 0.04 + 0.96 * RgbMath.Breath(t, 4.0));
            }));

            // 3 Sabit
            l.Add(M("static", "Sabit", delegate (double now, StudioInputs i, StudioParams p) { return Op(p.Primary); }));

            // 4 Kalp atışı: vuruş başına iki tepe ("lüp-düp"), sonra dinlenme.
            l.Add(M("heartbeat", "Kalp atışı", delegate (double now, StudioInputs i, StudioParams p)
            {
                double x = T(now, p) % 1.1;
                double k = Pulse(x, 0.10, 0.05) + 0.6 * Pulse(x, 0.33, 0.06);
                return RgbMath.Scale(Op(p.Primary), 0.06 + 0.94 * Clamp01(k));
            }));

            // 5 Akan gökkuşağı: faz kaydırmalı ton akışı + hafif parlaklık dalgası.
            l.Add(M("wave", "Akan gökkuşağı", delegate (double now, StudioInputs i, StudioParams p)
            {
                double t = T(now, p);
                double h = t * 30 + 25 * Math.Sin(2 * Math.PI * t / 5.0);
                return RgbMath.Hsv(h, 1, 0.82 + 0.18 * Math.Sin(2 * Math.PI * t / 2.2));
            }));

            // 6 Sinüs dalgası: parlaklık sinüsü + eşzamanlı küçük ton kayması (ana renk çevresinde ±15°).
            l.Add(M("sine", "Sinüs dalgası", delegate (double now, StudioInputs i, StudioParams p)
            {
                double w = Math.Sin(2 * Math.PI * T(now, p) / 3.0);
                return ShiftHue(Op(p.Primary), 15 * w, 0.15 + 0.85 * (0.5 + 0.5 * w));
            }));

            // 7 Girdap: hızlı ton dönüşü (2 sn'de tur) + hafif parlaklık dalgası.
            l.Add(M("vortex", "Girdap", delegate (double now, StudioInputs i, StudioParams p)
            {
                double t = T(now, p);
                return RgbMath.Hsv(t * 180, 1, 0.85 + 0.15 * Math.Sin(2 * Math.PI * t * 3));
            }));

            // 8 Açılan çiçek: logaritmik yükseliş, tepe, üstel sönüş; 3 sn'de bir.
            l.Add(M("bloom", "Açılan çiçek", delegate (double now, StudioInputs i, StudioParams p)
            {
                double x = T(now, p) % 3.0;
                double k = x < 1.2 ? Math.Log(1 + 9 * x / 1.2) / Math.Log(10) : Math.Exp(-3 * (x - 1.2));
                return RgbMath.Scale(Op(p.Primary), 0.05 + 0.95 * Clamp01(k));
            }));

            // 9 Tuşa tepki: basışta %100, sonra üstel sönüş (hıza bağlı). Katmanda: ana renk × zarf.
            l.Add(new ReactiveMode("reactive", "Tuşa tepki",
                delegate (double now, StudioInputs i, StudioParams p)
                {
                    double k = Decay(Age(now, i), 0.35 / Speed(p));
                    return RgbMath.Lerp(RgbMath.Scale(Op(p.Secondary), 0.10), Op(p.Primary), k);
                },
                delegate (double now, StudioInputs i, StudioParams p) { return RgbMath.Scale(Op(p.Primary), Env(now, i, p)); }));

            // 10 Yazma izi: yazma hızıyla birikimli parlaklık ve renk sıcaklığı (soğuk mavi -> amber -> kırmızı), yavaş söner.
            l.Add(new ReactiveMode("trail", "Yazma izi",
                delegate (double now, StudioInputs i, StudioParams p)
                {
                    double rate = Math.Max(0, double.IsNaN(i.TypingRate) ? 0 : i.TypingRate);
                    double k = 0.20 + 0.65 * Clamp01(rate / 6.0) + 0.15 * Decay(Age(now, i), 1.0 / Speed(p));
                    return RgbMath.Scale(ReactiveLight.Heat(rate), Clamp01(k));
                },
                delegate (double now, StudioInputs i, StudioParams p)
                {
                    double rate = Math.Max(0, double.IsNaN(i.TypingRate) ? 0 : i.TypingRate);
                    return RgbMath.Scale(ReactiveLight.Heat(rate), Math.Max(Env(now, i, p), Clamp01(rate / 8.0)));
                }));

            // 11 Yankı: ana parlama + 150 ms sonra daha zayıf yankı.
            l.Add(new ReactiveMode("ripple", "Yankı",
                delegate (double now, StudioInputs i, StudioParams p)
                {
                    double a = Age(now, i), tau = 0.06 / Speed(p);
                    double k = Decay(a, tau) + 0.5 * Decay(a - 0.15, tau);
                    return RgbMath.Lerp(RgbMath.Scale(Op(p.Secondary), 0.08), Op(p.Primary), Clamp01(k));
                },
                delegate (double now, StudioInputs i, StudioParams p)
                {
                    var e = p.Envelope ?? Adsr.Default();
                    double echo = Clamp01(e.Level(now - 0.15, i.LastPress, i.LastRelease, i.KeyHeld));
                    return RgbMath.Scale(Op(p.Primary), Clamp01(Env(now, i, p) + 0.5 * echo));
                }));

            // 12 Lazer: 80 ms keskin, yüksek kontrastlı çakma.
            l.Add(new ReactiveMode("laser", "Lazer",
                delegate (double now, StudioInputs i, StudioParams p)
                {
                    double a = Age(now, i);
                    if (a >= 0 && a < 0.08) return RgbMath.Lerp(Op(p.Primary), White, 0.35);
                    return RgbMath.Scale(Op(p.Secondary), 0.04);
                },
                delegate (double now, StudioInputs i, StudioParams p)
                {
                    double a = Age(now, i);
                    if (a >= 0 && a < 0.08) return RgbMath.Scale(RgbMath.Lerp(Op(p.Primary), White, 0.35), Math.Max(0.5, Env(now, i, p)));
                    return Color.FromArgb(255, 0, 0, 0);
                }));

            // 13 Kontrast: basışta tamamlayıcı tona sıçrar, yumuşakça geri döner.
            l.Add(new ReactiveMode("cross", "Kontrast",
                delegate (double now, StudioInputs i, StudioParams p)
                {
                    double a = Age(now, i);
                    double k = (a < 0 || double.IsInfinity(a)) ? 0 : 1 - RgbMath.Smooth(a * Speed(p) / 0.6);
                    return RgbMath.Lerp(Op(p.Primary), ShiftHue(Op(p.Primary), 180, 1), k);
                },
                delegate (double now, StudioInputs i, StudioParams p) { return RgbMath.Scale(ShiftHue(Op(p.Primary), 180, 1), Env(now, i, p)); }));

            // 14 Kayan yazı: her periyotta basamaklı ton sıçraması (geçişsiz).
            l.Add(M("marquee", "Kayan yazı", delegate (double now, StudioInputs i, StudioParams p)
            {
                long step = (long)Math.Floor(T(now, p) / 0.6);
                double h, s, v;
                ToHsv(Op(p.Primary), out h, out s, out v);
                return RgbMath.Hsv(h + (step % 6) * 60, Math.Max(0.6, s), Math.Max(0.6, v));
            }));

            // 15 Meteor: rastgele (zaman diliminin karması) aralıklarla kısa tepeler.
            l.Add(M("meteor", "Meteor", delegate (double now, StudioInputs i, StudioParams p)
            {
                double t = T(now, p);
                Color dim = RgbMath.Scale(Op(p.Primary), 0.08);
                long slot = (long)Math.Floor(t / 0.8);
                double k = 0;
                if (RgbMath.Hash(slot, 151) < 0.45)
                {
                    double d = t - slot * 0.8 - RgbMath.Hash(slot, 152) * 0.4;
                    if (d >= 0) k = Math.Min(1, d / 0.03) * Math.Exp(-d / 0.09);
                }
                return RgbMath.Lerp(dim, RgbMath.Lerp(Op(p.Primary), White, 0.3), Clamp01(k));
            }));

            // 16 Kar tanesi: ana renk, %10-20 rastgele mikro parlaklık titreşimi.
            l.Add(M("twinkle", "Kar tanesi", delegate (double now, StudioInputs i, StudioParams p)
            {
                double t = T(now, p);
                double depth = 0.10 + 0.10 * RgbMath.Noise(t * 0.5, 161);
                return RgbMath.Scale(Op(p.Primary), 1 - depth * RgbMath.Noise(t * 14, 162));
            }));

            // 17 Akış: ana <-> ikinci renk yumuşak geçiş.
            l.Add(M("stream", "Akış", delegate (double now, StudioInputs i, StudioParams p)
            {
                double s = 0.5 - 0.5 * Math.Cos(2 * Math.PI * T(now, p) / 6.0);
                return RgbMath.Lerp(Op(p.Primary), Op(p.Secondary), RgbMath.Smooth(s));
            }));

            // 18 Oyun odağı: ana renk %70 taban, her basışta %100.
            l.Add(new ReactiveMode("gaming", "Oyun odağı",
                delegate (double now, StudioInputs i, StudioParams p)
                {
                    return RgbMath.Scale(Op(p.Primary), 0.7 + 0.3 * Decay(Age(now, i), 0.25 / Speed(p)));
                },
                delegate (double now, StudioInputs i, StudioParams p) { return RgbMath.Scale(Op(p.Primary), 0.7 + 0.3 * Env(now, i, p)); }));

            // 19 Ekran rengi (ambilight)
            l.Add(new StudioMode("ambilight", "Ekran rengi", false, true, false, delegate (double now, StudioInputs i, StudioParams p)
            {
                return Op(i.Screen);
            }));

            // 20 Ses: bas -> parlaklık nabzı, orta/tiz -> ana renkten ton kayması. Kazanç girdide uygulanmış.
            l.Add(new StudioMode("audio", "Ses", false, false, true, delegate (double now, StudioInputs i, StudioParams p)
            {
                double bass = Clamp01(i.Bass), mid = Clamp01(i.Mid), treble = Clamp01(i.Treble);
                double h, s, v;
                ToHsv(Op(p.Primary), out h, out s, out v);
                return RgbMath.Hsv(h + 60 * mid + 120 * treble, Math.Max(0.5, s), 0.12 + 0.88 * bass);
            }));

            // 21–28 Tuş matrisi modları (GridModes): fiziksel klavyeye tek renk, önizlemede tuş başına.
            for (int g = 0; g < GridModes.Ids.Length; g++)
            {
                string gid = GridModes.Ids[g];
                l.Add(new StudioMode(gid, GridModes.Names[g], GridModes.IsReactive(gid), false, false,
                    delegate (double now, StudioInputs i, StudioParams p) { return GridModes.Global(gid, now, i, p); }));
            }

            return l;
        }
    }
}
