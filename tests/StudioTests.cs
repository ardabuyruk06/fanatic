using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Linq;
using System.Threading;
using Fanatic.Studio;
using T = Fanatic.Tests.TestRunner;

namespace Fanatic.Tests
{
    public static class StudioTests
    {
        // Donanıma hiçbir şey yazılmaz: stüdyo testleri yalnızca sahte ışıkla (acpi = null) çalışır.
        class FakeLight : IKeyboardLight
        {
            readonly object sync = new object();
            int calls;
            public volatile bool Fail;

            public string Name { get { return "Sahte"; } }
            public bool IsAvailable { get { return true; } }
            public bool Tested { get { return true; } }

            public bool SetColor(Color c)
            {
                lock (sync) calls++;
                if (Fail) throw new InvalidOperationException("aygıt hatası");
                return true;
            }

            public bool SetHardwareMode(int mode, Color c, int speed) { return true; }
            public int Calls { get { lock (sync) return calls; } }
        }

        static int Lum(Color c) { return c.R + c.G + c.B; }

        static StudioParams P(string mode)
        {
            var p = new StudioParams();
            p.ModeId = mode;
            return p;
        }

        static LightStudio Studio(FakeLight fake, StudioParams p)
        {
            var s = new LightStudio(null, delegate { return new StudioInputs(); }, delegate { return fake; });
            s.Params = p;
            return s;
        }

        public static void TestTwentyModesUniqueIds()
        {
            T.Eq(28, StudioModes.All.Count, "28 mod");
            T.Eq(28, StudioModes.All.Select(m => m.Id).Distinct().Count(), "id'ler benzersiz");
            T.Eq(28, StudioModes.All.Select(m => m.Name).Distinct().Count(), "adlar benzersiz");
            foreach (var id in new[] { "spectrum", "breathing", "static", "heartbeat", "wave", "sine", "vortex", "bloom", "reactive", "trail",
                                       "ripple", "laser", "cross", "marquee", "meteor", "twinkle", "stream", "gaming", "ambilight", "audio" })
                T.True(StudioModes.Find(id) != null, "mod var: " + id);
            T.True(StudioModes.Find(null) == null && StudioModes.Find("yok") == null, "bilinmeyen null");
            var reactive = StudioModes.All.Where(m => m.Reactive).Select(m => m.Id).OrderBy(x => x).ToArray();
            T.Eq("colbeam,cross,gaming,heatmap,laser,perkey,reactive,ripple,rowstrike,shockwave,trail,xburst", string.Join(",", reactive), "tepki modları");
            T.True(StudioModes.All.Where(m => m.Reactive && !GridModes.IsGrid(m.Id)).All(m => m is IReactiveLayer), "tepki modları katman olabilir");
            T.True(StudioModes.Find("ambilight").NeedsScreen && StudioModes.Find("audio").NeedsAudio, "ekran/ses bayrakları");
            T.Eq(1, StudioModes.All.Count(m => m.NeedsScreen), "yalnız ambilight ekran ister");
            T.Eq(1, StudioModes.All.Count(m => m.NeedsAudio), "yalnız ses ses ister");
        }

        public static void TestModeNamesTranslated()
        {
            var missing = StudioModes.All.Where(m => !L.Has(m.Name)).Select(m => m.Name).ToList();
            T.True(missing.Count == 0, "çevirisi olmayan mod adı: " + string.Join(" | ", missing));
        }

        public static void TestAllModesOpaque()
        {
            var empty = new StudioInputs();
            var paramSets = new[] { new StudioParams(), P(null) };
            var odd = new StudioParams();
            odd.Primary = Color.FromArgb(0, 10, 20, 30); odd.Secondary = Color.Empty; odd.Speed = double.NaN;
            odd.Brightness = double.NaN; odd.Envelope = null; odd.Blend = double.NaN;
            foreach (var m in StudioModes.All)
                for (double t = 0; t <= 20.0001; t += 0.05)
                {
                    T.Eq(255, (int)m.Frame(t, empty, new StudioParams()).A, m.Id + " opak (t=" + t + ")");
                    T.Eq(255, (int)m.Frame(t, null, null).A, m.Id + " null girdi opak");
                    T.Eq(255, (int)m.Frame(t, empty, odd).A, m.Id + " bozuk parametre opak");
                    var p = P(m.Id); p.ReactiveLayerId = "ripple";
                    T.Eq(255, (int)StudioCore.Compose(t, empty, p).A, m.Id + " katmanlı opak");
                }
            T.Eq(255, (int)StudioCore.Compose(1, null, null).A, "Compose null");
        }

        public static void TestStaticIsPrimary()
        {
            var p = P("static");
            p.Primary = Color.FromArgb(255, 12, 34, 56);
            for (double t = 0; t < 5; t += 0.37)
                T.Eq(p.Primary.ToArgb(), StudioCore.Compose(t, new StudioInputs(), p).ToArgb(), "sabit = ana renk");
            p.Brightness = 0.5;
            T.Eq(Color.FromArgb(255, 6, 17, 28).ToArgb(), StudioCore.Compose(1, new StudioInputs(), p).ToArgb(), "parlaklık en son");
        }

        public static void TestReactiveBrighterAfterPress()
        {
            foreach (var id in new[] { "reactive", "ripple", "laser", "gaming" })
            {
                var m = StudioModes.Find(id);
                var p = new StudioParams();
                var inp = new StudioInputs();
                inp.LastPress = 10;
                int soon = Lum(m.Frame(10.03, inp, p)), later = Lum(m.Frame(12.0, inp, p));
                T.True(soon > later, id + ": basıştan hemen sonra daha parlak (" + soon + " / " + later + ")");
            }
            // Kontrast: basışta renk değişir, sonra ana renge döner.
            var cross = StudioModes.Find("cross");
            var i2 = new StudioInputs(); i2.LastPress = 5;
            var pp = new StudioParams();
            T.True(cross.Frame(5.01, i2, pp).ToArgb() != pp.Primary.ToArgb(), "kontrast basışta değişir");
            T.Eq(pp.Primary.ToArgb(), cross.Frame(7, i2, pp).ToArgb(), "kontrast geri döner");
            // Yazma izi: hızlı yazma daha parlak.
            var trail = StudioModes.Find("trail");
            var slow = new StudioInputs(); var fast = new StudioInputs(); fast.TypingRate = 7;
            T.True(Lum(trail.Frame(1, fast, pp)) > Lum(trail.Frame(1, slow, pp)), "hızlı yazma daha parlak");
        }

        public static void TestRippleEcho()
        {
            var m = StudioModes.Find("ripple");
            var p = new StudioParams();
            var inp = new StudioInputs(); inp.LastPress = 3;
            int before = Lum(m.Frame(3.145, inp, p)), echo = Lum(m.Frame(3.16, inp, p)), first = Lum(m.Frame(3.0, inp, p));
            T.True(echo > before + 40, "150 ms'de ikinci tepe (" + before + " -> " + echo + ")");
            T.True(first > echo, "yankı ilk parlamadan zayıf");
        }

        public static void TestAdsr()
        {
            var a = new Adsr();   // 0.02 / 0.25 / 0.35 / 0.6
            T.Eq(0.0, a.Level(1, double.NegativeInfinity, double.NegativeInfinity, false), "basış yok 0");
            double a1 = a.Level(10.005, 10, double.NegativeInfinity, true), a2 = a.Level(10.015, 10, double.NegativeInfinity, true);
            T.True(a1 > 0 && a2 > a1, "attack yükselir");
            T.True(Math.Abs(a.Level(10.02, 10, double.NegativeInfinity, true) - 1) < 1e-9, "attack sonunda 1");
            double d = a.Level(10.15, 10, double.NegativeInfinity, true);
            T.True(d < 1 && d > 0.35, "decay iner");
            T.True(Math.Abs(a.Level(11, 10, double.NegativeInfinity, true) - 0.35) < 1e-9, "sustain düzlüğü");
            T.True(Math.Abs(a.Level(15, 10, double.NegativeInfinity, true) - 0.35) < 1e-9, "basılıyken sustain kalır");
            // Bırakma 12'de: 0.35'ten 0.6 sn'de 0'a.
            double r1 = a.Level(12.1, 10, 12, false), r2 = a.Level(12.4, 10, 12, false);
            T.True(r1 < 0.35 && r2 < r1 && r2 > 0, "release iner");
            T.Eq(0.0, a.Level(12.7, 10, 12, false), "release sonunda 0");
            // Attack ortasında bırakma: o anki seviyeden iner.
            double mid = a.Level(10.01, 10, 10.01, false);
            T.True(Math.Abs(mid - 0.5) < 1e-6, "erken bırakma seviyesi");
            T.True(a.Level(10.31, 10, 10.01, false) < 0.5 * 0.5 + 1e-6, "erken bırakmadan iner");
            // Bırakma olayı yok (yalnız basış): dokunuş, A+D sonrası söner.
            T.True(a.Level(10.1, 10, double.NegativeInfinity, false) > 0.35, "dokunuş başlar");
            T.Eq(0.0, a.Level(11.0, 10, double.NegativeInfinity, false), "dokunuş söner");
            var c = a.Curve(100);
            T.Eq(100, c.Length, "eğri uzunluğu");
            T.Eq(0.0, c[0], "eğri 0'dan başlar");
            T.True(Math.Abs(c.Max() - 1) < 0.05, "eğri tepe 1");
            T.True(c.Count(x => Math.Abs(x - 0.35) < 1e-9) >= 5, "sustain düzlüğü çizilir");
            T.True(c[99] < 1e-9, "eğri 0'da biter");
        }

        public static void TestNextCycles()
        {
            var ids = StudioModes.All.Select(m => m.Id).ToList();
            string cur = ids[0];
            for (int i = 1; i < ids.Count; i++)
            {
                cur = StudioModes.Next(cur).Id;
                T.Eq(ids[i], cur, "sıradaki");
            }
            T.Eq(ids[0], StudioModes.Next(cur).Id, "sonda başa döner");
            T.Eq(ids[0], StudioModes.Next(null).Id, "null -> ilk");
            T.Eq(ids[0], StudioModes.Next("yok").Id, "bilinmeyen -> ilk");
        }

        public static void TestBlend()
        {
            var inp = new StudioInputs(); inp.LastPress = 10; inp.KeyHeld = true;
            var p = P("static");
            p.Primary = Color.FromArgb(255, 40, 20, 10);
            p.ReactiveLayerId = "reactive";
            p.Blend = 0;
            T.Eq(p.Primary.ToArgb(), StudioCore.Compose(10.03, inp, p).ToArgb(), "blend 0 yalnız temel");
            p.Blend = 1;
            int b0 = Lum(p.Primary), b1 = Lum(StudioCore.Compose(10.03, inp, p));
            T.True(b1 > b0, "blend 1 + güçlü tepki daha parlak (" + b0 + " -> " + b1 + ")");
            var idle = new StudioInputs();
            T.Eq(p.Primary.ToArgb(), StudioCore.Compose(10.03, idle, p).ToArgb(), "basış yokken katman etkisiz");
            p.ReactiveLayerId = "spectrum";   // tepki modu değil -> yok sayılır
            T.Eq(p.Primary.ToArgb(), StudioCore.Compose(10.03, inp, p).ToArgb(), "tepki olmayan katman yok sayılır");
            T.Eq(Color.FromArgb(255, 255, 255, 255).ToArgb(), StudioCore.ScreenAdd(Color.White, Color.Black).ToArgb(), "screen beyaz");
            T.Eq(Color.FromArgb(255, 10, 20, 30).ToArgb(), StudioCore.ScreenAdd(Color.FromArgb(255, 10, 20, 30), Color.Black).ToArgb(), "screen siyah etkisiz");
        }

        public static void TestParamsCloneDeep()
        {
            var p = new StudioParams();
            var q = p.Clone();
            q.Envelope.Attack = 1; q.Speed = 2;
            T.Eq(0.02, p.Envelope.Attack, "zarf derin kopyalanır");
            T.Eq(1.0, p.Speed, "hız kopyalanır");
        }

        public static void TestTufWriteAndAwakePacket()
        {
            var c = Color.FromArgb(255, 1, 2, 3);
            T.Eq((byte)0xb4, TufAcpiLight.Pack(0, c, 1, TufWrite.Persist)[0], "Persist 0xB4");
            T.Eq((byte)0xb3, TufAcpiLight.Pack(0, c, 1, TufWrite.Fast)[0], "Fast 0xB3");
            T.Eq(TufWrite.Persist, TufAcpiLight.DefaultWrite, "varsayılan Persist");
            T.Eq(TufWrite.Persist, new TufAcpiLight(null).Write, "örnek varsayılanı Persist");
            T.Eq(0x00100057u, TufAcpiLight.TufKbState, "TUF_KB_STATE");
            var a = TufAcpiLight.AwakePacket(true);
            T.True(a.SequenceEqual(new byte[] { 0xBD, 0x01, 0xAA, 0x00 }), "uyanık paketi: " + BitConverter.ToString(a));
            T.True(TufAcpiLight.AwakePacket(false).SequenceEqual(new byte[] { 0xBD, 0x00, 0xAA, 0x00 }), "kaydetmeden");
            using (var acpi = new AsusAcpi(@"\\.\FanaticOlmayanAygit"))
                T.True(!new TufAcpiLight(acpi).EnsureAwake(), "bağlı değilse EnsureAwake false");
        }

        public static void TestStatusEvaluate()
        {
            T.Eq(StudioStatus.NotAdmin, StudioCore.Evaluate(false, false, false, false, false, false), "aygıt yok, ACPI yok, yönetici değil");
            T.Eq(StudioStatus.NoDevice, StudioCore.Evaluate(false, false, false, true, false, false), "yönetici ama aygıt yok");
            T.Eq(StudioStatus.NoDevice, StudioCore.Evaluate(false, false, true, false, false, false), "ACPI var, ışık yok");
            T.Eq(StudioStatus.Ok, StudioCore.Evaluate(true, false, true, false, true, false), "ACPI yolu Dinamik Aydınlatmadan etkilenmez");
            T.Eq(StudioStatus.DynamicLightingLock, StudioCore.Evaluate(true, true, false, false, true, false), "Aura HID + Dinamik Aydınlatma");
            T.Eq(StudioStatus.Reconnecting, StudioCore.Evaluate(true, false, true, true, false, true), "yeniden bağlanıyor");
        }

        public static void TestLoopStaticWritesOnce()
        {
            var fake = new FakeLight();
            using (var s = Studio(fake, P("static")))
            {
                T.Eq(StudioStatus.Ok, s.Status, "durum Ok");
                T.Eq("Sahte", s.BackendName, "arka uç adı");
                s.Start();
                Thread.Sleep(300);
                s.Stop();
                T.Eq(1, fake.Calls, "sabit mod bir kez yazılır");
                T.Eq(1, s.Writes, "Writes 1");
                T.True(s.FramesSent >= 5, "kareler hesaplanır, gelen " + s.FramesSent);
                T.Eq(new StudioParams().Primary.ToArgb(), s.LastSent.ToArgb(), "LastSent");
            }
        }

        public static void TestLoopRateLimitAndStop()
        {
            var fake = new FakeLight();
            var p = P("spectrum"); p.Speed = 3;
            var s = Studio(fake, p);
            s.Start();
            Thread.Sleep(100);
            int start = fake.Calls;
            Thread.Sleep(1000);
            int perSecond = fake.Calls - start;
            T.True(perSecond >= 10 && perSecond <= 27, "~25 kare/sn sınırı, gelen " + perSecond);
            var sw = Stopwatch.StartNew();
            s.Stop();
            T.True(sw.ElapsedMilliseconds < 200, "Stop hızlı, süre " + sw.ElapsedMilliseconds + " ms");
            int after = fake.Calls;
            Thread.Sleep(150);
            T.Eq(after, fake.Calls, "Stop sonrası yazma yok");
            s.Stop();
            s.Dispose();
        }

        public static void TestLoopReconnects()
        {
            var fake = new FakeLight();
            fake.Fail = true;
            var seen = new List<StudioStatus>();
            var p = P("spectrum"); p.Speed = 3;
            using (var s = Studio(fake, p))
            {
                s.RetryMs = 150;
                s.StatusChanged += delegate (StudioStatus st) { lock (seen) seen.Add(st); };
                s.Start();
                Thread.Sleep(400);
                T.Eq(StudioStatus.Reconnecting, s.Status, "art arda hatalarda Reconnecting");
                int calls = fake.Calls;
                Thread.Sleep(200);
                T.True(fake.Calls - calls <= 3, "yeniden bağlanırken her karede yazılmaz");
                fake.Fail = false;
                Thread.Sleep(400);
                T.Eq(StudioStatus.Ok, s.Status, "kendiliğinden Ok'a döner");
                s.Stop();
            }
            lock (seen) T.True(seen.Contains(StudioStatus.Reconnecting) && seen.Last() == StudioStatus.Ok, "StatusChanged: " + string.Join(",", seen));
        }

        public static void TestNoDeviceStatus()
        {
            using (var s = new LightStudio(null, null, delegate { return null; }))
            {
                T.True(s.Status == StudioStatus.NoDevice || s.Status == StudioStatus.NotAdmin, "aygıt yok: " + s.Status);
                T.Eq("", s.BackendName, "arka uç yok");
                s.Start();   // iş parçacığı açılmaz, hata yok
                T.Eq(255, (int)s.ComputeFrame(1).A, "önizleme yine çalışır");
                s.WriteMode = TufWrite.Fast;
                T.Eq(TufWrite.Fast, s.WriteMode, "WriteMode saklanır");
                s.Stop();
            }
        }
    }
}
