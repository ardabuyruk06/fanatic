using System.Linq;
using T = Fanatic.Tests.TestRunner;

namespace Fanatic.Tests
{
    public static class FanCurveTests
    {
        public static void TestFullSpeedIsValid()
        {
            T.True(FanCurve.IsValid(FanCurve.FullSpeed().ToBytes()), "FullSpeed geçerli olmalı");
            T.True(FanCurve.FullSpeed().Speeds.All(s => s == 100), "FullSpeed hızları 100");
        }

        public static void TestRoundTrip()
        {
            var b = new byte[] { 30, 40, 50, 60, 70, 80, 90, 100, 0, 10, 20, 35, 50, 70, 90, 100 };
            T.True(FanCurve.FromBytes(b).ToBytes().SequenceEqual(b), "FromBytes -> ToBytes aynı");
        }

        public static void TestInvalidAllZero()
        {
            T.True(!FanCurve.IsValid(new byte[16]), "hepsi sıfır geçersiz");
        }

        public static void TestInvalidLength()
        {
            T.True(!FanCurve.IsValid(new byte[15]), "15 bayt geçersiz");
        }

        public static void TestFixedMakesValid()
        {
            var b = new byte[] { 50, 50, 40, 60, 70, 80, 90, 100, 120, 10, 20, 35, 50, 70, 90, 100 };
            var fixedCurve = FanCurve.FromBytes(b).Fixed();
            T.True(FanCurve.IsValid(fixedCurve.ToBytes()), "Fixed sonrası geçerli");
            T.Eq((byte)100, fixedCurve.Speeds[0], "ilk hız 100'e sıkıştırılmalı");
        }

        public static void TestRawToRpm()
        {
            T.Eq(4800, FanCurve.RawToRpm(0x00010030), "0x00010030");
            T.Eq(-1, FanCurve.RawToRpm(0x0000FFFF), "0x0000FFFF");
            T.Eq(-1, FanCurve.RawToRpm(-65536), "-65536");
        }
    
        public static void TestForBiosCapsAt99()
        {
            var c = FanCurve.FullSpeed().ForBios();
            T.True(c.Speeds.All(x => x == 99), "BIOS'a en fazla %99 gider");
            T.True(FanCurve.IsValid(c.ToBytes()), "geçerli kalır");
        }

        public static void TestSupportedBuffer()
        {
            T.True(!FanCurve.IsValid(new byte[16]), "FX506HC: tamamen sıfır tampon = destek yok");
            T.True(!FanCurve.IsValid(new byte[] { 0xFE, 0xFF, 0xFF, 0xFF, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0 }), "0xFFFFFFFE = destek yok");
        }
    }
}
