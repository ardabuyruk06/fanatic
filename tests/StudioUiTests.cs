using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using Fanatic.Studio;
using T = Fanatic.Tests.TestRunner;

namespace Fanatic.Tests
{
    // Işık Stüdyosu arayüzünün saf mantığı (Studio/StudioUi.cs) ve tuş bırakma takibi. Donanıma dokunmaz.
    public static class StudioUiTests
    {
        static string TempFile()
        {
            return Path.Combine(Path.GetTempPath(), "fanatic-test", Path.GetRandomFileName(), "ayarlar.json");
        }

        static bool Near(double a, double b) { return Math.Abs(a - b) < 1e-6; }

        public static void TestPersistRoundTrip()
        {
            var p = new StudioParams();
            p.ModeId = "ripple";
            p.Primary = Color.FromArgb(255, 10, 20, 30);
            p.Secondary = Color.FromArgb(255, 200, 100, 50);
            p.Speed = 1.7; p.Brightness = 0.4; p.ReactiveLayerId = "laser"; p.Blend = 0.25; p.AudioGain = 2.5;
            p.Envelope = new Adsr { Attack = 0.1, Decay = 0.5, Sustain = 0.6, Release = 1.5 };
            var s = new Settings();
            StudioPersist.Store(s, p);
            var path = TempFile();
            s.Save(path);
            var q = StudioPersist.ToParams(Settings.Load(path));
            T.Eq("ripple", q.ModeId, "mod");
            T.Eq(p.Primary.ToArgb(), q.Primary.ToArgb(), "ana renk");
            T.Eq(p.Secondary.ToArgb(), q.Secondary.ToArgb(), "ikinci renk");
            T.True(Near(1.7, q.Speed) && Near(0.4, q.Brightness) && Near(0.25, q.Blend) && Near(2.5, q.AudioGain), "sayılar");
            T.Eq("laser", q.ReactiveLayerId, "katman");
            T.True(Near(0.1, q.Envelope.Attack) && Near(0.5, q.Envelope.Decay) && Near(0.6, q.Envelope.Sustain) && Near(1.5, q.Envelope.Release), "zarf");
        }

        public static void TestDefaultsWhenMissing()
        {
            var s = Settings.Load(TempFile());
            var p = StudioPersist.ToParams(s);
            var d = new StudioParams();
            T.Eq(d.ModeId, p.ModeId, "varsayılan mod");
            T.Eq(d.Primary.ToArgb(), p.Primary.ToArgb(), "varsayılan renk");
            T.Eq(null, s.StudioWrite, "yazma kipi seçilmedi (DefaultWrite geçerli)");
            T.True(!s.StudioAltKeys, "alternatif kısayol varsayılan kapalı");
            T.True(s.StudioBorderGlow && s.StudioAutoProfiles && !s.StudioMiniBar, "anahtar varsayılanları");
        }

        public static void TestValidateClampsAndResets()
        {
            var s = new Settings
            {
                StudioMode = "yok-boyle-mod", StudioLayer = "spectrum", StudioVibe = "bilinmeyen", StudioWrite = "turbo",
                StudioSpeed = 9, StudioBrightness = -1, StudioBlend = double.NaN, StudioAttack = 5, StudioDecay = -2,
                StudioSustain = 3, StudioRelease = double.PositiveInfinity, StudioGain = 0,
            };
            StudioPersist.Validate(s);
            T.Eq(null, s.StudioMode, "bilinmeyen mod");
            T.Eq(null, s.StudioLayer, "tepki olmayan katman");
            T.Eq(null, s.StudioVibe, "bilinmeyen atmosfer");
            T.Eq(null, s.StudioWrite, "bilinmeyen yazma kipi");
            T.Eq(3.0, s.StudioSpeed, "hız üst sınır");
            T.Eq(0.0, s.StudioBrightness, "parlaklık alt sınır");
            T.Eq(0.6, s.StudioBlend, "NaN -> varsayılan");
            T.Eq(AdsrEdit.MaxAttack, s.StudioAttack, "atak üst sınır");
            T.Eq(0.0, s.StudioDecay, "sönüş alt sınır");
            T.Eq(1.0, s.StudioSustain, "sürdürme üst sınır");
            T.Eq(0.6, s.StudioRelease, "sonsuz -> varsayılan");
            T.Eq(0.2, s.StudioGain, "kazanç alt sınır");
        }

        public static void TestStoreNeverWritesNaN()
        {
            var p = new StudioParams { Speed = double.NaN, Brightness = double.PositiveInfinity, Blend = double.NaN, AudioGain = double.NaN, ModeId = "yok" };
            p.Envelope = new Adsr { Attack = double.NaN, Decay = double.NaN, Sustain = double.NaN, Release = double.NaN };
            var s = new Settings();
            StudioPersist.Store(s, p);
            var all = new[] { s.StudioSpeed, s.StudioBrightness, s.StudioBlend, s.StudioGain, s.StudioAttack, s.StudioDecay, s.StudioSustain, s.StudioRelease };
            T.True(all.All(v => !double.IsNaN(v) && !double.IsInfinity(v)), "NaN/sonsuz yazılmadı");
            T.Eq(null, s.StudioMode, "bilinmeyen mod kaydedilmez");
            var path = TempFile();
            s.Save(path);
            T.Eq(1, Settings.Load(path).Mode, "dosya okunabilir kaldı");
        }

        // Eski ışık sekmesinin alanları dosyada dursa da ayarlar (fan eğrisi dahil) sıfırlanmaz.
        public static void TestOldLightFieldsStillLoad()
        {
            var path = TempFile();
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            File.WriteAllText(path, "{\"Mode\":2,\"RgbEffect\":\"gokkusagi-akisi\",\"RgbPrimary\":-1,\"RgbSpeed\":1.5,\"Language\":\"tr\"}");
            var s = Settings.Load(path);
            T.Eq(2, s.Mode, "mod korundu");
            T.Eq("tr", s.Language, "dil korundu");
            T.Eq(null, s.StudioMode, "stüdyo varsayılanı");
            T.Eq(1.0, s.StudioSpeed, "stüdyo hızı varsayılan");
        }

        public static void TestWriteModeNames()
        {
            T.Eq(null, StudioPersist.ParseWrite(null), "null = seçilmedi");
            T.Eq(null, StudioPersist.ParseWrite("x"), "geçersiz = seçilmedi");
            T.True(StudioPersist.ParseWrite("fast") == TufWrite.Fast, "fast");
            T.True(StudioPersist.ParseWrite("persist") == TufWrite.Persist, "persist");
            T.Eq("fast", StudioPersist.WriteName(TufWrite.Fast), "ad fast");
            T.Eq("persist", StudioPersist.WriteName(TufWrite.Persist), "ad persist");
        }

        static void Needs(string mode, string layer, double blend, out bool hook, out bool screen, out bool audio)
        {
            StudioLifecycle.Needs(new StudioParams { ModeId = mode, ReactiveLayerId = layer, Blend = blend }, out hook, out screen, out audio);
        }

        public static void TestLifecycleNeeds()
        {
            bool h, s, a;
            Needs("spectrum", null, 0.6, out h, out s, out a);
            T.True(!h && !s && !a, "spektrum: hiçbir girdi yok (kanca kapalı)");
            Needs("reactive", null, 0, out h, out s, out a);
            T.True(h && !s && !a, "tepki modu: kanca");
            Needs("spectrum", "ripple", 0.5, out h, out s, out a);
            T.True(h, "tepki katmanı + karışım > 0: kanca");
            Needs("spectrum", "ripple", 0, out h, out s, out a);
            T.True(!h, "karışım 0: kanca yok");
            Needs("spectrum", "ripple", double.NaN, out h, out s, out a);
            T.True(!h, "karışım NaN: kanca yok");
            Needs("spectrum", "vortex", 1, out h, out s, out a);
            T.True(!h, "tepki olmayan katman: kanca yok");
            Needs("ambilight", null, 0, out h, out s, out a);
            T.True(!h && s && !a, "ambilight: ekran");
            Needs("audio", null, 0, out h, out s, out a);
            T.True(!h && !s && a, "ses: ses");
        }

        public static void TestPrevMode()
        {
            var all = StudioModes.All;
            T.Eq(all[all.Count - 1].Id, StudioNav.Prev(all[0].Id).Id, "baştan sona döner");
            T.Eq(all[all.Count - 1].Id, StudioNav.Prev(null).Id, "null -> son");
            foreach (var m in all) T.Eq(m.Id, StudioNav.Prev(StudioModes.Next(m.Id).Id).Id, "önceki(sonraki(x)) = x: " + m.Id);
            T.True(StudioNav.Layers().Count >= 6 && StudioNav.Layers().All(m => m is IReactiveLayer), "katman listesi");
        }

        public static void TestVibes()
        {
            T.Eq(5, Vibes.All.Count, "5 atmosfer");
            T.Eq(5, Vibes.All.Select(v => v.Id).Distinct().Count(), "benzersiz kimlik");
            foreach (var v in Vibes.All)
            {
                T.True(StudioModes.Find(v.ModeId) != null, "mod var: " + v.Id);
                T.True(v.LayerId == null || StudioModes.Find(v.LayerId) is IReactiveLayer, "katman tepki modu: " + v.Id);
                T.True(L.Has(v.Name), "çevirisi var: " + v.Name);
                T.True(v.Brightness >= 0 && v.Brightness <= 1 && v.Speed >= 0.25 && v.Speed <= 3, "aralıklar: " + v.Id);
            }
            var cur = new StudioParams { AudioGain = 2.2 };
            cur.Envelope.Release = 1.1;
            var nl = Vibes.Find("northern-lights");
            var p = nl.ApplyTo(cur);
            T.Eq("stream", p.ModeId, "kuzey ışıkları iki rengi kullanan modda");
            T.Eq(nl.Secondary.ToArgb(), p.Secondary.ToArgb(), "ikinci renk");
            T.True(Near(2.2, p.AudioGain) && Near(1.1, p.Envelope.Release), "kazanç ve zarf korunur");
            T.True(cur.ModeId == "spectrum", "girdi değişmez");
            T.Eq(Vibes.DefaultAccent.ToArgb(), Vibes.AccentFor(null).ToArgb(), "seçim yok -> varsayılan vurgu");
        }

        public static void TestModeNamesTranslated()
        {
            var missing = StudioModes.All.Select(m => m.Name).Where(n => !L.Has(n)).ToList();
            T.True(missing.Count == 0, "çevirisi olmayan mod adı: " + string.Join(" | ", missing));
        }

        public static void TestVisualKind()
        {
            T.True(StudioVisual.Kind("audio") == VisualKind.Ring, "ses -> halka");
            T.True(StudioVisual.Kind("breathing") == VisualKind.Flame, "nefes -> alev");
            T.True(StudioVisual.Kind("static") == VisualKind.Flame, "sabit -> alev");
            T.True(StudioVisual.Kind("spectrum") == VisualKind.Ball, "spektrum -> top");
            T.True(StudioVisual.Kind("reactive") == VisualKind.Ball, "tepki -> top");
            T.True(StudioVisual.Kind(null) == VisualKind.Ball, "bilinmeyen -> ilk mod");
        }

        public static void TestAdsrEditAxis()
        {
            foreach (double t in new[] { 0.0, 0.02, 0.3, 1.0, 4.6 })
                T.True(Math.Abs(AdsrEdit.XToTime(AdsrEdit.TimeToX(t, 300), 300) - t) < 1e-9, "eksen gidiş-dönüş: " + t);
            T.Eq(300.0, AdsrEdit.TimeToX(99, 300), "eksen sağda kırpılır");
            T.Eq(0.0, AdsrEdit.XToTime(-5, 300), "eksen solda kırpılır");
        }

        public static void TestAdsrEditDrag()
        {
            var e = Adsr.Default();
            var a = AdsrEdit.Drag(e, 0, 0.2, 0.3);
            T.True(Near(0.2, a.Attack) && Near(e.Decay, a.Decay) && Near(e.Sustain, a.Sustain), "atak tutamağı yalnızca atağı değiştirir");
            T.True(Near(0.02, e.Attack), "girdi değişmez");
            T.Eq(AdsrEdit.MaxAttack, AdsrEdit.Drag(e, 0, 9, 0).Attack, "atak kırpılır");

            var d = AdsrEdit.Drag(e, 1, 0.52, 0.8);
            T.True(Near(0.5, d.Decay) && Near(0.8, d.Sustain), "sönüş = t - atak, sürdürme = seviye");
            var d0 = AdsrEdit.Drag(e, 1, 0, 2);
            T.True(Near(0, d0.Decay) && Near(1, d0.Sustain), "sönüş ve sürdürme kırpılır");

            foreach (double target in new[] { 0.6, 1.2, 2.5 })
            {
                var r = AdsrEdit.Drag(e, 2, target, 0);
                double t, level;
                AdsrEdit.Handle(r, 2, out t, out level);
                T.True(Math.Abs(t - target) < 1e-6, "bırakma tutamağı imlecin altında kalır: " + target + " -> " + t);
            }
            T.Eq(0.0, AdsrEdit.Drag(e, 2, 0, 0).Release, "bırakma alt sınır");
            T.Eq(AdsrEdit.MaxRelease, AdsrEdit.Drag(e, 2, 99, 0).Release, "bırakma üst sınır");
        }

        // Düzenleyicideki bırakma noktası Adsr.Curve'ün çizdiği sona denk gelir (aynı tutma süresi).
        public static void TestAdsrEditMatchesCurve()
        {
            var e = new Adsr { Attack = 0.1, Decay = 0.3, Sustain = 0.5, Release = 0.8 };
            var c = e.Curve(201);
            T.True(c[0] == 0 && c[200] == 0, "eğri 0'da başlar ve biter");
            double total = AdsrEdit.Total(e);
            int peak = (int)Math.Round(0.1 / total * 200);
            T.True(c[peak] > 0.97, "atak tepesi tutamağın zamanında");
            int sus = (int)Math.Round((0.4 + AdsrEdit.Hold(e) / 2) / total * 200);
            T.True(Math.Abs(c[sus] - 0.5) < 1e-6, "sürdürme düzlüğü tutamağın seviyesinde");
        }

        public static void TestBorderGlow()
        {
            T.True(BorderGlow.Supported(22000) && BorderGlow.Supported(26100), "Windows 11");
            T.True(!BorderGlow.Supported(19045) && !BorderGlow.Supported(9200), "Windows 10 ve öncesi");
            T.Eq(0x332211, BorderGlow.ColorRef(Color.FromArgb(255, 0x11, 0x22, 0x33)), "COLORREF = 0x00BBGGRR");
            T.Eq(-1, BorderGlow.Default, "DWMWA_COLOR_DEFAULT");
            T.Eq(34, BorderGlow.Attribute, "DWMWA_BORDER_COLOR");
            var dim = BorderGlow.Dim(Color.FromArgb(255, 200, 100, 0));
            T.True(dim.R < 200 && dim.R > 0 && dim.B == 0, "kısılır");
        }

        public static void TestColorThrottle()
        {
            var t = new ColorThrottle(0.2);
            T.True(t.Should(0, Color.Red), "ilk");
            T.True(!t.Should(0.5, Color.Red), "aynı renk: güncelleme yok");
            T.True(t.Should(0.6, Color.Green), "renk değişti, süre doldu");
            T.True(!t.Should(0.7, Color.Blue), "200 ms dolmadı");
            T.True(t.Should(0.85, Color.Blue), "süre doldu ve renk değişti");
            T.True(!t.Should(5, Color.Blue), "aynı renk, uzun süre sonra da yok");
            t.Reset();
            T.True(t.Should(5, Color.Blue), "sıfırlayınca yeniden");
        }

        public static void TestProfileOps()
        {
            var list = new List<AppProfile> { new AppProfile { Exe = "Game.exe", ModeId = "static" }, new AppProfile { Exe = "notepad", ModeId = "spectrum" } };
            var up = ProfileOps.Upsert(list, new AppProfile { Exe = "game", ModeId = "audio" });
            T.True(!ReferenceEquals(up, list), "yeni liste döner");
            T.Eq(2, list.Count, "eski liste değişmez");
            T.Eq(2, up.Count, "aynı exe değiştirilir (büyük/küçük harf, .exe yok sayılır)");
            T.Eq("audio", up.First(p => p.Exe == "game").ModeId, "yeni profil");
            var rm = ProfileOps.Remove(up, "NOTEPAD.EXE");
            T.Eq(1, rm.Count, "kaldırıldı");
            T.True(!ReferenceEquals(rm, up) && up.Count == 2, "kaldırma da yeni liste");
        }

        public static void TestProfileApply()
        {
            var cur = new StudioParams { ModeId = "spectrum", ReactiveLayerId = "laser", Blend = 0.3 };
            cur.Envelope.Attack = 0.2;
            var prof = ProfileOps.FromParams(" eldenring.exe ", new StudioParams { ModeId = "breathing", Primary = Color.FromArgb(255, 1, 2, 3), Speed = 2, Brightness = 0.5 });
            T.Eq("eldenring.exe", prof.Exe, "exe kırpılır");
            var p = ProfileOps.Apply(cur, prof);
            T.Eq("breathing", p.ModeId, "mod");
            T.Eq(Color.FromArgb(255, 1, 2, 3).ToArgb(), p.Primary.ToArgb(), "renk");
            T.True(Near(2, p.Speed) && Near(0.5, p.Brightness), "hız ve parlaklık");
            T.True(p.ReactiveLayerId == "laser" && Near(0.3, p.Blend) && Near(0.2, p.Envelope.Attack), "katman ve zarf korunur");
            T.Eq("spectrum", cur.ModeId, "girdi değişmez");
            var bad = ProfileOps.Apply(cur, new AppProfile { Exe = "x", ModeId = "yok", Speed = double.NaN, Brightness = 7 });
            T.True(bad.ModeId == "spectrum" && Near(1, bad.Speed) && Near(1, bad.Brightness), "geçersiz alanlar güvenli");
        }

        public static void TestOwnProcessFilter()
        {
            T.Eq("", ProfileOps.OwnFilter("Fanatic", "Fanatic"), "kendi süreci");
            T.Eq("", ProfileOps.OwnFilter("fanatic.exe", "Fanatic"), "büyük/küçük harf ve .exe");
            T.Eq("game", ProfileOps.OwnFilter("game", "Fanatic"), "başka süreç aynen");
            T.Eq("", ProfileOps.OwnFilter(null, "Fanatic"), "null");
        }

        // Fanatic öne gelince profil "terk edilmiş" sayılmaz: oyun profili sürer, varsayılana dönülmez.
        public static void TestWatcherIgnoresOwnWindow()
        {
            var store = new ProfileStore();
            store.Profiles = new List<AppProfile> { new AppProfile { Exe = "game", ModeId = "audio" } };
            store.Default = new AppProfile { Exe = "", ModeId = "static" };
            string fg = "game";
            var applied = new List<string>();
            var w = new ProfileWatcher(store, () => ProfileOps.OwnFilter(fg, "Fanatic"));
            w.Apply += delegate (AppProfile p) { applied.Add(p.ModeId); };
            w.Tick();
            fg = "Fanatic"; w.Tick();
            fg = "game"; w.Tick();
            T.Eq("audio", string.Join(",", applied), "Fanatic'e geçiş değişiklik değil");
            fg = "explorer"; w.Tick();
            T.Eq("audio,static", string.Join(",", applied), "gerçek çıkışta varsayılan");
        }

        public static void TestReleaseTracking()
        {
            var s = new ReactiveState();
            T.True(!s.Held && double.IsNegativeInfinity(s.LastPress) && double.IsNegativeInfinity(s.LastRelease), "başlangıç");
            s.Press(0x10, false, 5.0);
            s.Press(0x11, false, 5.1);
            T.True(s.Held && s.LastPress == 5.1, "iki tuş basılı");
            s.Release(5.2);
            T.True(s.Held && s.LastRelease == 5.2, "biri hâlâ basılı");
            s.Release(5.3);
            T.True(!s.Held, "hepsi bırakıldı");
            s.Release(5.4);
            T.True(!s.Held, "fazla bırakma eksiye düşmez");
            s.Press(0x10, false, 6);
            s.ReleaseAll();
            T.True(!s.Held && s.LastPress == 6, "kanca kapanınca basılı tuş kalmaz");
            s.Clear();
            T.True(double.IsNegativeInfinity(s.LastRelease) && double.IsNegativeInfinity(s.LastPress), "temizle");
        }
    }
}
