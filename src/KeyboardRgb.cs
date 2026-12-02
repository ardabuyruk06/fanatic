using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Threading;

namespace Fanatic
{
    // Klavye RGB arka ucu. TUF dizüstüleri ACPI (ATKACPI) üzerinden, ROG/Strix/Zephyrus USB HID (Aura) üzerinden konuşur.
    public interface IKeyboardLight
    {
        string Name { get; }
        bool IsAvailable { get; }
        bool Tested { get; }
        bool SetColor(Color c);                               // tek renk, sabit, olabildiğince hızlı
        bool SetHardwareMode(int mode, Color c, int speed);   // donanım efekti; speed: 0 yavaş, 1 normal, 2 hızlı
    }

    // Donanım (firmware) efekt numaraları. Kaynak: G-Helper app/USB/Aura.cs, enum AuraMode
    // (AuraStatic = 0, AuraBreathe = 1, AuraColorCycle = 2, AuraRainbow = 3, AuraStrobe = 10).
    // TUF ACPI aynı numaraları kullanır: G-Helper ApplyAura() -> Program.acpi.TUFKeyboardRGB(Mode, Color1, _speed).
    public static class AuraModes
    {
        public const int Static = 0, Breathe = 1, ColorCycle = 2, Rainbow = 3, Strobe = 10;

        // Hız baytı. Kaynak: G-Helper Aura.cs ApplyAura(): Normal 0xeb, Fast 0xf5, diğer (Slow) 0xe1;
        // Linux drivers/platform/x86/asus-wmi.c kbd_rgb_mode_store(): 0 -> 0xe1, 1 -> 0xeb, 2 -> 0xf5, geçersiz -> 0xeb.
        public static byte SpeedByte(int speed)
        {
            if (speed == 0) return 0xe1;
            if (speed == 2) return 0xf5;
            return 0xeb;
        }
    }

    // TUF yazılım karelerinin komutu. Persist = 0xb4 (kaydet+uygula, G-Helper'ın TUF'ta gönderdiği; varsayılan),
    // Fast = 0xb3 (yalnızca ayarla). FX506HC'de BIOS 0xb3'e 1 döndürüyor ama EC uygulamıyor; bu yüzden varsayılan Persist.
    public enum TufWrite { Persist, Fast }

    // TUF dizüstüleri: klavye RGB'si BIOS'un WMI/ACPI "DEVS" yöntemiyle ayarlanır.
    public class TufAcpiLight : IKeyboardLight
    {
        // Yeni örneklerin başlangıç yazma kipi.
        public static TufWrite DefaultWrite = TufWrite.Persist;

        // RGB güç/durum aygıtı (açılış/uyanık/uyku/kapanış'ta ışık). Kaynak: G-Helper AsusACPI.cs TUF_KB_STATE = 0x00100057.
        public const uint TufKbState = 0x00100057;
        // Aygıt kimlikleri. Kaynak: Linux include/linux/platform_data/x86/asus-wmi.h
        // (ASUS_WMI_DEVID_TUF_RGB_MODE 0x00100056, ASUS_WMI_DEVID_TUF_RGB_MODE2 0x0010005A);
        // G-Helper AsusACPI.cs aynı değerleri TUF_KB / TUF_KB2 olarak tanımlar.
        public const uint TufKb = 0x00100056;
        public const uint TufKb2 = 0x0010005A;

        // Komut baytı. Linux kbd_rgb_mode_store(): "B3 is set and B4 is save to BIOS".
        // G-Helper TUFKeyboardRGB() her zaman 0xb4 gönderir (TUF_KB2 yedeğinde önce 0xb3 sonra 0xb4).
        public const byte CmdSet = 0xb3, CmdSave = 0xb4;

        readonly AsusAcpi acpi;
        uint device;          // 0 = henüz bakılmadı, 1 = yok, aksi halde kullanılacak aygıt kimliği
        bool frameSaveFallback; // Fast kipinde 0xb3 reddedilirse kareleri de 0xb4 ile göndermeye geç
        volatile TufWrite write = DefaultWrite;

        public TufAcpiLight(AsusAcpi acpi) { this.acpi = acpi; }

        public TufWrite Write { get { return write; } set { write = value; } }

        public string Name { get { return "TUF (ACPI)"; } }
        public bool Tested { get { return true; } }   // denenen model: TUF F15 FX506HC

        // Linux asus_wmi_add(): önce TUF_RGB_MODE, yoksa TUF_RGB_MODE2 (asus_wmi_dev_is_present = DSTS'de 0x00010000 biti).
        // Seçim bir kez yapılır; her karede yeniden denenmez.
        uint Device
        {
            get
            {
                if (device == 0)
                {
                    uint d = 1;
                    try
                    {
                        if (acpi != null && acpi.IsConnected)
                        {
                            if (acpi.Supports(TufKb)) d = TufKb;
                            else if (acpi.Supports(TufKb2)) d = TufKb2;
                        }
                    }
                    catch { d = 1; }
                    device = d;
                }
                return device;
            }
        }

        public bool IsAvailable { get { return Device != 1; } }

        // 6 baytlık paket: [cmd, mode, R, G, B, speed].
        // Kaynak: G-Helper AsusACPI.cs TUFKeyboardRGB(): setting[0]=0xb4, [1]=mode, [2..4]=R,G,B, [5]=speed;
        // Linux kbd_rgb_mode_store(): arg0 = cmd | mode<<8 | r<<16 | g<<24, arg1 = b | speed<<8 (aynı bayt sırası).
        // Mod sıkıştırma Linux'tan: "if (mode >= 12 || mode == 9) mode = 10" (bilinen kullanılabilir modlar).
        public static byte[] Pack(int mode, Color c, int speed)
        {
            return Pack(mode, c, speed, true);
        }

        public static byte[] Pack(int mode, Color c, int speed, bool save)
        {
            if (mode < 0) mode = 0;
            if (mode >= 12 || mode == 9) mode = 10;
            return new byte[] { save ? CmdSave : CmdSet, (byte)mode, c.R, c.G, c.B, AuraModes.SpeedByte(speed) };
        }

        public static byte[] Pack(int mode, Color c, int speed, TufWrite w)
        {
            return Pack(mode, c, speed, w != TufWrite.Fast);
        }

        // Durum aygıtı paketi: [0xbd, kaydet, bayraklar, 0]. 0xbd zorunlu ilk bayt (Linux: "Nothing happens otherwise").
        // Bayraklar Linux kbd_rgb_state_store() bitleri: açılış BIT(1), uyanık BIT(3), uyku BIT(5), kapanış BIT(7) -> 0xAA.
        // Kaydet baytı G-Helper TUFKeyboardPower()'daki 0x01 << 8. (G-Helper bayrakları iki bitlik maskelerle 0xFF yapar,
        // Linux kaydet için BIT(2) = 0x04 kullanır; burada istenen düzen uygulandı.)
        public static byte[] AwakePacket(bool save)
        {
            byte flags = (1 << 1) | (1 << 3) | (1 << 5) | (1 << 7);
            return new byte[] { 0xbd, save ? (byte)0x01 : (byte)0x00, flags, 0x00 };
        }

        // Klavye ışığını tüm durumlarda açık tut (EC'nin ışığı kendiliğinden söndürmemesi için).
        // G-Helper gibi: kaydetmeli paket 0 dönerse kaydetmeden yeniden gönderilir.
        public bool EnsureAwake()
        {
            if (Device == 1) return false;
            try
            {
                int r = acpi.DeviceSet(TufKbState, AwakePacket(true));
                if (r == 0) r = acpi.DeviceSet(TufKbState, AwakePacket(false));
                return r == 1;
            }
            catch { return false; }
        }

        // Yazılım efektleri için kare. Persist (varsayılan): G-Helper gibi 0xb4 (ApplyDirect -> TUFKeyboardRGB(0, color, 0)).
        // FX506HC'de 0xb3'e BIOS 1 döndürür ama renk klavyeye geçmez; bu yüzden 0xb3 yalnızca Fast kipinde denenir.
        // Statik modda hız baytı anlamsız; G-Helper ApplyGPUColor/ApplyBattery gibi 0xeb (normal) gönderilir.
        public bool SetColor(Color c)
        {
            uint d = Device;
            if (d == 1) return false;
            try
            {
                if (write != TufWrite.Fast || frameSaveFallback) return acpi.DeviceSet(d, Pack(AuraModes.Static, c, 1, true)) == 1;
                if (acpi.DeviceSet(d, Pack(AuraModes.Static, c, 1, false)) == 1) return true;
                // 0xb3 reddedildi ama 0xb4 kabul edildiyse firmware yalnızca kaydetmeyi tanıyor: G-Helper davranışına geç.
                // İkisi de başarısızsa geçici hata sayılır, bayrak değişmez.
                bool ok = acpi.DeviceSet(d, Pack(AuraModes.Static, c, 1, true)) == 1;
                if (ok) frameSaveFallback = true;
                return ok;
            }
            catch { return false; }
        }

        // Donanım efekti: G-Helper ile birebir. TUF_KB'ye 0xb4; TUF_KB2'de önce 0xb3 sonra 0xb4.
        public bool SetHardwareMode(int mode, Color c, int speed)
        {
            uint d = Device;
            if (d == 1) return false;
            try
            {
                if (d == TufKb2)
                {
                    acpi.DeviceSet(d, Pack(mode, c, speed, false));
                    return acpi.DeviceSet(d, Pack(mode, c, speed, true)) == 1;
                }
                return acpi.DeviceSet(d, Pack(mode, c, speed, true)) == 1;
            }
            catch { return false; }
        }
    }

    public static class KeyboardLights
    {
        // TUF ACPI destekleniyorsa o, değilse ilk ASUS Aura HID aygıtı, o da yoksa null.
        public static IKeyboardLight Detect(AsusAcpi acpi)
        {
            try
            {
                var tuf = new TufAcpiLight(acpi);
                if (tuf.IsAvailable) return tuf;
            }
            catch { }
            try
            {
                var hid = new AuraHidLight();
                if (hid.IsAvailable) return hid;
                hid.Dispose();
            }
            catch { }
            return null;
        }
    }

    public class RgbContext
    {
        public Color Primary;
        public Color Secondary;
        public double Speed;   // 0.25..3, 1 = normal
        public int CpuTemp;    // -1 bilinmiyor

        public RgbContext()
        {
            Primary = Color.FromArgb(255, 255, 255, 255);
            Secondary = Color.FromArgb(255, 0, 120, 255);
            Speed = 1;
            CpuTemp = -1;
        }
    }

    public class RgbEffect
    {
        public string Id;
        public string Name;      // Türkçe
        public string Group;     // "Donanım", "Doğa", "Ritim", "Tema", "Sistem"
        public bool UsesSecondary;
        public bool IsHardware;
        public int HardwareMode;

        readonly Func<double, RgbContext, Color> render;

        public RgbEffect(string id, string name, string group, bool usesSecondary, Func<double, RgbContext, Color> render)
        {
            Id = id; Name = name; Group = group; UsesSecondary = usesSecondary;
            this.render = render;
        }

        public static RgbEffect Hardware(string id, string name, int mode)
        {
            var e = new RgbEffect(id, name, "Donanım", false, null);
            e.IsHardware = true;
            e.HardwareMode = mode;
            return e;
        }

        // Yazılım efektleri için o anki renk. Donanım efektlerinde önizleme olarak ana renk döner.
        public Color Frame(double seconds, RgbContext ctx)
        {
            if (ctx == null) ctx = new RgbContext();
            if (render == null) return RgbMath.Opaque(ctx.Primary);
            Color c;
            try { c = render(seconds * RgbMath.ClampSpeed(ctx.Speed), ctx); }
            catch { c = ctx.Primary; }
            return RgbMath.Opaque(c);
        }
    }

    // Renk ve gürültü yardımcıları. Rastgele görünen efektler System.Random değil, t'nin saf karma fonksiyonu
    // (iş parçacığı güvenli, tekrarlanabilir, kare kare akıcı).
    public static class RgbMath
    {
        public static double ClampSpeed(double s)
        {
            if (double.IsNaN(s) || s <= 0) return 1;
            return Math.Max(0.25, Math.Min(3, s));
        }

        public static Color Opaque(Color c) { return Color.FromArgb(255, c.R, c.G, c.B); }

        static int B(double v)
        {
            if (double.IsNaN(v)) return 0;
            return (int)Math.Round(Math.Max(0, Math.Min(255, v)));
        }

        public static Color Rgb(double r, double g, double b) { return Color.FromArgb(255, B(r), B(g), B(b)); }

        public static Color Scale(Color c, double k)
        {
            k = Math.Max(0, Math.Min(1, k));
            return Rgb(c.R * k, c.G * k, c.B * k);
        }

        public static Color Lerp(Color a, Color b, double t)
        {
            t = Math.Max(0, Math.Min(1, t));
            return Rgb(a.R + (b.R - a.R) * t, a.G + (b.G - a.G) * t, a.B + (b.B - a.B) * t);
        }

        // h: 0..360, s,v: 0..1
        public static Color Hsv(double h, double s, double v)
        {
            h = ((h % 360) + 360) % 360;
            s = Math.Max(0, Math.Min(1, s));
            v = Math.Max(0, Math.Min(1, v));
            double c = v * s, x = c * (1 - Math.Abs((h / 60) % 2 - 1)), m = v - c;
            double r, g, b;
            if (h < 60) { r = c; g = x; b = 0; }
            else if (h < 120) { r = x; g = c; b = 0; }
            else if (h < 180) { r = 0; g = c; b = x; }
            else if (h < 240) { r = 0; g = x; b = c; }
            else if (h < 300) { r = x; g = 0; b = c; }
            else { r = c; g = 0; b = x; }
            return Rgb((r + m) * 255, (g + m) * 255, (b + m) * 255);
        }

        // Çok duraklı geçiş: t 0..1 arası, durakların arasında yumuşak.
        public static Color Gradient(double t, params Color[] stops)
        {
            t = t - Math.Floor(t);
            double p = t * stops.Length;
            int i = (int)Math.Floor(p) % stops.Length;
            return Lerp(stops[i], stops[(i + 1) % stops.Length], Smooth(p - Math.Floor(p)));
        }

        public static double Smooth(double x) { x = Math.Max(0, Math.Min(1, x)); return x * x * (3 - 2 * x); }

        // 0..1 arası tamsayı karması.
        public static double Hash(long n, int seed)
        {
            unchecked
            {
                ulong x = (ulong)n * 0x9E3779B97F4A7C15UL + (ulong)seed * 0xBF58476D1CE4E5B9UL;
                x ^= x >> 30; x *= 0xBF58476D1CE4E5B9UL;
                x ^= x >> 27; x *= 0x94D049BB133111EBUL;
                x ^= x >> 31;
                return (x >> 11) * (1.0 / 9007199254740992.0);
            }
        }

        // Yumuşak değer gürültüsü, 0..1.
        public static double Noise(double x, int seed)
        {
            double f = Math.Floor(x);
            long i = (long)f;
            return Hash(i, seed) + (Hash(i + 1, seed) - Hash(i, seed)) * Smooth(x - f);
        }

        // Nefes eğrisi 0..1, gözle doğrusal görünmesi için karesi alınır.
        public static double Breath(double t, double period)
        {
            double s = 0.5 - 0.5 * Math.Cos(2 * Math.PI * t / period);
            return s * s;
        }
    }

    public static class RgbEffects
    {
        static readonly List<RgbEffect> all = Build();

        public static IList<RgbEffect> All { get { return all.AsReadOnly(); } }

        public static RgbEffect Find(string id)
        {
            if (id == null) return null;
            foreach (var e in all) if (e.Id == id) return e;
            return null;
        }

        static Color C(int r, int g, int b) { return Color.FromArgb(255, r, g, b); }

        static List<RgbEffect> Build()
        {
            var l = new List<RgbEffect>();

            // --- Donanım: klavyenin kendi firmware efektleri (iş parçacığı yok, tek çağrı) ---
            l.Add(RgbEffect.Hardware("sabit", "Sabit", AuraModes.Static));
            l.Add(RgbEffect.Hardware("nefes", "Nefes", AuraModes.Breathe));
            l.Add(RgbEffect.Hardware("renk-dongusu", "Renk döngüsü", AuraModes.ColorCycle));
            l.Add(RgbEffect.Hardware("gokkusagi", "Gökkuşağı", AuraModes.Rainbow));
            l.Add(RgbEffect.Hardware("flas", "Flaş", AuraModes.Strobe));

            // --- Ritim ---
            l.Add(new RgbEffect("yumusak-nefes", "Yumuşak nefes", "Ritim", false, delegate(double t, RgbContext x)
            {
                return RgbMath.Scale(x.Primary, 0.04 + 0.96 * RgbMath.Breath(t, 4.0));
            }));
            l.Add(new RgbEffect("gokkusagi-akisi", "Gökkuşağı akışı", "Ritim", false, delegate(double t, RgbContext x)
            {
                return RgbMath.Hsv(t * 45, 1, 1);   // 8 sn'de tam tur
            }));
            l.Add(new RgbEffect("kalp-atisi", "Kalp atışı", "Ritim", false, delegate(double t, RgbContext x)
            {
                double p = t % 1.2;   // 50 nabız/dk: "lüp-düp" ve dinlenme
                double k = Math.Exp(-Math.Pow((p - 0.10) / 0.05, 2)) + 0.65 * Math.Exp(-Math.Pow((p - 0.32) / 0.06, 2));
                return RgbMath.Scale(x.Primary, 0.08 + 0.92 * Math.Min(1, k));
            }));
            l.Add(new RgbEffect("iki-renk", "İki renk geçişi", "Ritim", true, delegate(double t, RgbContext x)
            {
                return RgbMath.Lerp(x.Primary, x.Secondary, 0.5 - 0.5 * Math.Cos(2 * Math.PI * t / 5.0));
            }));
            l.Add(new RgbEffect("polis", "Polis", "Ritim", false, delegate(double t, RgbContext x)
            {
                // Her yarım saniyede bir renk; içinde iki kısa çakma.
                double p = t % 1.0;
                bool red = p < 0.5;
                double q = p % 0.5;
                bool on = (q < 0.09) || (q > 0.16 && q < 0.25);
                if (!on) return C(0, 0, 0);
                return red ? C(255, 0, 0) : C(0, 40, 255);
            }));
            l.Add(new RgbEffect("neon", "Neon", "Ritim", false, delegate(double t, RgbContext x)
            {
                // Tam parlak tüp, hafif titreşim ve arada bir kısa sönme.
                double buzz = 0.90 + 0.10 * RgbMath.Noise(t * 9, 11);
                long slot = (long)Math.Floor(t / 0.35);
                if (RgbMath.Hash(slot, 12) < 0.07 && (t % 0.35) < 0.12) buzz = 0.15;
                return RgbMath.Scale(x.Primary, buzz);
            }));

            // --- Doğa ---
            l.Add(new RgbEffect("ates", "Ateş", "Doğa", false, delegate(double t, RgbContext x)
            {
                double n = 0.6 * RgbMath.Noise(t * 6, 21) + 0.4 * RgbMath.Noise(t * 15, 22);
                return FireColor(n);
            }));
            l.Add(new RgbEffect("mum", "Mum", "Doğa", false, delegate(double t, RgbContext x)
            {
                double n = 0.7 * RgbMath.Noise(t * 2.5, 31) + 0.3 * RgbMath.Noise(t * 7, 32);
                return RgbMath.Scale(C(255, 110, 20), 0.35 + 0.30 * n);
            }));
            l.Add(new RgbEffect("lav", "Lav", "Doğa", false, delegate(double t, RgbContext x)
            {
                double n = RgbMath.Noise(t * 0.35, 41);
                return RgbMath.Lerp(C(120, 0, 0), C(255, 80, 0), n * n);
            }));
            l.Add(new RgbEffect("okyanus", "Okyanus", "Doğa", false, delegate(double t, RgbContext x)
            {
                double w = 0.5 + 0.35 * Math.Sin(2 * Math.PI * t / 6.0) + 0.15 * Math.Sin(2 * Math.PI * t / 2.3);
                return RgbMath.Lerp(C(0, 20, 120), C(0, 170, 200), w);
            }));
            l.Add(new RgbEffect("buz", "Buz", "Doğa", false, delegate(double t, RgbContext x)
            {
                double n = RgbMath.Noise(t * 0.8, 51);
                return RgbMath.Lerp(C(120, 200, 255), C(235, 250, 255), n);
            }));
            l.Add(new RgbEffect("orman", "Orman", "Doğa", false, delegate(double t, RgbContext x)
            {
                double n = RgbMath.Noise(t * 0.5, 61);
                return RgbMath.Lerp(C(10, 90, 10), C(110, 200, 30), n);
            }));
            l.Add(new RgbEffect("aurora", "Aurora", "Doğa", false, delegate(double t, RgbContext x)
            {
                return RgbMath.Gradient(t / 14.0 + 0.15 * RgbMath.Noise(t * 0.4, 71),
                    C(0, 255, 120), C(0, 200, 200), C(90, 40, 255), C(0, 255, 160));
            }));
            l.Add(new RgbEffect("gun-batimi", "Gün batımı", "Doğa", false, delegate(double t, RgbContext x)
            {
                return RgbMath.Gradient(t / 16.0, C(255, 120, 0), C(255, 50, 60), C(200, 20, 120), C(90, 10, 140));
            }));
            l.Add(new RgbEffect("simsek", "Şimşek", "Doğa", false, delegate(double t, RgbContext x)
            {
                // Koyu fırtına mavisi; rastgele aralıklarla çift çakan beyaz şimşek.
                Color baseC = RgbMath.Lerp(C(5, 5, 40), C(15, 15, 70), RgbMath.Noise(t * 0.7, 81));
                long slot = (long)Math.Floor(t / 1.5);
                double p = t - slot * 1.5;
                if (RgbMath.Hash(slot, 82) < 0.35)
                {
                    double s = RgbMath.Hash(slot, 83) * 0.8;   // slot içindeki başlangıç
                    double d = p - s;
                    double k = 0;
                    if (d >= 0 && d < 0.06) k = 1;
                    else if (d >= 0.10 && d < 0.30) k = 1 - (d - 0.10) / 0.20;
                    if (k > 0) return RgbMath.Lerp(baseC, C(235, 235, 255), k);
                }
                return baseC;
            }));

            // --- Tema ---
            l.Add(new RgbEffect("synthwave", "Synthwave", "Tema", false, delegate(double t, RgbContext x)
            {
                double s = 0.5 - 0.5 * Math.Cos(2 * Math.PI * t / 3.0);
                return RgbMath.Lerp(C(255, 0, 170), C(0, 220, 255), RgbMath.Smooth(s));
            }));
            l.Add(new RgbEffect("matrix", "Matrix", "Tema", false, delegate(double t, RgbContext x)
            {
                double g = 0.35 + 0.65 * RgbMath.Noise(t * 3, 91);
                long slot = (long)Math.Floor(t / 0.2);
                if (RgbMath.Hash(slot, 92) < 0.08) return C(180, 255, 180);   // kısa "glitch"
                return RgbMath.Rgb(0, 255 * g, 30 * g);
            }));
            l.Add(new RgbEffect("pastel", "Pastel", "Tema", false, delegate(double t, RgbContext x)
            {
                return RgbMath.Hsv(t * 18, 0.35, 1);   // 20 sn'de tam tur, düşük doygunluk
            }));
            l.Add(new RgbEffect("yildiz-tozu", "Yıldız tozu", "Tema", true, delegate(double t, RgbContext x)
            {
                // Loş ana renk zemin; rastgele anlarda ikinci renkte parlayıp sönen kıvılcım.
                Color baseC = RgbMath.Scale(x.Primary, 0.12);
                long slot = (long)Math.Floor(t / 0.7);
                double p = (t - slot * 0.7) / 0.7;
                double k = 0;
                if (RgbMath.Hash(slot, 101) < 0.55)
                    k = Math.Sin(Math.PI * p) * (0.5 + 0.5 * RgbMath.Hash(slot, 102));
                return RgbMath.Lerp(baseC, x.Secondary, k * k);
            }));

            // --- Sistem ---
            l.Add(new RgbEffect("sicaklik", "Sıcaklık haritası", "Sistem", false, delegate(double t, RgbContext x)
            {
                return TempColor(x.CpuTemp, t);
            }));
            l.Add(new RgbEffect("gece-lambasi", "Gece lambası", "Sistem", false, delegate(double t, RgbContext x)
            {
                return C(60, 22, 3);   // loş sıcak amber, sabit (motor yalnızca bir kez gönderir)
            }));

            return l;
        }

        static Color FireColor(double n)
        {
            if (n < 0.5) return RgbMath.Lerp(Color.FromArgb(255, 160, 12, 0), Color.FromArgb(255, 255, 70, 0), n / 0.5);
            return RgbMath.Lerp(Color.FromArgb(255, 255, 70, 0), Color.FromArgb(255, 255, 190, 30), (n - 0.5) / 0.5);
        }

        // 40 °C mavi -> camgöbeği -> yeşil -> sarı -> 95 °C kırmızı. Bilinmiyorsa loş mavi yavaş nefes.
        public static Color TempColor(int temp, double t)
        {
            if (temp < 0) return RgbMath.Scale(Color.FromArgb(255, 0, 60, 255), 0.25 + 0.25 * RgbMath.Breath(t, 6));
            double k = (temp - 40) / 55.0;
            k = Math.Max(0, Math.Min(1, k));
            return RgbMath.Hsv(230 * (1 - k), 1, 1);
        }
    }

    public class RgbEngine : IDisposable
    {
        const int FrameMs = 50;   // ~20 fps

        readonly IKeyboardLight light;
        readonly Func<int> cpuTemp;
        readonly object sync = new object();

        Thread thread;
        ManualResetEvent stopEvent;
        RgbEffect current;
        int framesSent, errors;

        public RgbEngine(IKeyboardLight light, Func<int> cpuTemp)
        {
            this.light = light;
            this.cpuTemp = cpuTemp;
        }

        public RgbEffect Current { get { return current; } }
        public int FramesSent { get { return Thread.VolatileRead(ref framesSent); } }
        public int Errors { get { return Thread.VolatileRead(ref errors); } }

        // Arayüzdeki 0.25..3 hız -> firmware hızı (0 yavaş, 1 normal, 2 hızlı).
        public static int HardwareSpeed(double speed)
        {
            speed = RgbMath.ClampSpeed(speed);
            if (speed < 0.75) return 0;
            if (speed > 1.5) return 2;
            return 1;
        }

        public void Start(RgbEffect effect, Color primary, Color secondary, double speed)
        {
            Stop();
            if (effect == null) return;
            var ctx = new RgbContext();
            ctx.Primary = RgbMath.Opaque(primary);
            ctx.Secondary = RgbMath.Opaque(secondary);
            ctx.Speed = RgbMath.ClampSpeed(speed);
            current = effect;
            if (light == null) return;

            if (effect.IsHardware)
            {
                Send(delegate { return light.SetHardwareMode(effect.HardwareMode, ctx.Primary, HardwareSpeed(ctx.Speed)); });
                return;
            }

            var ev = new ManualResetEvent(false);
            var th = new Thread(delegate() { Loop(effect, ctx, ev); });
            th.IsBackground = true;
            th.Name = "Fanatic RGB";
            lock (sync) { stopEvent = ev; thread = th; }
            th.Start();
        }

        public void Stop()
        {
            Thread th;
            ManualResetEvent ev;
            lock (sync)
            {
                th = thread; ev = stopEvent;
                thread = null; stopEvent = null;
            }
            current = null;
            try { if (ev != null) ev.Set(); } catch { }
            try { if (th != null && th != Thread.CurrentThread) th.Join(300); } catch { }
            try { if (ev != null) ev.Close(); } catch { }
        }

        public void Dispose() { Stop(); }

        bool Send(Func<bool> call)
        {
            Interlocked.Increment(ref framesSent);
            bool ok = false;
            try { ok = call(); } catch { ok = false; }
            if (!ok) Interlocked.Increment(ref errors);
            return ok;
        }

        int ReadTemp()
        {
            if (cpuTemp == null) return -1;
            try { return cpuTemp(); } catch { return -1; }
        }

        void Loop(RgbEffect effect, RgbContext ctx, ManualResetEvent ev)
        {
            try
            {
                var sw = Stopwatch.StartNew();
                long nextTempMs = 0;
                int rawTemp = -1;
                double smoothTemp = -1;
                bool haveLast = false;   // her Start'ta sıfır: ilk kare mutlaka gönderilir
                int last = 0;
                while (true)
                {
                    long now = sw.ElapsedMilliseconds;
                    if (now >= nextTempMs)
                    {
                        rawTemp = ReadTemp();
                        nextTempMs = now + 1000;
                    }
                    // Sıcaklık saniyede bir okunur; renk sıçramasın diye karelerde yumuşatılır.
                    if (rawTemp < 0) smoothTemp = -1;
                    else if (smoothTemp < 0) smoothTemp = rawTemp;
                    else smoothTemp += (rawTemp - smoothTemp) * 0.08;
                    ctx.CpuTemp = smoothTemp < 0 ? -1 : (int)Math.Round(smoothTemp);

                    Color c = effect.Frame(now / 1000.0, ctx);
                    int argb = c.ToArgb();
                    if (!haveLast || argb != last)
                    {
                        if (Send(delegate { return light.SetColor(c); }))
                        {
                            last = argb;
                            haveLast = true;
                        }
                    }
                    if (ev.WaitOne(FrameMs)) break;
                }
            }
            catch { }   // olay kapatıldıysa veya beklenmedik hata: sessizce çık
        }
    }
}
