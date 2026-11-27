using T = Pervane.Tests.TestRunner;

namespace Pervane.Tests
{
    public static class AsusAcpiTests
    {
        public static void TestMissingDeviceIsSafe()
        {
            using (var acpi = new AsusAcpi(@"\\.\YOKBOYLEAYGIT"))
            {
                T.True(!acpi.IsConnected, "bağlı olmamalı");
                T.Eq(-1, acpi.DeviceGet(AsusAcpi.CPU_Fan), "DeviceGet");
                T.Eq(-1, acpi.GetFanRpm(false), "GetFanRpm");
                T.True(!acpi.SupportsFanCurves, "eğri desteği yok");
                T.True(!acpi.SetMode(AsusAcpi.ModeTurbo), "SetMode false dönmeli");
                T.True(!acpi.SetCurve(false, FanCurve.FullSpeed()), "SetCurve false dönmeli");
                T.Eq(null, acpi.GetDefaultCurve(false, 1), "GetDefaultCurve null");
            }
        }

        public static void TestPresenceBit()
        {
            T.True(AsusAcpi.IsPresent(0x00010003 - 65536), "0x00010003 var");
            T.True(!AsusAcpi.IsPresent(0 - 65536), "0x00000000 yok");
            T.True(!AsusAcpi.IsPresent(-1), "-1 yok");
        }
    }

    public static class SensorsTests
    {
        public static void TestParseNvidiaSmi()
        {
            T.Eq(57, Sensors.ParseNvidiaSmi("57\r\n"), "57");
            T.Eq(-1, Sensors.ParseNvidiaSmi("NVIDIA-SMI has failed"), "hata");
            T.Eq(-1, Sensors.ParseNvidiaSmi(null), "null");
        }

        public static void TestKelvinToCelsius()
        {
            T.Eq(73, Sensors.KelvinToCelsius(346), "346 K");
            T.Eq(-1, Sensors.KelvinToCelsius(0), "0 K geçersiz");
        }
    }
}
