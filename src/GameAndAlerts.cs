using System;
using System.Diagnostics;
using System.Linq;
using System.Runtime.InteropServices;

namespace Fanatic
{
    // Ön plandaki tam ekran uygulamayı oyun sayar (tarayıcı, video oynatıcı vb. hariç) ya da kullanıcı listesindekileri.
    public static class GameDetector
    {
        [DllImport("shell32.dll")] static extern int SHQueryUserNotificationState(out int state);
        [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
        [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr hwnd, out uint pid);

        public static readonly string[] NonGames =
        {
            "explorer", "chrome", "msedge", "firefox", "opera", "brave", "vlc", "mpc-hc", "mpc-hc64", "wmplayer",
            "PotPlayer", "PotPlayerMini64", "POWERPNT", "Fanatic", "ApplicationFrameHost", "SearchHost", "ShellExperienceHost", "LockApp",
        };

        static string Clean(string name)
        {
            name = (name ?? "").Trim();
            return name.EndsWith(".exe", StringComparison.OrdinalIgnoreCase) ? name.Substring(0, name.Length - 4) : name;
        }

        public static bool IsGame(int qunsState, string processName, string[] userList)
        {
            var name = Clean(processName);
            if (name == "") return false;
            if (userList != null && userList.Any(u => string.Equals(Clean(u), name, StringComparison.OrdinalIgnoreCase))) return true;
            // 3: Direct3D tam ekran, 2: tam ekran (sunum / kenarlıksız)
            return (qunsState == 3 || qunsState == 2) && !NonGames.Any(n => string.Equals(n, name, StringComparison.OrdinalIgnoreCase));
        }

        public static int QueryState()
        {
            try { int s; return SHQueryUserNotificationState(out s) == 0 ? s : 0; }
            catch (Exception) { return 0; }
        }

        public static string ForegroundProcessName()
        {
            try
            {
                uint pid;
                GetWindowThreadProcessId(GetForegroundWindow(), out pid);
                using (var p = Process.GetProcessById((int)pid)) return p.ProcessName;
            }
            catch (Exception) { return ""; }
        }
    }

    // İşlemci ya da ekran kartı belirli bir süre sınırın üstünde kalırsa bir kez uyarır, sonra bir süre susar.
    public class TempAlert
    {
        readonly int cpuLimit, gpuLimit;
        readonly double hold, cooldown;
        double cpuSince = double.NaN, gpuSince = double.NaN, lastAlert = double.NegativeInfinity;

        public TempAlert(int cpuLimit, int gpuLimit, double holdSeconds, double cooldownSeconds)
        {
            this.cpuLimit = cpuLimit; this.gpuLimit = gpuLimit; hold = holdSeconds; cooldown = cooldownSeconds;
        }

        public string Feed(int cpuT, int gpuT, double now)
        {
            if (cpuT >= 0 && cpuT >= cpuLimit) { if (double.IsNaN(cpuSince)) cpuSince = now; } else cpuSince = double.NaN;
            if (gpuT >= 0 && gpuT >= gpuLimit) { if (double.IsNaN(gpuSince)) gpuSince = now; } else gpuSince = double.NaN;
            if (now < lastAlert + cooldown) return null;
            if (!double.IsNaN(cpuSince) && now - cpuSince >= hold)
            {
                lastAlert = now;
                return L.F("İşlemci {0} sn'dir {1} °C üstünde. Turbo moda geçmek ve laptopu düz, sert bir yüzeye koymak yardımcı olur.", (int)hold, cpuLimit);
            }
            if (!double.IsNaN(gpuSince) && now - gpuSince >= hold)
            {
                lastAlert = now;
                return L.F("Ekran kartı {0} sn'dir {1} °C üstünde. Turbo moda geçmek ve laptopu düz, sert bir yüzeye koymak yardımcı olur.", (int)hold, gpuLimit);
            }
            return null;
        }
    }

    // Program tepsideyken de çalışan kısayol: Ctrl+Alt+F performans modunu değiştirir.
    public static class HotKeys
    {
        [DllImport("user32.dll")] static extern bool RegisterHotKey(IntPtr hwnd, int id, uint mods, uint vk);
        [DllImport("user32.dll")] static extern bool UnregisterHotKey(IntPtr hwnd, int id);

        public const int WM_HOTKEY = 0x0312;
        public const int ModeCycleId = 0xF0A1;

        public static bool RegisterModeCycle(IntPtr hwnd) { return RegisterHotKey(hwnd, ModeCycleId, 0x2 | 0x1 | 0x4000, 0x46); }
        public static void Unregister(IntPtr hwnd) { UnregisterHotKey(hwnd, ModeCycleId); UnregisterLightKeys(hwnd); }

        // İsteğe bağlı: Ctrl+Alt+→ / Ctrl+Alt+← ışık modunu değiştirir (MOD_NOREPEAT).
        public const int LightNextId = 0xF0A2, LightPrevId = 0xF0A3;

        public static bool RegisterLightKeys(IntPtr hwnd)
        {
            bool next = RegisterHotKey(hwnd, LightNextId, 0x2 | 0x1 | 0x4000, 0x27);
            bool prev = RegisterHotKey(hwnd, LightPrevId, 0x2 | 0x1 | 0x4000, 0x25);
            if (next && prev) return true;
            UnregisterLightKeys(hwnd);
            return false;
        }

        public static void UnregisterLightKeys(IntPtr hwnd)
        {
            UnregisterHotKey(hwnd, LightNextId);
            UnregisterHotKey(hwnd, LightPrevId);
        }

        // Sessiz (2) -> Dengeli (0) -> Turbo (1) -> Sessiz
        public static int NextMode(int current)
        {
            return current == 2 ? 0 : current == 0 ? 1 : current == 1 ? 2 : 0;
        }
    }
}
