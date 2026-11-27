using System;
using System.Diagnostics;
using System.Management;

namespace Pervane
{
    // Sıcaklıklar. ASUS ACPI bu modelde sıcaklık vermediği için Windows ve NVIDIA kaynakları kullanılır.
    public static class Sensors
    {
        // Windows termal bölgesi (\_TZ.THRM). Yönetici izni gerekmez. Okunamazsa -1.
        public static int CpuTemp()
        {
            try
            {
                using (var s = new ManagementObjectSearcher("SELECT Temperature FROM Win32_PerfFormattedData_Counters_ThermalZoneInformation"))
                {
                    int best = -1;
                    foreach (ManagementObject o in s.Get())
                        best = Math.Max(best, KelvinToCelsius(Convert.ToInt32(o["Temperature"])));
                    return best;
                }
            }
            catch (Exception) { return -1; }
        }

        // NVIDIA ekran kartı sıcaklığı, sürücüyle gelen nvidia-smi aracından. Okunamazsa -1.
        public static int GpuTemp()
        {
            try
            {
                var psi = new ProcessStartInfo("nvidia-smi", "--query-gpu=temperature.gpu --format=csv,noheader,nounits")
                {
                    UseShellExecute = false,
                    RedirectStandardOutput = true,
                    CreateNoWindow = true,
                };
                using (var p = Process.Start(psi))
                {
                    var output = p.StandardOutput.ReadToEnd();
                    if (!p.WaitForExit(3000)) return -1;
                    return ParseNvidiaSmi(output);
                }
            }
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
