using System.Linq;
using T = Fanatic.Tests.TestRunner;

namespace Fanatic.Tests
{
    public static class SecurityTests
    {
        public static void TestExactHostAllowlist()
        {
            T.True(SafeDownload.IsAllowedUrl("https://dlcdnets.asus.com/pub/x.zip"), "dlcdnets");
            T.True(!SafeDownload.IsAllowedUrl("https://forum.asus.com/x.zip"), "başka ASUS alt alanı yok");
            T.True(!SafeDownload.IsAllowedUrl("https://dlcdnets.asus.com:8443/x.zip"), "özel port yok");
        }

        public static void TestFileNameHardening()
        {
            T.Eq("Setup_piz.exe", SafeDownload.SafeFileName("https://dlcdnets.asus.com/Setup%E2%80%AEpiz.exe"), "bidi karakteri temizlenir");
            T.Eq("a_b_c.zip", SafeDownload.SafeFileName("https://dlcdnets.asus.com/a%26b%25c.zip"), "izin listesi dışı karakter");
            T.True(SafeDownload.IsAllowedExtension("x.zip") && SafeDownload.IsAllowedExtension("x.EXE") && SafeDownload.IsAllowedExtension("x.cap"), "izinli uzantılar");
            T.True(!SafeDownload.IsAllowedExtension("x.url") && !SafeDownload.IsAllowedExtension("x.library-ms") && !SafeDownload.IsAllowedExtension("x.lnk") && !SafeDownload.IsAllowedExtension("desktop.ini"), "tehlikeli uzantılar");
            T.True(!SafeDownload.IsAllowedExtension("CON.zip") && !SafeDownload.IsAllowedExtension("com1.exe"), "aygıt adları");
            T.Eq("Wi-Fi Sürücüsü", SafeDownload.CleanText("Wi-Fi‮ Sürücüsü\u0007"), "başlıktan bidi/kontrol karakteri");
        }

        public static void TestHashFormat()
        {
            T.True(SafeDownload.IsValidSha256("94BC4EB8F17CFC6B442224C556E4ED17FAC9E3B30904D55FCC86B92619EFB720"), "64 hex");
            T.True(!SafeDownload.IsValidSha256("00"), "kısa");
            T.True(!SafeDownload.IsValidSha256("N/A"), "metin");
            T.True(!SafeDownload.IsValidSha256(null), "null");
        }

        public static void TestSizeLimit()
        {
            T.Eq(11576279L + 1048576L, SafeDownload.SizeLimit("11.04 MB"), "küçük dosyada 1 MB pay");
            T.Eq(SafeDownload.MaxBytes, SafeDownload.SizeLimit("?"), "bilinmiyorsa üst sınır");
            long big = SafeDownload.ParseSize("500 MB");
            T.Eq(big + big / 50, SafeDownload.SizeLimit("500 MB"), "büyük dosyada %2 pay");
        }

        public static void TestBiosNeedsHash()
        {
            var bios = new UpdateItem { Category = "BIOS Update(Windows)", Title = "BIOS", Sha256 = "" };
            var driver = new UpdateItem { Category = "Networking", Title = "LAN", Sha256 = "" };
            T.True(SafeDownload.RequiresHash(bios), "BIOS özetsiz indirilmez");
            T.True(!SafeDownload.RequiresHash(driver), "sürücü özetsiz (uyarıyla) indirilebilir");
        }

        public static void TestNumberOverflowSafe()
        {
            T.Eq(-1, new UpdateItem { Version = "99999999999" }.VersionNumber(), "sürüm taşması");
            T.Eq(-1, SystemInfo.ParseBiosVersion("FX506HC.99999999999"), "BIOS sürümü taşması");
        }

        public static void TestCurveSafety()
        {
            var b = new byte[] { 110, 110, 110, 110, 110, 110, 110, 110, 0, 0, 0, 0, 0, 0, 0, 0 };
            var c = FanCurve.FromBytes(b).ForBios();
            T.True(c.Temps.All(t => t <= FanCurve.MaxTemp), "sıcaklık 110'u geçmez");
            T.True(FanCurve.IsValid(c.ToBytes()), "geçerli kalır");
            T.True(c.Speeds[FanCurve.Points - 1] >= 60, "son nokta en az %60");
            for (int i = 0; i < FanCurve.Points; i++)
                if (c.Temps[i] >= 90) T.True(c.Speeds[i] >= 50, "90°C ve üstünde en az %50");
        }
    }
}
