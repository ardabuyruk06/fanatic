using System.Collections.Generic;
using System.IO;
using System.Linq;
using T = Fanatic.Tests.TestRunner;

namespace Fanatic.Tests
{
    public static class SafeDownloadTests
    {
        public static void TestAllowedUrls()
        {
            T.True(SafeDownload.IsAllowedUrl("https://dlcdnets.asus.com/pub/ASUS/x.zip?model=FX506HC"), "ASUS CDN");
            T.True(SafeDownload.IsAllowedUrl("https://dlcdn.asus.com/a.exe"), "dlcdn");
            T.True(!SafeDownload.IsAllowedUrl("http://dlcdnets.asus.com/x.zip"), "http yok");
            T.True(!SafeDownload.IsAllowedUrl("https://dlcdnets.asus.com.evil.example/x.zip"), "sahte alt alan adı");
            T.True(!SafeDownload.IsAllowedUrl("https://evilasus.com/x.zip"), "asus.com ile bitmeyen");
            T.True(!SafeDownload.IsAllowedUrl("file:///C:/Windows/System32/calc.exe"), "file://");
            T.True(!SafeDownload.IsAllowedUrl("https://user@dlcdnets.asus.com/x.zip"), "kullanıcı bilgili URL");
            T.True(!SafeDownload.IsAllowedUrl(null), "null");
        }

        public static void TestSafeFileName()
        {
            T.Eq("ASUS_FX506HC_316_BIOS_Update.exe", SafeDownload.SafeFileName("https://dlcdnets.asus.com/pub/BIOS/123/ASUS_FX506HC_316_BIOS_Update.exe?model=FX506HC"), "normal");
            T.Eq("x.zip", SafeDownload.SafeFileName("https://dlcdnets.asus.com/a/..%2F..%2Fx.zip"), "yol aşımı temizlenir");
            T.Eq("indirme.bin", SafeDownload.SafeFileName("https://dlcdnets.asus.com/"), "ad yoksa varsayılan");
            T.Eq("a_b.zip", SafeDownload.SafeFileName("https://dlcdnets.asus.com/a%3Ab.zip"), "geçersiz karakter");
        }

        public static void TestSha256()
        {
            var path = Path.Combine(Path.GetTempPath(), "fanatic-test-" + Path.GetRandomFileName());
            File.WriteAllText(path, "abc");
            T.True(SafeDownload.Sha256Matches(path, "BA7816BF8F01CFEA414140DE5DAE2223B00361A396177A9CB410FF61F20015AD"), "doğru özet (büyük harf)");
            T.True(SafeDownload.Sha256Matches(path, "ba7816bf8f01cfea414140de5dae2223b00361a396177a9cb410ff61f20015ad"), "küçük harf");
            T.True(!SafeDownload.Sha256Matches(path, "00"), "yanlış özet");
            File.Delete(path);
        }

        public static void TestParseSize()
        {
            T.Eq(11576279L, SafeDownload.ParseSize("11.04 MB"), "MB");
            T.Eq(1073741824L, SafeDownload.ParseSize("1 GB"), "GB");
            T.Eq(-1L, SafeDownload.ParseSize("?"), "bilinmiyor");
        }
    }

    public static class UpdateTrackerTests
    {
        static UpdateItem Item(string title, string version)
        {
            return new UpdateItem { Category = "Networking", Title = title, Version = version };
        }

        public static void TestNewSince()
        {
            var seen = new HashSet<string> { UpdateTracker.Key(Item("Wi-Fi", "1.0")) };
            var items = new List<UpdateItem> { Item("Wi-Fi", "1.0"), Item("Wi-Fi", "1.1"), Item("LAN", "2.0") };
            var fresh = UpdateTracker.NewSince(items, seen);
            T.Eq(2, fresh.Count, "iki yeni");
            T.Eq("1.1", fresh[0].Version, "yeni sürüm");
        }

        public static void TestFirstRunSeedsSilently()
        {
            var s = new Settings();
            var items = new List<UpdateItem> { Item("Wi-Fi", "1.0"), Item("LAN", "2.0") };
            T.Eq(0, UpdateTracker.Check(s, items).Count, "ilk kontrolde bildirim yok");
            T.Eq(2, s.SeenUpdates.Length, "hepsi görüldü sayılır");
            items.Add(Item("BIOS", "317"));
            var fresh = UpdateTracker.Check(s, items);
            T.Eq(1, fresh.Count, "sonra gelen bildirilir");
            T.Eq(0, UpdateTracker.Check(s, items).Count, "aynısı ikinci kez bildirilmez");
        }
    }
}
