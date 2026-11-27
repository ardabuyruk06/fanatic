using System.IO;
using System.Linq;
using T = Pervane.Tests.TestRunner;

namespace Pervane.Tests
{
    public static class SettingsTests
    {
        static string TempFile()
        {
            return Path.Combine(Path.GetTempPath(), "pervane-test", Path.GetRandomFileName(), "ayarlar.json");
        }

        public static void TestRoundTrip()
        {
            var path = TempFile();
            var s = new Settings { Mode = 2, CpuCurve = FanCurve.FullSpeed().ToBytes().Select(b => (int)b).ToArray() };
            s.Save(path);
            var l = Settings.Load(path);
            T.Eq(2, l.Mode, "mod");
            T.True(l.CpuCurve.SequenceEqual(s.CpuCurve), "cpu eğrisi");
            T.Eq(null, l.GpuCurve, "gpu eğrisi null");
        }

        public static void TestMissingFile()
        {
            T.Eq(1, Settings.Load(TempFile()).Mode, "varsayılan Turbo");
        }

        public static void TestCorruptFile()
        {
            var path = TempFile();
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            File.WriteAllText(path, "{bozuk");
            T.Eq(1, Settings.Load(path).Mode, "bozuk -> varsayılan");
        }

        public static void TestInvalidCurveDropped()
        {
            var path = TempFile();
            new Settings { CpuCurve = new int[15] }.Save(path);
            T.Eq(null, Settings.Load(path).CpuCurve, "15 eleman -> null");
        }

        public static void TestInvalidModeReset()
        {
            var path = TempFile();
            new Settings { Mode = 7 }.Save(path);
            T.Eq(1, Settings.Load(path).Mode, "geçersiz mod -> Turbo");
        }
    }
}
