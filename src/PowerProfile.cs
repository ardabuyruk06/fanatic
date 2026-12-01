using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;

namespace Fanatic
{
    // Prizde ve pilde ayrı güç profili: BIOS performans modu, işlemci turbosu, işlemci üst sınırı, ekran Hz.
    // İşlemci ayarları Windows'un etkin güç planına powercfg ile yazılır (yönetici izni gerekmez).
    public class PowerProfile
    {
        public const int BoostOff = 0, BoostEnabled = 1, BoostAggressive = 2;

        public int Mode = AsusAcpi.ModeBalanced;   // 0 Dengeli, 1 Turbo, 2 Sessiz
        public int CpuBoost = BoostEnabled;        // PERFBOOSTMODE: 0 kapalı, 1 açık, 2 agresif
        public int CpuMax = 100;                   // PROCTHROTTLEMAX (%)
        public int RefreshHz;                      // 0 = dokunma
        public bool GpuEco;                        // yalnızca pilde: ekran kartını kapat

        public static volatile bool GameRunning;   // oyun açıkken Eco otomatik açılmaz
        static bool ecoByProfile;

        public static PowerProfile PluggedIn() { return new PowerProfile { Mode = AsusAcpi.ModeTurbo, CpuBoost = BoostAggressive, CpuMax = 100, RefreshHz = 0 }; }
        public static PowerProfile BatteryGaming() { return new PowerProfile { Mode = AsusAcpi.ModeTurbo, CpuBoost = BoostAggressive, CpuMax = 100, RefreshHz = 0 }; }
        public static PowerProfile BatterySaver() { return new PowerProfile { Mode = AsusAcpi.ModeSilent, CpuBoost = BoostOff, CpuMax = 80, RefreshHz = 60 }; }

        public PowerProfile Validated()
        {
            return new PowerProfile
            {
                Mode = Mode >= 0 && Mode <= 2 ? Mode : AsusAcpi.ModeBalanced,
                CpuBoost = CpuBoost >= BoostOff && CpuBoost <= BoostAggressive ? CpuBoost : BoostEnabled,
                CpuMax = Math.Max(50, Math.Min(100, CpuMax)),
                RefreshHz = RefreshHz >= 48 && RefreshHz <= 500 ? RefreshHz : 0,
                GpuEco = GpuEco,
            };
        }

        public List<string> PowercfgArgs(bool pluggedIn)
        {
            var p = Validated();
            string verb = pluggedIn ? "/setacvalueindex" : "/setdcvalueindex";
            return new List<string>
            {
                verb + " SCHEME_CURRENT SUB_PROCESSOR PERFBOOSTMODE " + p.CpuBoost,
                verb + " SCHEME_CURRENT SUB_PROCESSOR PROCTHROTTLEMAX " + p.CpuMax,
                "/setactive SCHEME_CURRENT",
            };
        }

        // Profili uygular; başarısız adımları Türkçe anahtarlarla döndürür (boşsa hepsi tamam).
        public List<string> Apply(AsusAcpi acpi, bool pluggedIn)
        {
            var p = Validated();
            var failed = new List<string>();
            if (acpi != null && acpi.IsConnected && !acpi.SetMode(p.Mode)) failed.Add("performans modu");
            var powercfg = Path.Combine(Environment.SystemDirectory, "powercfg.exe");
            foreach (var a in p.PowercfgArgs(pluggedIn))
            {
                try
                {
                    var psi = new ProcessStartInfo(powercfg, a) { UseShellExecute = false, CreateNoWindow = true };
                    using (var proc = Process.Start(psi))
                    {
                        if (!proc.WaitForExit(5000)) { try { proc.Kill(); } catch (Exception) { } failed.Add("işlemci ayarı"); break; }
                        if (proc.ExitCode != 0) { failed.Add("işlemci ayarı"); break; }
                    }
                }
                catch (Exception) { failed.Add("işlemci ayarı"); break; }
            }
            if (acpi != null && acpi.GetGpuEco() >= 0)
            {
                if (!pluggedIn && p.GpuEco && !GameRunning && acpi.GetGpuEco() == 0)
                {
                    if (acpi.SetGpuEco(true)) ecoByProfile = true; else failed.Add("GPU Eco");
                }
                else if (pluggedIn && ecoByProfile)
                {
                    if (acpi.SetGpuEco(false)) ecoByProfile = false; else failed.Add("GPU Eco");
                }
            }
            if (p.RefreshHz > 0 && Display.CurrentRate() != p.RefreshHz && Display.RefreshRates().Contains(p.RefreshHz) && Display.SetRate(p.RefreshHz) != null)
                failed.Add("ekran yenileme hızı");
            return failed;
        }
    }
}
