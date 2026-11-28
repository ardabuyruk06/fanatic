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
                Console.WriteLine("Şarj sınırı: " + acpi.Supports(AsusAcpi.BatteryLimitId) + "  Klavye ışığı: " + acpi.Supports(AsusAcpi.KeyboardLight) + "  Overdrive: " + acpi.GetOverdrive());
                int hz = Display.CurrentRate();
                Console.WriteLine("Ekran: " + hz + " Hz, seçenekler " + string.Join("/", Display.RefreshRates()) + "; aynı hıza ayarla -> " + (Display.SetRate(hz) ?? "başarılı"));
                var samples = new System.Collections.Generic.List<int>();
                for (int i = 0; i < 3; i++) { samples.Add(acpi.GetFanRpm(false)); System.Threading.Thread.Sleep(500); }
                Console.WriteLine("Fan testi (3 örnek): " + FanTest.Describe(FanTest.Evaluate(samples)) + " " + string.Join(",", samples));
                Console.WriteLine("CPU " + Sensors.CpuTemp() + " °C, " + acpi.GetFanRpm(false) + " RPM");
                Console.WriteLine("GPU " + Sensors.GpuTemp() + " °C, " + acpi.GetFanRpm(true) + " RPM");
                var c = acpi.GetDefaultCurve(false, AsusAcpi.ModeTurbo);
                Console.WriteLine("Turbo CPU varsayılan eğri: " + (c == null ? "okunamadı" : BitConverter.ToString(c.ToBytes())));
            }

            var bios = AsusUpdates.Fetch(AsusUpdates.BiosUrl("FX506HC"), 20000);
            if (bios.Error != null) Console.WriteLine("BIOS hatası: " + bios.Error);
            else { var lb = AsusUpdates.LatestBios(bios.Items); Console.WriteLine("En yeni BIOS: " + lb.VersionNumber() + "  sha256: [" + lb.Sha256 + "] (" + (lb.Sha256 ?? "").Length + " karakter)"); }

            var drivers = AsusUpdates.Fetch(AsusUpdates.DriversUrl("FX506HC"), 60000);
            if (drivers.Error != null) Console.WriteLine("Sürücü hatası: " + drivers.Error);
            else Console.WriteLine("Sürücü sayısı: " + drivers.Items.Count);
        }
    }
}
