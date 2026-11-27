using System.IO;
using System.Linq;
using T = Fanatic.Tests.TestRunner;

namespace Fanatic.Tests
{
    public static class ExtrasTests
    {
        public static void TestPresenceBit()
        {
            T.True(AsusAcpi.IsPresent(0x00090000 - 65536), "batarya sınırı 0x00090000 var");
            T.True(AsusAcpi.IsPresent(0x00010001 - 65536), "overdrive 0x00010001 var");
            T.True(!AsusAcpi.IsPresent(0 - 65536), "0 yok");
            T.True(!AsusAcpi.IsPresent(-1), "okunamadı yok");
            T.True(!AsusAcpi.IsPresent(unchecked((int)0xFFFFFFFE) - 65536), "0xFFFFFFFE yok");
        }

        public static void TestBatteryLimitClamp()
        {
            T.Eq(80, AsusAcpi.ClampBatteryLimit(80), "80");
            T.Eq(40, AsusAcpi.ClampBatteryLimit(10), "alt sınır 40");
            T.Eq(100, AsusAcpi.ClampBatteryLimit(150), "üst sınır 100");
        }

        public static void TestKeyboardValue()
        {
            T.Eq(0x80, AsusAcpi.KeyboardValue(0), "kapalı");
            T.Eq(0x83, AsusAcpi.KeyboardValue(3), "en parlak");
            T.Eq(0x83, AsusAcpi.KeyboardValue(9), "3'e sıkıştır");
        }

        public static void TestAutoStartCommand()
        {
            T.Eq("\"C:\\Uygulamalar\\Fanatic.exe\" --tray", AutoStart.Command(@"C:\Uygulamalar\Fanatic.exe"), "komut");
        }

        public static void TestConflictsIncludeArmouryService()
        {
            var found = SystemInfo.FindConflicts(new[] { "ArmouryCrateControlInterface", "AsusOptimization", "explorer" });
            T.True(found.SequenceEqual(new[] { "Armoury Crate servisi" }), "bulunan: " + string.Join(",", found));
        }

        public static void TestSettingsBatteryLimit()
        {
            var path = Path.Combine(Path.GetTempPath(), "fanatic-test", Path.GetRandomFileName(), "ayarlar.json");
            new Settings { BatteryLimit = 80 }.Save(path);
            T.Eq(80, Settings.Load(path).BatteryLimit, "kaydedilir");
            new Settings { BatteryLimit = 5 }.Save(path);
            T.Eq(0, Settings.Load(path).BatteryLimit, "geçersiz -> 0 (ayarlanmamış)");
        }
    }
}
