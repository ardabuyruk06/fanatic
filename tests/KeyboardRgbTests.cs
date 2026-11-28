using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Linq;
using System.Threading;
using T = Fanatic.Tests.TestRunner;

namespace Fanatic.Tests
{
    public static class KeyboardRgbTests
    {
        // Donanıma hiçbir şey yazılmaz: motor testleri sahte ışıkla, TUF testleri bağlı olmayan sahte ACPI yoluyla çalışır.
        class FakeLight : IKeyboardLight
        {
            public readonly object Sync = new object();
            public int ColorCalls, HardwareCalls, LastMode = -1, LastSpeed = -1;
            public bool Throw;
            public List<Color> Colors = new List<Color>();

            public string Name { get { return "Sahte"; } }
            public bool IsAvailable { get { return true; } }
            public bool Tested { get { return true; } }

            public bool SetColor(Color c)
            {
                lock (Sync) { ColorCalls++; Colors.Add(c); }
                if (Throw) throw new InvalidOperationException("aygıt hatası");
                return true;
            }

            public bool SetHardwareMode(int mode, Color c, int speed)
            {
                lock (Sync) { HardwareCalls++; LastMode = mode; LastSpeed = speed; }
                if (Throw) throw new InvalidOperationException("aygıt hatası");
                return true;
            }

            public int Colorc { get { lock (Sync) { return ColorCalls; } } }
        }

        static IEnumerable<RgbEffect> Software { get { return RgbEffects.All.Where(e => !e.IsHardware); } }

        static RgbContext Ctx(Color p, Color s, double speed, int temp)
        {
            var c = new RgbContext();
            c.Primary = p; c.Secondary = s; c.Speed = speed; c.CpuTemp = temp;
            return c;
        }

        public static void TestAtLeast22Effects()
        {
            T.True(RgbEffects.All.Count >= 22, "en az 22 efekt, gelen " + RgbEffects.All.Count);
        }

        public static void TestUniqueIdsAndNames()
        {
            T.Eq(RgbEffects.All.Count, RgbEffects.All.Select(e => e.Id).Distinct().Count(), "id'ler benzersiz");
            T.Eq(RgbEffects.All.Count, RgbEffects.All.Select(e => e.Name).Distinct().Count(), "adlar benzersiz");
            T.True(RgbEffects.All.All(e => !string.IsNullOrEmpty(e.Name) && !string.IsNullOrEmpty(e.Group)), "ad ve grup dolu");
        }

        public static void TestFind()
        {
            T.Eq("Ateş", RgbEffects.Find("ates").Name, "Find(ates)");
            T.True(RgbEffects.Find("yok-boyle-efekt") == null, "bilinmeyen id null");
            T.True(RgbEffects.Find(null) == null, "null id null");
        }

        public static void TestHardwareEffectsFlagged()
        {
            var hw = RgbEffects.All.Where(e => e.IsHardware).ToList();
            T.True(hw.Count >= 4, "en az 4 donanım efekti");
            T.True(hw.All(e => e.Group == "Donanım"), "donanım efektleri Donanım grubunda");
            T.Eq(AuraModes.Static, RgbEffects.Find("sabit").HardwareMode, "Sabit = 0");
            T.Eq(AuraModes.Breathe, RgbEffects.Find("nefes").HardwareMode, "Nefes = 1");
            T.Eq(AuraModes.ColorCycle, RgbEffects.Find("renk-dongusu").HardwareMode, "Renk döngüsü = 2");
            T.Eq(AuraModes.Rainbow, RgbEffects.Find("gokkusagi").HardwareMode, "Gökkuşağı = 3");
            T.Eq(AuraModes.Strobe, RgbEffects.Find("flas").HardwareMode, "Flaş = 10");
            T.True(RgbEffects.All.Where(e => !e.IsHardware).All(e => e.Group != "Donanım"), "yazılım efektleri Donanım grubunda değil");
        }

        public static void TestRequiredEffectsPresent()
        {
            foreach (var id in new[] { "gokkusagi-akisi", "kalp-atisi", "ates", "mum", "lav", "okyanus", "buz", "orman", "aurora",
                                       "gun-batimi", "synthwave", "neon", "polis", "simsek", "matrix", "pastel", "iki-renk",
                                       "sicaklik", "yildiz-tozu", "gece-lambasi" })
                T.True(RgbEffects.Find(id) != null, "efekt var: " + id);
            T.True(RgbEffects.Find("iki-renk").UsesSecondary, "İki renk geçişi ikinci rengi kullanır");
        }

        public static void TestSoftwareFramesValid()
        {
            var ctxs = new[]
            {
                Ctx(Color.Red, Color.Blue, 1, -1),
                Ctx(Color.White, Color.Black, 0.25, 40),
                Ctx(Color.FromArgb(255, 0, 200, 80), Color.Yellow, 3, 95),
                Ctx(Color.Empty, Color.Empty, 0, 120),          // varsayılan/bozuk girdiler
                Ctx(Color.FromArgb(0, 10, 20, 30), Color.Transparent, double.NaN, -5),
                new RgbContext(),
            };
            foreach (var e in RgbEffects.All)
                foreach (var ctx in ctxs)
                    for (double t = 0; t <= 20.0001; t += 0.05)
                    {
                        Color c = e.Frame(t, ctx);
                        T.Eq(255, (int)c.A, e.Id + " opak (t=" + t + ")");
                    }
            T.Eq(255, (int)RgbEffects.Find("ates").Frame(1, null).A, "null ctx ile çalışır");
        }

        public static void TestSoftwareEffectsLookDifferent()
        {
            var ctx = Ctx(Color.Red, Color.Blue, 1, 70);
            var times = new[] { 0.3, 1.7, 2.9, 4.1, 6.6, 9.9, 13.3 };
            var sw = Software.ToList();
            var sig = sw.Select(e => string.Join(",", times.Select(t => e.Frame(t, ctx).ToArgb().ToString()).ToArray())).ToList();
            for (int i = 0; i < sw.Count; i++)
                for (int j = i + 1; j < sw.Count; j++)
                    T.True(sig[i] != sig[j], sw[i].Id + " ile " + sw[j].Id + " aynı görünüyor");
        }

        public static void TestAnimatedEffectsChange()
        {
            var ctx = Ctx(Color.Red, Color.Blue, 1, -1);
            foreach (var e in Software.Where(x => x.Id != "gece-lambasi" && x.Id != "sicaklik"))
            {
                var seen = new HashSet<int>();
                for (double t = 0; t < 10; t += 0.05) seen.Add(e.Frame(t, ctx).ToArgb());
                T.True(seen.Count >= 3, e.Id + " zamanla değişmeli");
            }
        }

        public static void TestSmoothEffectsHaveSmallSteps()
        {
            // Doğal/akıcı efektlerde 50 ms'lik kareler arası sıçrama küçük olmalı (flaş tipi efektler hariç).
            var ctx = Ctx(Color.Red, Color.Blue, 1, -1);
            foreach (var id in new[] { "yumusak-nefes", "gokkusagi-akisi", "iki-renk", "mum", "lav", "okyanus", "buz", "orman",
                                       "aurora", "gun-batimi", "synthwave", "pastel" })
            {
                var e = RgbEffects.Find(id);
                for (double t = 0; t < 20; t += 0.05)
                {
                    Color a = e.Frame(t, ctx), b = e.Frame(t + 0.05, ctx);
                    int d = Math.Max(Math.Abs(a.R - b.R), Math.Max(Math.Abs(a.G - b.G), Math.Abs(a.B - b.B)));
                    T.True(d <= 40, id + " t=" + t + " sıçrama " + d);
                }
            }
        }

        public static void TestTemperatureMap()
        {
            var e = RgbEffects.Find("sicaklik");
            Color cool = e.Frame(1, Ctx(Color.Red, Color.Red, 1, 40));
            Color hot = e.Frame(1, Ctx(Color.Red, Color.Red, 1, 95));
            Color hotter = e.Frame(1, Ctx(Color.Red, Color.Red, 1, 110));
            T.True(cool.B > 200 && cool.R < 60, "40 °C mavi, gelen " + cool);
            T.True(hot.R > 200 && hot.B < 60 && hot.G < 60, "95 °C kırmızı, gelen " + hot);
            T.Eq(hot.ToArgb(), hotter.ToArgb(), "95 üstü kırmızıda kalır");
            Color unknown = e.Frame(1, Ctx(Color.Red, Color.Red, 1, -1));
            T.True(unknown.R < 10 && unknown.B < 140, "bilinmeyen sıcaklık loş mavi");
        }

        public static void TestTufPackLayout()
        {
            // [cmd, mode, R, G, B, speed] — G-Helper TUFKeyboardRGB / Linux kbd_rgb_mode_store
            var p = TufAcpiLight.Pack(0, Color.FromArgb(255, 10, 20, 30), 1);
            T.True(p.SequenceEqual(new byte[] { 0xb4, 0x00, 10, 20, 30, 0xeb }), "statik normal: " + BitConverter.ToString(p));
            p = TufAcpiLight.Pack(1, Color.FromArgb(255, 255, 0, 128), 0);
            T.True(p.SequenceEqual(new byte[] { 0xb4, 0x01, 255, 0, 128, 0xe1 }), "nefes yavaş: " + BitConverter.ToString(p));
            p = TufAcpiLight.Pack(10, Color.Red, 2);
            T.True(p.SequenceEqual(new byte[] { 0xb4, 0x0a, 255, 0, 0, 0xf5 }), "flaş hızlı: " + BitConverter.ToString(p));
            p = TufAcpiLight.Pack(2, Color.Lime, 7, false);
            T.True(p.SequenceEqual(new byte[] { 0xb3, 0x02, 0, 255, 0, 0xeb }), "kaydetmeden, geçersiz hız normal: " + BitConverter.ToString(p));
            T.Eq((byte)10, TufAcpiLight.Pack(9, Color.Red, 1)[1], "mod 9 -> 10 (Linux)");
            T.Eq((byte)10, TufAcpiLight.Pack(12, Color.Red, 1)[1], "mod 12 -> 10 (Linux)");
            T.Eq((byte)11, TufAcpiLight.Pack(11, Color.Red, 1)[1], "mod 11 korunur");
            T.Eq(6, TufAcpiLight.Pack(3, Color.Red, 1).Length, "6 bayt");
        }

        public static void TestTufIdsAndDisconnected()
        {
            T.Eq(0x00100056u, TufAcpiLight.TufKb, "TUF_KB");
            T.Eq(0x0010005Au, TufAcpiLight.TufKb2, "TUF_KB2");
            using (var acpi = new AsusAcpi(@"\\.\FanaticOlmayanAygit"))
            {
                var l = new TufAcpiLight(acpi);
                T.True(!l.IsAvailable, "bağlı değilse kullanılamaz");
                T.True(!l.SetColor(Color.Red), "bağlı değilse SetColor false");
                T.True(!l.SetHardwareMode(1, Color.Red, 1), "bağlı değilse SetHardwareMode false");
                T.True(l.Tested, "TUF ACPI denenmiş");
                T.Eq("TUF (ACPI)", l.Name, "ad");
            }
            T.True(!new TufAcpiLight(null).IsAvailable, "null acpi kullanılamaz");
        }

        public static void TestAuraMessageLayout()
        {
            var m = AuraHidLight.Message(AuraModes.Breathe, Color.FromArgb(255, 1, 2, 3), Color.FromArgb(255, 4, 5, 6), 0xf5);
            T.True(m.SequenceEqual(new byte[] { 0x5d, 0xb3, 0x00, 0x01, 1, 2, 3, 0xf5, 0x00, 0x01, 4, 5, 6, 0, 0, 0, 0 }),
                   "nefes mesajı: " + BitConverter.ToString(m));
            m = AuraHidLight.Message(AuraModes.Static, Color.Black, Color.Black, 0xeb);
            T.Eq((byte)0xff, m[9], "siyah renk -> rastgele bayrağı 0xff");
            m = AuraHidLight.Message(AuraModes.Strobe, Color.Red, Color.Red, 0xe1);
            T.Eq((byte)0x00, m[9], "flaşta rastgele bayrağı 0");
            T.Eq((byte)0x0a, m[3], "mod baytı");
            T.True(AuraHidLight.MessageSet.SequenceEqual(new byte[] { 0x5d, 0xb5, 0, 0, 0 }), "MESSAGE_SET");
            T.True(AuraHidLight.MessageApply.SequenceEqual(new byte[] { 0x5d, 0xb4 }), "MESSAGE_APPLY");
            T.Eq((ushort)0x0B05, AuraHidLight.AsusVid, "ASUS VID");
            T.Eq(AuraHidLight.AuraPids.Length, AuraHidLight.AuraPids.Distinct().Count(), "PID'ler benzersiz");
        }

        public static void TestHardwareSpeedMapping()
        {
            T.Eq(0, RgbEngine.HardwareSpeed(0.25), "0.25 yavaş");
            T.Eq(1, RgbEngine.HardwareSpeed(1), "1 normal");
            T.Eq(2, RgbEngine.HardwareSpeed(3), "3 hızlı");
            T.Eq(1, RgbEngine.HardwareSpeed(double.NaN), "NaN normal");
            T.Eq((byte)0xe1, AuraModes.SpeedByte(0), "yavaş 0xe1");
            T.Eq((byte)0xeb, AuraModes.SpeedByte(1), "normal 0xeb");
            T.Eq((byte)0xf5, AuraModes.SpeedByte(2), "hızlı 0xf5");
        }

        public static void TestEngineDedupesIdenticalFrames()
        {
            var fake = new FakeLight();
            var constant = new RgbEffect("test-sabit", "Test", "Test", false,
                delegate(double t, RgbContext x) { return Color.FromArgb(255, 1, 2, 3); });
            using (var eng = new RgbEngine(fake, null))
            {
                eng.Start(constant, Color.Red, Color.Blue, 1);
                Thread.Sleep(400);   // ~8 kare
                eng.Stop();
                T.Eq(1, fake.Colorc, "aynı renk yalnızca bir kez gönderilir");
                T.Eq(1, eng.FramesSent, "FramesSent 1");
                T.Eq(0, fake.HardwareCalls, "donanım çağrısı yok");
            }
        }

        public static void TestEngineSendsChangingFramesAndStopsPromptly()
        {
            var fake = new FakeLight();
            var eng = new RgbEngine(fake, delegate { return 60; });
            eng.Start(RgbEffects.Find("gokkusagi-akisi"), Color.Red, Color.Blue, 3);
            Thread.Sleep(400);
            int before = fake.Colorc;
            T.True(before >= 3, "değişen kareler gönderilir, gelen " + before);
            T.True(before <= 12, "~20 fps sınırı, gelen " + before);
            var sw = Stopwatch.StartNew();
            eng.Stop();
            T.True(sw.ElapsedMilliseconds < 200, "Stop hızlı, süre " + sw.ElapsedMilliseconds + " ms");
            int after = fake.Colorc;
            Thread.Sleep(250);
            T.Eq(after, fake.Colorc, "Stop sonrası gönderim yok");
            T.True(eng.Current == null, "Stop sonrası Current null");
            eng.Stop();      // iki kez güvenli
            eng.Dispose();   // Dispose güvenli
        }

        public static void TestEngineHardwareEffectCallsOnce()
        {
            var fake = new FakeLight();
            using (var eng = new RgbEngine(fake, null))
            {
                eng.Start(RgbEffects.Find("nefes"), Color.Red, Color.Blue, 0.25);
                Thread.Sleep(200);
                T.Eq(1, fake.HardwareCalls, "SetHardwareMode bir kez");
                T.Eq(AuraModes.Breathe, fake.LastMode, "mod Nefes");
                T.Eq(0, fake.LastSpeed, "hız yavaş");
                T.Eq(0, fake.Colorc, "donanım efektinde kare yok");
                T.Eq("nefes", eng.Current.Id, "Current");
            }
        }

        public static void TestEngineReplacesEffect()
        {
            var fake = new FakeLight();
            using (var eng = new RgbEngine(fake, null))
            {
                eng.Start(RgbEffects.Find("gokkusagi-akisi"), Color.Red, Color.Blue, 3);
                Thread.Sleep(200);
                eng.Start(RgbEffects.Find("flas"), Color.Red, Color.Blue, 1);
                int c = fake.Colorc;
                Thread.Sleep(250);
                T.Eq(c, fake.Colorc, "eski yazılım efekti durdu");
                T.Eq(1, fake.HardwareCalls, "yeni donanım efekti gönderildi");
                // Donanımdan yazılıma dönünce ilk kare hemen gönderilir (dedupe sıfırlanır).
                var constant = new RgbEffect("test-sabit", "Test", "Test", false,
                    delegate(double t, RgbContext x) { lock (fake.Sync) { return fake.Colors.Count > 0 ? fake.Colors[fake.Colors.Count - 1] : Color.Red; } });
                eng.Start(constant, Color.Red, Color.Blue, 1);
                Thread.Sleep(150);
                T.Eq(c + 1, fake.Colorc, "yeni başlatmada ilk kare gönderilir");
            }
        }

        public static void TestEngineSurvivesDeviceErrors()
        {
            var fake = new FakeLight();
            fake.Throw = true;
            using (var eng = new RgbEngine(fake, delegate { throw new Exception("sensör"); }))
            {
                eng.Start(RgbEffects.Find("sicaklik"), Color.Red, Color.Blue, 1);
                Thread.Sleep(200);
                T.True(eng.Errors >= 1, "hatalar sayılır");
                eng.Start(RgbEffects.Find("sabit"), Color.Red, Color.Blue, 1);
                T.True(eng.Errors >= 2, "donanım hatası da sayılır");
                eng.Stop();
            }
            using (var eng = new RgbEngine(null, null))
            {
                eng.Start(RgbEffects.Find("ates"), Color.Red, Color.Blue, 1);
                eng.Start(null, Color.Red, Color.Blue, 1);
                eng.Stop();
            }
        }
    }
}
