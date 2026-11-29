using System;
using System.Diagnostics;
using System.Management;

namespace Fanatic
{
    // Sıcaklıklar. ASUS ACPI bu modelde sıcaklık vermediği için Windows ve NVIDIA kaynakları kullanılır.
    public static class Sensors
    {
        // Windows termal bölgesi (\_TZ.THRM). Yönetici izni gerekmez. Okunamazsa -1.
        public static int CpuTemp()
        {
            try
            {
                int best = -1;
                lock (CpuSearcher)   // fan örnekleyicisi ve RGB motoru aynı sorguyu kullanıyor
                using (var col = CpuSearcher.Get())
                    foreach (ManagementObject o in col)
                        using (o) best = Math.Max(best, KelvinToCelsius(Convert.ToInt32(o["Temperature"])));
                return best;
            }
            catch (Exception) { return -1; }
        }

        static readonly ManagementObjectSearcher CpuSearcher =
            new ManagementObjectSearcher("SELECT Temperature FROM Win32_PerfFormattedData_Counters_ThermalZoneInformation");

        static bool nvidiaMissing;

        // Yalnızca bilinen tam yollar: exe'nin klasörüne bırakılmış sahte bir nvidia-smi.exe çalıştırılamaz.
        static string NvidiaSmiPath()
        {
            var candidates = new[]
            {
                System.IO.Path.Combine(Environment.SystemDirectory, "nvidia-smi.exe"),
                System.IO.Path.Combine(Environment.GetEnvironmentVariable("ProgramW6432") ?? Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), @"NVIDIA Corporation\NVSMI\nvidia-smi.exe"),
            };
            foreach (var c in candidates) if (System.IO.File.Exists(c)) return c;
            throw new System.ComponentModel.Win32Exception(2);
        }

        // NVIDIA ekran kartı sıcaklığı, sürücüyle gelen nvidia-smi aracından. Okunamazsa -1.
        // Her çağrı Optimus ekran kartını uyandırır; çağıran seyrek çağırmalı. 3 sn'de cevap yoksa süreç öldürülür.
        public static int GpuTemp()
        {
            if (nvidiaMissing) return -1;
            try
            {
                var psi = new ProcessStartInfo(NvidiaSmiPath(), "--query-gpu=temperature.gpu --format=csv,noheader,nounits")
                {
                    UseShellExecute = false,
                    RedirectStandardOutput = true,
                    CreateNoWindow = true,
                };
                using (var p = Process.Start(psi))
                {
                    var read = p.StandardOutput.ReadToEndAsync();
                    if (!p.WaitForExit(3000))
                    {
                        try { p.Kill(); } catch (Exception) { }
                        return -1;
                    }
                    return read.Wait(1000) ? ParseNvidiaSmi(read.Result) : -1;
                }
            }
            catch (System.ComponentModel.Win32Exception) { nvidiaMissing = true; return -1; }
            catch (Exception) { return -1; }
        }

        public static int ParseNvidiaSmi(string output)
        {
            int t;
            if (output == null) return -1;
            var first = output.Trim().Split('\n')[0].Trim();
            return int.TryParse(first, out t) && t > 0 && t <= 120 ? t : -1;
        }

        public static int KelvinToCelsius(int kelvin)
        {
            int c = kelvin - 273;
            return c > 0 && c <= 120 ? c : -1;
        }
    }
}
