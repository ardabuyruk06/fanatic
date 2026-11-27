using System.IO;
using T = Pervane.Tests.TestRunner;

namespace Pervane.Tests
{
    public static class AsusUpdatesTests
    {
        static string Fixture() { return File.ReadAllText(@"tests\fixtures\bios.json"); }

        public static void TestParseBios()
        {
            var items = AsusUpdates.Parse(Fixture());
            T.Eq(2, items.Count, "öğe sayısı");
            T.Eq("316", items[0].Version, "sürüm");
            T.Eq("BIOS Update(Windows)", items[0].Category, "kategori");
            T.Eq("2025/12/03", items[0].ReleaseDate, "tarih");
            T.True(items[0].Url.StartsWith("https://dlcdnets.asus.com/"), "url");
        }

        public static void TestLatestBios()
        {
            T.Eq(316, AsusUpdates.LatestBios(AsusUpdates.Parse(Fixture())).VersionNumber(), "en yeni");
            T.Eq(null, AsusUpdates.LatestBios(AsusUpdates.Parse("{}")), "boş liste -> null");
        }

        public static void TestParseEmpty()
        {
            T.Eq(0, AsusUpdates.Parse("{}").Count, "{}");
        }

        public static void TestParseLarge()
        {
            var big = Fixture().Replace("Improve system performance", new string('x', 2500000));
            T.True(big.Length > 2500000, "fixture büyütüldü");
            T.Eq(2, AsusUpdates.Parse(big).Count, "2 MB üstü yanıt");
        }

        public static void TestFetchUnreachable()
        {
            var r = AsusUpdates.Fetch("http://127.0.0.1:9/x", 2000);
            T.True(r.Error != null, "hata mesajı olmalı");
            T.Eq(0, r.Items.Count, "öğe yok");
        }

        public static void TestDriversUrl()
        {
            T.True(AsusUpdates.DriversUrl("FX506HC").Contains("osid=52"), "osid");
            T.True(AsusUpdates.BiosUrl("FX506HC").Contains("model=FX506HC"), "model");
        }
    }
}
