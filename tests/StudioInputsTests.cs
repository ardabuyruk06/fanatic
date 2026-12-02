using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using Fanatic.Studio;
using T = Fanatic.Tests.TestRunner;

namespace Fanatic.Tests
{
    public static class StudioInputsTests
    {
        // --- Ekran ---

        static byte[] Fill(int n, Color c)
        {
            var b = new byte[n * 4];
            for (int i = 0; i < n; i++) { b[i * 4] = c.B; b[i * 4 + 1] = c.G; b[i * 4 + 2] = c.R; b[i * 4 + 3] = 255; }
            return b;
        }

        public static void TestDominantUniform()
        {
            var c = ScreenSampler.Dominant(Fill(32 * 18, Color.FromArgb(10, 120, 200)), 32, 18);
            T.Eq(Color.FromArgb(255, 10, 120, 200).ToArgb(), c.ToArgb(), "tek renk aynen");
            var g = ScreenSampler.Dominant(Fill(4, Color.FromArgb(90, 90, 90)), 2, 2);
            T.Eq(Color.FromArgb(255, 90, 90, 90).ToArgb(), g.ToArgb(), "tamamen gri -> gri");
        }

        public static void TestDominantPrefersSaturated()
        {
            // %75 gri, %25 kırmızı: ağırlıklı ortalama kırmızıya çekilmeli
            var b = Fill(16, Color.FromArgb(128, 128, 128));
            var red = Fill(4, Color.FromArgb(255, 0, 0));
            Array.Copy(red, 0, b, 0, red.Length);
            var c = ScreenSampler.Dominant(b, 4, 4);
            T.True(c.R > 230 && c.G < 30 && c.B < 30, "kırmızı baskın olmalı: " + c);
        }

        public static void TestBoost()
        {
            T.Eq(Color.FromArgb(255, 100, 100, 100).ToArgb(), ScreenSampler.Boost(Color.FromArgb(100, 100, 100), 1.35).ToArgb(), "gri değişmez");
            var c = ScreenSampler.Boost(Color.FromArgb(200, 100, 100), 1.35);   // s = 0.5 -> 0.675
            T.Eq(200, (int)c.R, "parlaklık (V) korunur");
            T.Eq(65, (int)c.G, "doygunluk artar (G)");
            T.Eq(65, (int)c.B, "doygunluk artar (B)");
            var full = ScreenSampler.Boost(Color.FromArgb(255, 0, 0), 1.35);
            T.Eq(Color.FromArgb(255, 255, 0, 0).ToArgb(), full.ToArgb(), "doygunluk 1'de sıkışır");
            var hue = ScreenSampler.Boost(Color.FromArgb(40, 160, 200), 1.35);
            T.True(hue.B >= hue.G && hue.G > hue.R, "ton korunur: " + hue);
        }

        public static void TestEma()
        {
            var a = Color.FromArgb(0, 0, 0);
            var b = Color.FromArgb(200, 100, 40);
            T.Eq(Color.FromArgb(255, 50, 25, 10).ToArgb(), ScreenSampler.Ema(a, b, 0.25).ToArgb(), "alpha 0.25");
            T.Eq(Color.FromArgb(255, 200, 100, 40).ToArgb(), ScreenSampler.Ema(a, b, 1).ToArgb(), "alpha 1 -> yeni");
            T.Eq(Color.FromArgb(255, 0, 0, 0).ToArgb(), ScreenSampler.Ema(a, b, 0).ToArgb(), "alpha 0 -> eski");
        }

        // --- Ses ---

        static double[] Sine(double freq, int fs, int n, double amp)
        {
            var s = new double[n];
            for (int i = 0; i < n; i++) s[i] = amp * Math.Sin(2 * Math.PI * freq * i / fs);
            return s;
        }

        public static void TestFftSinePeak()
        {
            const int n = 1024, fs = 48000;
            var re = Sine(50.0 * fs / n, fs, n, 1);   // tam 50. kutu: 2343.75 Hz
            var im = new double[n];
            Fft.Transform(re, im);
            int best = 0; double bestMag = -1;
            for (int k = 0; k <= n / 2; k++)
            {
                double m = re[k] * re[k] + im[k] * im[k];
                if (m > bestMag) { bestMag = m; best = k; }
            }
            T.Eq(50, best, "tepe kutusu");
            T.True(Math.Abs(Math.Sqrt(bestMag) - n / 2.0) < 1e-6, "genlik N/2: " + Math.Sqrt(bestMag));
        }

        public static void TestFftMatchesDft()
        {
            const int n = 16;
            var rnd = new Random(7);
            var x = Enumerable.Range(0, n).Select(i => rnd.NextDouble() - 0.5).ToArray();
            var re = (double[])x.Clone();
            var im = new double[n];
            Fft.Transform(re, im);
            for (int k = 0; k < n; k++)
            {
                double dr = 0, di = 0;
                for (int i = 0; i < n; i++) { dr += x[i] * Math.Cos(2 * Math.PI * k * i / n); di -= x[i] * Math.Sin(2 * Math.PI * k * i / n); }
                T.True(Math.Abs(dr - re[k]) < 1e-9 && Math.Abs(di - im[k]) < 1e-9, "DFT ile aynı, kutu " + k);
            }
        }

        public static void TestBandEnergies()
        {
            var bass = AudioLoopback.BandEnergies(Sine(60, 48000, 1024, 0.5), 48000);
            T.True(bass[0] > 5 * bass[1] && bass[0] > 5 * bass[2], "60 Hz -> bas baskın: " + string.Join(", ", bass));
            var mid = AudioLoopback.BandEnergies(Sine(800, 48000, 1024, 0.5), 48000);
            T.True(mid[1] > 5 * mid[0] && mid[1] > 5 * mid[2], "800 Hz -> orta baskın: " + string.Join(", ", mid));
            var tre = AudioLoopback.BandEnergies(Sine(4000, 44100, 1024, 0.5), 44100);
            T.True(tre[2] > 5 * tre[0] && tre[2] > 5 * tre[1], "4 kHz -> tiz baskın: " + string.Join(", ", tre));
            var zero = AudioLoopback.BandEnergies(new double[1024], 48000);
            T.True(zero.All(v => v == 0), "sessizlik -> sıfır");
        }

        public static void TestBandMeterSilenceAndRelease()
        {
            var m = new BandMeter();
            for (int i = 0; i < 100; i++) m.Feed(0, 1, 0.01);
            T.Eq(0.0, m.Level, "sessizlik 0");
            for (int i = 0; i < 20; i++) m.Feed(0.5, 1, 0.01);
            T.True(m.Level > 0.95, "hızlı yükselme: " + m.Level);
            m.Feed(0, 1, 0.01);
            T.True(m.Level > 0.85, "bir adımda düşmez (bırakma ~120 ms): " + m.Level);
            for (int i = 0; i < 100; i++) m.Feed(0, 1, 0.01);
            T.Eq(0.0, m.Level, "1 sn sessizlikte 0'a iner");
            var tiny = new BandMeter();
            for (int i = 0; i < 50; i++) tiny.Feed(0.001, 1, 0.01);
            T.True(tiny.Level < 0.15, "gürültü tabanı 1'e şişirilmez: " + tiny.Level);
        }

        public static void TestToMonoPcm16()
        {
            var buf = new byte[8];
            BitConverter.GetBytes((short)16384).CopyTo(buf, 0);   // L 0.5
            BitConverter.GetBytes((short)-16384).CopyTo(buf, 2);  // R -0.5
            BitConverter.GetBytes((short)32767).CopyTo(buf, 4);
            BitConverter.GetBytes((short)0).CopyTo(buf, 6);
            var dst = new double[2];
            AudioLoopback.ToMono(buf, 2, 2, false, 16, dst);
            T.True(Math.Abs(dst[0]) < 1e-9, "L+R ortalaması 0");
            T.True(Math.Abs(dst[1] - 0.5) < 1e-3, "ikinci kare ~0.5: " + dst[1]);
            var f = new byte[8];
            BitConverter.GetBytes(0.25f).CopyTo(f, 0);
            BitConverter.GetBytes(0.75f).CopyTo(f, 4);
            AudioLoopback.ToMono(f, 1, 2, true, 32, dst);
            T.True(Math.Abs(dst[0] - 0.5) < 1e-6, "float32 ortalama");
        }

        public static void TestAudioGainClamp()
        {
            using (var a = new AudioLoopback())
            {
                a.Gain = 10; T.Eq(4.0, a.Gain, "üst sınır 4");
                a.Gain = 0; T.Eq(0.2, a.Gain, "alt sınır 0.2");
                T.True(!a.Running && a.Bass == 0, "başlatılmadan çalışmaz");
            }
        }

        // --- ASUS olayları ---

        public static void TestAtkDispatch()
        {
            var atk = new AtkEvents();
            var codes = new List<int>();
            int next = 0, prev = 0;
            atk.Event += c => codes.Add(c);
            atk.AuraNext += () => next++;
            atk.AuraPrev += () => prev++;
            atk.Dispatch(0xB3); atk.Dispatch(0xB2); atk.Dispatch(0xC4);
            T.True(codes.SequenceEqual(new[] { 0xB3, 0xB2, 0xC4 }), "her kod Event'e");
            T.Eq(1, next, "B3 -> AuraNext");
            T.Eq(1, prev, "B2 -> AuraPrev");
            T.True(AtkEvents.DescribeKnownCodes().Length >= 2 && AtkEvents.DescribeKnownCodes()[0].StartsWith("0xB3"), "kod listesi");
        }

        // --- Profiller ---

        static ProfileStore SampleStore()
        {
            var s = new ProfileStore();
            s.Profiles.Add(new AppProfile { Exe = "Cyberpunk2077.exe", ModeId = "screen", Primary = -65536, Speed = 1.5 });
            s.Profiles.Add(new AppProfile { Exe = "spotify", ModeId = "audio" });
            s.Default = new AppProfile { ModeId = "static", Primary = -16776961 };
            return s;
        }

        public static void TestProfileMatch()
        {
            var s = SampleStore();
            T.Eq("screen", s.Match("cyberpunk2077").ModeId, "uzantısız, küçük harf");
            T.Eq("audio", s.Match("Spotify.EXE").ModeId, ".EXE soyulur");
            T.True(s.Match("notepad") == null, "eşleşme yok -> null");
            T.True(s.Match("") == null && s.Match(null) == null, "boş -> null");
        }

        static string TempPath()
        {
            return Path.Combine(Path.GetTempPath(), "fanatic-test", Path.GetRandomFileName(), "profiles.json");
        }

        public static void TestProfileRoundTrip()
        {
            var path = TempPath();
            SampleStore().Save(path);
            SampleStore().Save(path);   // var olan dosyanın üstüne (File.Replace yolu)
            var s = ProfileStore.Load(path);
            T.Eq(2, s.Profiles.Count, "profil sayısı");
            T.Eq("Cyberpunk2077.exe", s.Profiles[0].Exe, "exe");
            T.Eq(-65536, s.Profiles[0].Primary, "renk");
            T.Eq(1.5, s.Profiles[0].Speed, "hız");
            T.Eq(1.0, s.Profiles[1].Brightness, "varsayılan parlaklık");
            T.Eq("static", s.Default.ModeId, "Default");
            T.True(!File.Exists(path + ".tmp"), "geçici dosya kalmaz");
        }

        public static void TestProfileCorruptOrMissing()
        {
            var path = TempPath();
            T.Eq(0, ProfileStore.Load(path).Profiles.Count, "dosya yok -> boş");
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            File.WriteAllText(path, "{ bozuk json");
            var s = ProfileStore.Load(path);
            T.True(s.Profiles != null && s.Profiles.Count == 0 && s.Default == null, "bozuk -> boş depo");
            File.WriteAllText(path, "{\"Profiles\":[null,{\"Exe\":\"\"},{\"Exe\":\"a\",\"Speed\":99,\"Brightness\":-2}]}");
            s = ProfileStore.Load(path);
            T.Eq(1, s.Profiles.Count, "boş/null girdiler atılır");
            T.Eq(1.0, s.Profiles[0].Speed, "geçersiz hız -> 1");
            T.Eq(0.0, s.Profiles[0].Brightness, "parlaklık 0..1");
        }

        public static void TestWatcherSwitchAndDefault()
        {
            var s = SampleStore();
            string fg = "explorer";
            var applied = new List<string>();
            var w = new ProfileWatcher(s, () => fg);
            w.Apply += p => applied.Add(p.ModeId);
            w.Tick();
            T.Eq(0, applied.Count, "profilsiz uygulama -> bir şey yok");
            fg = "Cyberpunk2077"; w.Tick();
            T.True(applied.SequenceEqual(new[] { "screen" }), "oyuna geçince profili uygular");
            w.Tick();
            T.Eq(1, applied.Count, "aynı exe tekrar uygulanmaz");
            fg = ""; w.Tick();
            T.Eq(1, applied.Count, "okunamayan ön plan değişiklik sayılmaz");
            fg = "spotify"; w.Tick();
            T.Eq("audio", applied.Last(), "profilden profile");
            fg = "notepad"; w.Tick();
            T.Eq("static", applied.Last(), "profilli uygulamadan çıkınca Default");
            fg = "explorer"; w.Tick();
            T.Eq(3, applied.Count, "profilsizden profilsize -> bir şey yok");
        }

        public static void TestWatcherManualOverride()
        {
            var s = SampleStore();
            string fg = "Cyberpunk2077";
            var applied = new List<string>();
            var w = new ProfileWatcher(s, () => fg);
            w.Apply += p => applied.Add(p.ModeId);
            w.Tick();
            T.Eq(1, applied.Count, "ilk tick profili uygular");
            w.ManualOverride();
            for (int i = 0; i < 3; i++) w.Tick();
            T.Eq(1, applied.Count, "elle değişiklik: aynı exe'de uygulanmaz");
            T.True(w.Overridden, "geçersiz kılma sürüyor");
            fg = "notepad"; w.Tick();
            T.Eq("static", applied.Last(), "exe değişince yeniden uygular");
            T.True(!w.Overridden, "geçersiz kılma temizlendi");
        }

        public static void TestWatcherNoDefault()
        {
            var s = SampleStore();
            s.Default = null;
            string fg = "spotify";
            int n = 0;
            var w = new ProfileWatcher(s, () => fg);
            w.Apply += p => n++;
            w.Tick();
            fg = "notepad"; w.Tick();
            T.Eq(1, n, "Default yoksa çıkışta Apply yok");
        }
    }
}
