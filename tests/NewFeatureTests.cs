using T = Fanatic.Tests.TestRunner;

namespace Fanatic.Tests
{
    public static class NewFeatureTests
    {
        public static void TestGameDetection()
        {
            T.True(GameDetector.IsGame(3, "eldenring", null), "tam ekran oyun");
            T.True(!GameDetector.IsGame(3, "chrome", null), "tam ekran tarayıcı oyun değil");
            T.True(!GameDetector.IsGame(1, "eldenring", null), "masaüstündeyken oyun değil");
            T.True(GameDetector.IsGame(1, "Valorant", new[] { "valorant.exe" }), "kullanıcı listesi her durumda");
            T.True(!GameDetector.IsGame(3, "", null), "boş ad");
        }

        public static void TestTempAlert()
        {
            var a = new TempAlert(95, 90, 30, 600);
            T.Eq(null, a.Feed(80, 60, 0), "sınırın altında");
            T.Eq(null, a.Feed(96, 60, 1), "henüz 30 sn olmadı");
            T.True(a.Feed(96, 60, 32) != null, "31 sn sonra uyarı");
            T.Eq(null, a.Feed(96, 60, 100), "bekleme süresinde tekrar yok");
            T.Eq(null, a.Feed(-1, -1, 700), "okunamayan sıcaklık sayılmaz");
            var g = new TempAlert(95, 90, 30, 600);
            g.Feed(50, 91, 0);
            var msg = g.Feed(50, 91, 31);
            T.True(msg != null && msg.Contains("90"), "ekran kartı uyarısı");
        }

        public static void TestTempAlertResetsWhenCool()
        {
            var a = new TempAlert(95, 90, 30, 600);
            a.Feed(96, 0, 0);
            a.Feed(80, 0, 20);   // soğudu: sayaç sıfırlanır
            T.Eq(null, a.Feed(96, 0, 40), "soğuyunca sayaç baştan");
        }

        public static void TestNextMode()
        {
            T.Eq(0, HotKeys.NextMode(2), "Sessiz -> Dengeli");
            T.Eq(1, HotKeys.NextMode(0), "Dengeli -> Turbo");
            T.Eq(2, HotKeys.NextMode(1), "Turbo -> Sessiz");
            T.Eq(0, HotKeys.NextMode(7), "geçersiz -> Dengeli");
        }

        public static void TestGpuEcoProfileRoundTrip()
        {
            var path = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "fanatic-test", System.IO.Path.GetRandomFileName(), "ayarlar.json");
            var dc = PowerProfile.BatterySaver();
            dc.GpuEco = true;
            new Settings { PowerDc = dc, GameDetect = true }.Save(path);
            var s = Settings.Load(path);
            T.True(s.PowerDc.GpuEco, "pilde GPU Eco kaydedilir");
            T.True(s.GameDetect, "oyun algılama kaydedilir");
            T.True(new Settings().TempAlert, "sıcaklık uyarısı varsayılan açık");
        }
    }
}
