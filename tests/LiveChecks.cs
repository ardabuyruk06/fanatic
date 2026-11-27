using System;

namespace Fanatic.Tests
{
    // Gerçek donanım ve internetle elle kontrol. Yalnızca okur, hiçbir şey yazmaz.
    public static class LiveChecks
    {
        public static void Run()
        {
            Console.WriteLine("Model: " + SystemInfo.ReadModel() + "  BIOS: " + SystemInfo.ReadBiosRaw());
            Console.WriteLine("Çakışan programlar: " + string.Join(", ", SystemInfo.RunningConflicts()));
            using (var acpi = new AsusAcpi())
            {
                Console.WriteLine("ATKACPI bağlı: " + acpi.IsConnected);
                Console.WriteLine("Özel fan eğrisi desteği: " + acpi.SupportsFanCurves);
                Console.WriteLine("CPU " + Sensors.CpuTemp() + " °C, " + acpi.GetFanRpm(false) + " RPM");
                Console.WriteLine("GPU " + Sensors.GpuTemp() + " °C, " + acpi.GetFanRpm(true) + " RPM");
                var c = acpi.GetDefaultCurve(false, AsusAcpi.ModeTurbo);
                Console.WriteLine("Turbo CPU varsayılan eğri: " + (c == null ? "okunamadı" : BitConverter.ToString(c.ToBytes())));
            }

            var bios = AsusUpdates.Fetch(AsusUpdates.BiosUrl("FX506HC"), 20000);
            if (bios.Error != null) Console.WriteLine("BIOS hatası: " + bios.Error);
            else Console.WriteLine("En yeni BIOS: " + AsusUpdates.LatestBios(bios.Items).VersionNumber());

            var drivers = AsusUpdates.Fetch(AsusUpdates.DriversUrl("FX506HC"), 60000);
            if (drivers.Error != null) Console.WriteLine("Sürücü hatası: " + drivers.Error);
            else Console.WriteLine("Sürücü sayısı: " + drivers.Items.Count);
        }
    }
}
