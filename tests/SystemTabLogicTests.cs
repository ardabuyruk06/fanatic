using System.Collections.Generic;
using System.IO;
using System.Linq;
using T = Fanatic.Tests.TestRunner;

namespace Fanatic.Tests
{
    public static class DisplayTests
    {
        public static void TestRatesForCurrentResolution()
        {
            var modes = new List<int[]>
            {
                new[] { 1920, 1080, 144 }, new[] { 1920, 1080, 60 }, new[] { 1920, 1080, 60 },
                new[] { 1920, 1080, 30 }, new[] { 1280, 720, 75 }, new[] { 1920, 1080, 120 },
            };
            var rates = Display.RatesFor(modes, 1920, 1080);
            T.True(rates.SequenceEqual(new[] { 60, 120, 144 }), "1920x1080, 48 Hz altı yok, tekrarsız: " + string.Join(",", rates));
        }
    }

    public static class FanTestTests
    {
        public static void TestVerdicts()
        {
            T.Eq(FanTestVerdict.Working, FanTest.Evaluate(new[] { 3500, 3600, 3700 }), "dönüyor");
            T.Eq(FanTestVerdict.Stopped, FanTest.Evaluate(new[] { 0, 0, 0 }), "hep 0");
            T.Eq(FanTestVerdict.Unreadable, FanTest.Evaluate(new[] { -1, -1 }), "okunamıyor");
            T.Eq(FanTestVerdict.Working, FanTest.Evaluate(new[] { -1, 0, 2400 }), "en az bir okuma dönüyor");
            T.Eq(FanTestVerdict.Unreadable, FanTest.Evaluate(new int[0]), "örnek yok");
        }
    }

    public static class ModelOverrideTests
    {
        public static void TestNormalizeModel()
        {
            T.Eq("FX506HC", SystemInfo.NormalizeModel("  fx506hc "), "büyük harf, boşluksuz");
            T.Eq("FX506HC", SystemInfo.NormalizeModel("FX506HC_FX506HC"), "alt çizgiden önce");
            T.Eq("", SystemInfo.NormalizeModel("fx506hc; drop"), "geçersiz karakter -> boş");
            T.Eq("", SystemInfo.NormalizeModel(new string('A', 30)), "çok uzun -> boş");
            T.Eq("", SystemInfo.NormalizeModel(null), "null");
        }

        public static void TestSettingsKeepsOverride()
        {
            var path = Path.Combine(Path.GetTempPath(), "fanatic-test", Path.GetRandomFileName(), "ayarlar.json");
            new Settings { ModelOverride = "G513QM" }.Save(path);
            T.Eq("G513QM", Settings.Load(path).ModelOverride, "kaydedilir");
            new Settings { ModelOverride = "bad model!" }.Save(path);
            T.Eq(null, Settings.Load(path).ModelOverride, "geçersizse null");
        }
    }
}
