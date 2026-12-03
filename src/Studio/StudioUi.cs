using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;

namespace Fanatic.Studio
{
    // Işık Stüdyosu arayüzünün saf (donanımsız, testlenebilir) mantığı.

    // Ayarlarla StudioParams arasında çeviri ve yüklemede doğrulama.
    public static class StudioPersist
    {
        public const string WriteFast = "fast", WritePersist = "persist";

        static double Fix(double v, double def, double min, double max)
        {
            if (double.IsNaN(v) || double.IsInfinity(v)) return def;
            return Math.Max(min, Math.Min(max, v));
        }

        // Settings.Load'dan çağrılır: aralık dışı değerler kırpılır, bilinmeyen kimlikler sıfırlanır.
        public static void Validate(Settings s)
        {
            if (s.StudioMode != null && StudioModes.Find(s.StudioMode) == null) s.StudioMode = null;
            if (s.StudioLayer != null && !(StudioModes.Find(s.StudioLayer) is IReactiveLayer)) s.StudioLayer = null;
            if (s.StudioVibe != null && Vibes.Find(s.StudioVibe) == null) s.StudioVibe = null;
            if (s.StudioWrite != WriteFast && s.StudioWrite != WritePersist) s.StudioWrite = null;
            s.StudioSpeed = Fix(s.StudioSpeed, 1, 0.25, 3);
            s.StudioBrightness = Fix(s.StudioBrightness, 1, 0, 1);
            s.StudioBlend = Fix(s.StudioBlend, 0.6, 0, 1);
            s.StudioAttack = Fix(s.StudioAttack, 0.02, 0, AdsrEdit.MaxAttack);
            s.StudioDecay = Fix(s.StudioDecay, 0.25, 0, AdsrEdit.MaxDecay);
            s.StudioSustain = Fix(s.StudioSustain, 0.35, 0, 1);
            s.StudioRelease = Fix(s.StudioRelease, 0.6, 0, AdsrEdit.MaxRelease);
            s.StudioGain = Fix(s.StudioGain, 1, 0.2, 4);
        }

        public static StudioParams ToParams(Settings s)
        {
            var p = new StudioParams();
            if (s == null) return p;
            if (StudioModes.Find(s.StudioMode) != null) p.ModeId = s.StudioMode;
            if (s.StudioPrimary != 0) p.Primary = Color.FromArgb(255, Color.FromArgb(s.StudioPrimary));
            if (s.StudioSecondary != 0) p.Secondary = Color.FromArgb(255, Color.FromArgb(s.StudioSecondary));
            p.Speed = Fix(s.StudioSpeed, 1, 0.25, 3);
            p.Brightness = Fix(s.StudioBrightness, 1, 0, 1);
            p.ReactiveLayerId = StudioModes.Find(s.StudioLayer) is IReactiveLayer ? s.StudioLayer : null;
            p.Blend = Fix(s.StudioBlend, 0.6, 0, 1);
            var e = new Adsr();
            e.Attack = Fix(s.StudioAttack, 0.02, 0, AdsrEdit.MaxAttack);
            e.Decay = Fix(s.StudioDecay, 0.25, 0, AdsrEdit.MaxDecay);
            e.Sustain = Fix(s.StudioSustain, 0.35, 0, 1);
            e.Release = Fix(s.StudioRelease, 0.6, 0, AdsrEdit.MaxRelease);
            p.Envelope = e;
            p.AudioGain = Fix(s.StudioGain, 1, 0.2, 4);
            return p;
        }

        // Ayar dosyasına NaN/sonsuz yazılmaz (JSON bozulur): her değer önce kırpılır.
        public static void Store(Settings s, StudioParams p)
        {
            if (s == null || p == null) return;
            s.StudioMode = StudioModes.Find(p.ModeId) != null ? p.ModeId : null;
            s.StudioPrimary = RgbMath.Opaque(p.Primary).ToArgb();
            s.StudioSecondary = RgbMath.Opaque(p.Secondary).ToArgb();
            s.StudioSpeed = Fix(p.Speed, 1, 0.25, 3);
            s.StudioBrightness = Fix(p.Brightness, 1, 0, 1);
            s.StudioLayer = StudioModes.Find(p.ReactiveLayerId) is IReactiveLayer ? p.ReactiveLayerId : null;
            s.StudioBlend = Fix(p.Blend, 0.6, 0, 1);
            var e = p.Envelope ?? Adsr.Default();
            s.StudioAttack = Fix(e.Attack, 0.02, 0, AdsrEdit.MaxAttack);
            s.StudioDecay = Fix(e.Decay, 0.25, 0, AdsrEdit.MaxDecay);
            s.StudioSustain = Fix(e.Sustain, 0.35, 0, 1);
            s.StudioRelease = Fix(e.Release, 0.6, 0, AdsrEdit.MaxRelease);
            s.StudioGain = Fix(p.AudioGain, 1, 0.2, 4);
        }

        // null = kullanıcı seçmedi (TufAcpiLight.DefaultWrite geçerli).
        public static TufWrite? ParseWrite(string name)
        {
            if (name == WriteFast) return TufWrite.Fast;
            if (name == WritePersist) return TufWrite.Persist;
            return null;
        }

        public static string WriteName(TufWrite w) { return w == TufWrite.Fast ? WriteFast : WritePersist; }
    }

    // Hangi girdi kaynağı açık olmalı? Klavye kancası yalnızca tepki modu ya da ağırlığı > 0 olan tepki katmanında.
    public static class StudioLifecycle
    {
        public static void Needs(StudioParams p, out bool keyHook, out bool screen, out bool audio)
        {
            if (p == null) p = new StudioParams();
            var mode = StudioModes.Find(p.ModeId) ?? StudioModes.All[0];
            bool layer = StudioModes.Find(p.ReactiveLayerId) is IReactiveLayer && !double.IsNaN(p.Blend) && p.Blend > 0;
            keyHook = mode.Reactive || layer;
            screen = mode.NeedsScreen;
            audio = mode.NeedsAudio;
        }
    }

    public static class StudioNav
    {
        // Önceki mod (başta sona döner). Bilinmeyen/null id -> son mod.
        public static IStudioMode Prev(string currentId)
        {
            var all = StudioModes.All;
            int i = -1;
            for (int k = 0; k < all.Count; k++) if (all[k].Id == currentId) { i = k; break; }
            if (i < 0) return all[all.Count - 1];
            return all[(i - 1 + all.Count) % all.Count];
        }

        public static IList<IStudioMode> Layers()
        {
            return StudioModes.All.Where(m => m is IReactiveLayer).ToList();
        }
    }

    public enum VisualKind { Ring, Flame, Ball }

    public static class StudioVisual
    {
        static readonly string[] Calm = { "breathing", "static", "heartbeat", "bloom", "sine", "stream", "twinkle", "ambilight" };

        // Ses modu -> plazma halkası; sakin modlar -> mum alevi; enerjik modlar -> zıplayan top.
        public static VisualKind Kind(string modeId)
        {
            var m = StudioModes.Find(modeId) ?? StudioModes.All[0];
            if (m.NeedsAudio) return VisualKind.Ring;
            return Calm.Contains(m.Id) ? VisualKind.Flame : VisualKind.Ball;
        }
    }

    // Hazır atmosfer: mod + renkler + hız + parlaklık + katman ve uygulamanın vurgu rengi (ölçülü).
    public class Vibe
    {
        public string Id, Name, ModeId, LayerId;
        public Color Primary, Secondary, Accent;
        public double Speed, Brightness, Blend;

        public StudioParams ApplyTo(StudioParams current)
        {
            var p = (current ?? new StudioParams()).Clone();
            p.ModeId = ModeId;
            p.Primary = Primary;
            p.Secondary = Secondary;
            p.Speed = Speed;
            p.Brightness = Brightness;
            p.ReactiveLayerId = LayerId;
            p.Blend = Blend;
            return p;
        }
    }

    public static class Vibes
    {
        public static readonly Color DefaultAccent = Color.FromArgb(0xE5, 0x48, 0x4D);

        static readonly List<Vibe> all = new List<Vibe>
        {
            // Meteor: rastgele çakan damlalar; tuşa basınca lazer katmanı.
            V("cyberpunk-rain", "Cyberpunk Yağmuru", "meteor", Color.FromArgb(255, 255, 40, 170), Color.FromArgb(255, 0, 220, 255), 1.3, 1.0, "laser", 0.45, Color.FromArgb(0xC4, 0x5A, 0x9C)),
            // Sabit, kısık, sıcak amber; yazarken hafif tepki.
            V("night-coding", "Gece Kodlama", "static", Color.FromArgb(255, 255, 140, 40), Color.FromArgb(255, 120, 60, 10), 1.0, 0.35, "reactive", 0.35, Color.FromArgb(0xC8, 0x96, 0x4B)),
            // Nefes: turuncu ve kırmızı nefesler arasında yavaşça değişir (közleşen ateş).
            V("lofi-fireplace", "Lo-Fi Şömine", "breathing", Color.FromArgb(255, 255, 96, 20), Color.FromArgb(255, 200, 30, 10), 0.6, 0.8, null, 0, Color.FromArgb(0xD0, 0x6A, 0x3E)),
            // Akış: yeşil-turkuaz ile mor arasında yumuşak geçiş (Wave tam gökkuşağıdır, renkleri kullanmaz).
            V("northern-lights", "Kuzey Işıkları", "stream", Color.FromArgb(255, 0, 230, 160), Color.FromArgb(255, 140, 70, 255), 0.7, 0.9, null, 0, Color.FromArgb(0x4A, 0xAE, 0x98)),
            // Ekranın baskın rengi.
            V("ambilight-cinema", "Ambilight Sinema", "ambilight", Color.FromArgb(255, 255, 255, 255), Color.FromArgb(255, 46, 168, 255), 1.0, 1.0, null, 0, Color.FromArgb(0x7F, 0x9C, 0xC4)),
        };

        static Vibe V(string id, string name, string mode, Color primary, Color secondary, double speed, double brightness, string layer, double blend, Color accent)
        {
            return new Vibe { Id = id, Name = name, ModeId = mode, Primary = primary, Secondary = secondary, Speed = speed, Brightness = brightness, LayerId = layer, Blend = blend, Accent = accent };
        }

        public static IList<Vibe> All { get { return all.AsReadOnly(); } }

        public static Vibe Find(string id)
        {
            if (id == null) return null;
            return all.FirstOrDefault(v => v.Id == id);
        }

        public static Color AccentFor(string id)
        {
            var v = Find(id);
            return v == null ? DefaultAccent : v.Accent;
        }
    }

    // ADSR düzenleyicisi: zaman ekseni karekök ölçekli (kısa atak da tutulabilsin), sabit 4,6 sn.
    // Tutamaklar: 0 = atak tepesi (A, 1), 1 = sönüş sonu (A+D, S), 2 = bırakma sonu (A+D+tutma+R, 0).
    public static class AdsrEdit
    {
        public const double MaxAttack = 0.5, MaxDecay = 1.0, MaxRelease = 2.0, Span = 4.6;

        static double Pos(double v) { return double.IsNaN(v) || v < 0 ? 0 : v; }
        static double Clamp(double v, double lo, double hi) { return double.IsNaN(v) ? lo : Math.Max(lo, Math.Min(hi, v)); }

        // Adsr.Curve ile aynı tutma süresi.
        public static double Hold(Adsr e)
        {
            return Math.Max(0.05, 0.3 * (Pos(e.Attack) + Pos(e.Decay) + Pos(e.Release)));
        }

        public static double Total(Adsr e)
        {
            return Pos(e.Attack) + Pos(e.Decay) + Hold(e) + Pos(e.Release);
        }

        public static double TimeToX(double t, double width)
        {
            return Math.Sqrt(Clamp(t / Span, 0, 1)) * width;
        }

        public static double XToTime(double x, double width)
        {
            if (width <= 0) return 0;
            double u = Clamp(x / width, 0, 1);
            return u * u * Span;
        }

        public static void Handle(Adsr e, int handle, out double t, out double level)
        {
            double a = Pos(e.Attack), d = Pos(e.Decay);
            if (handle == 0) { t = a; level = 1; }
            else if (handle == 1) { t = a + d; level = Clamp(e.Sustain, 0, 1); }
            else { t = Total(e); level = 0; }
        }

        // Tutamağı (t, level) noktasına sürükler; yeni (kırpılmış) zarf döner, girdi değişmez.
        public static Adsr Drag(Adsr e, int handle, double t, double level)
        {
            var n = (e ?? Adsr.Default()).Clone();
            double a = Pos(n.Attack), d = Pos(n.Decay);
            if (handle == 0) n.Attack = Clamp(t, 0, MaxAttack);
            else if (handle == 1)
            {
                n.Decay = Clamp(t - a, 0, MaxDecay);
                n.Sustain = Clamp(level, 0, 1);
            }
            else
            {
                // t = a + d + max(0.05, 0.3(a+d+r)) + r  ->  r'yi çöz.
                double r = t / 1.3 - (a + d);
                if (0.3 * (a + d + r) < 0.05) r = t - a - d - 0.05;
                n.Release = Clamp(r, 0, MaxRelease);
            }
            return n;
        }
    }

    // Pencere kenarı rengi (Windows 11 DWMWA_BORDER_COLOR): seyreltme ve renk dönüşümü.
    public static class BorderGlow
    {
        public const int Attribute = 34;                         // DWMWA_BORDER_COLOR
        public const int Default = unchecked((int)0xFFFFFFFF);   // DWMWA_COLOR_DEFAULT

        public static bool Supported(int build) { return build >= 22000; }

        // COLORREF = 0x00BBGGRR
        public static int ColorRef(Color c) { return c.R | (c.G << 8) | (c.B << 16); }

        public static Color Dim(Color c) { return RgbMath.Scale(c, 0.6); }
    }

    // En çok saniyede 1/minInterval kez ve yalnızca renk değişince "güncelle" der.
    public class ColorThrottle
    {
        readonly double minInterval;
        double last = double.NegativeInfinity;
        int lastArgb;
        bool has;

        public ColorThrottle(double minIntervalSeconds) { minInterval = minIntervalSeconds; }

        public bool Should(double now, Color c)
        {
            int argb = c.ToArgb();
            if (has && argb == lastArgb) return false;
            if (now - last < minInterval) return false;
            last = now;
            lastArgb = argb;
            has = true;
            return true;
        }

        public void Reset() { has = false; last = double.NegativeInfinity; }
    }

    // Uygulama profili listesi işlemleri. Liste her zaman YENİ bir kopya olarak döner (izleyici canlı listeyi okur).
    public static class ProfileOps
    {
        public static AppProfile FromParams(string exe, StudioParams p)
        {
            if (p == null) p = new StudioParams();
            return new AppProfile
            {
                Exe = (exe ?? "").Trim(),
                ModeId = p.ModeId,
                Primary = RgbMath.Opaque(p.Primary).ToArgb(),
                Secondary = RgbMath.Opaque(p.Secondary).ToArgb(),
                Speed = RgbMath.ClampSpeed(p.Speed),
                Brightness = double.IsNaN(p.Brightness) ? 1 : Math.Max(0, Math.Min(1, p.Brightness)),
            };
        }

        // Profilin yalnızca taşıdığı alanları değiştirir; katman, zarf, kazanç olduğu gibi kalır.
        public static StudioParams Apply(StudioParams current, AppProfile prof)
        {
            var p = (current ?? new StudioParams()).Clone();
            if (prof == null) return p;
            if (StudioModes.Find(prof.ModeId) != null) p.ModeId = prof.ModeId;
            if (prof.Primary != 0) p.Primary = Color.FromArgb(255, Color.FromArgb(prof.Primary));
            if (prof.Secondary != 0) p.Secondary = Color.FromArgb(255, Color.FromArgb(prof.Secondary));
            p.Speed = RgbMath.ClampSpeed(prof.Speed);
            p.Brightness = double.IsNaN(prof.Brightness) ? 1 : Math.Max(0, Math.Min(1, prof.Brightness));
            return p;
        }

        static bool Same(string a, string b)
        {
            return string.Equals(ProfileStore.Clean(a), ProfileStore.Clean(b), StringComparison.OrdinalIgnoreCase);
        }

        public static List<AppProfile> Upsert(IEnumerable<AppProfile> list, AppProfile p)
        {
            var n = (list ?? new List<AppProfile>()).Where(x => x != null && !Same(x.Exe, p.Exe)).ToList();
            n.Add(p);
            return n;
        }

        public static List<AppProfile> Remove(IEnumerable<AppProfile> list, string exe)
        {
            return (list ?? new List<AppProfile>()).Where(x => x != null && !Same(x.Exe, exe)).ToList();
        }

        // Fanatic'in kendi penceresi ön plandaysa "değişiklik yok" ("") sayılır.
        public static string OwnFilter(string foreground, string own)
        {
            if (Same(foreground, own)) return "";
            return foreground ?? "";
        }
    }
}
