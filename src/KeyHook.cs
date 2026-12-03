using System;
using System.Runtime.InteropServices;

namespace Fanatic
{
    // Tepki efektleri için düşük seviyeli klavye kancası.
    // Yalnızca basılan tuşun FİZİKSEL KONUMU (tarama kodu) ve zamanı ReactiveLight.State'e verilir;
    // hangi karakterin yazıldığı okunmaz, saklanmaz, hiçbir yere gönderilmez. Yalnızca tepki efekti seçiliyken açıktır.
    // Kanca, mesaj döngüsü olan UI iş parçacığında kurulmalıdır.
    public static class KeyHook
    {
        const int WH_KEYBOARD_LL = 13;
        const int WM_KEYDOWN = 0x0100, WM_SYSKEYDOWN = 0x0104;
        const int LLKHF_EXTENDED = 0x01, LLKHF_INJECTED = 0x10;

        [StructLayout(LayoutKind.Sequential)]
        struct KBDLLHOOKSTRUCT { public int vkCode, scanCode, flags, time; public IntPtr extra; }

        delegate IntPtr HookProc(int code, IntPtr wParam, IntPtr lParam);

        [DllImport("user32.dll", SetLastError = true)]
        static extern IntPtr SetWindowsHookEx(int id, HookProc proc, IntPtr hMod, uint threadId);
        [DllImport("user32.dll", SetLastError = true)]
        static extern bool UnhookWindowsHookEx(IntPtr hook);
        [DllImport("user32.dll")]
        static extern IntPtr CallNextHookEx(IntPtr hook, int code, IntPtr wParam, IntPtr lParam);
        [DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
        static extern IntPtr GetModuleHandle(string name);

        static IntPtr hook = IntPtr.Zero;
        static readonly HookProc proc = Callback;   // GC toplamasın diye alan olarak tutulur
        static readonly bool[] down = new bool[0x200];

        public static bool IsActive { get { return hook != IntPtr.Zero; } }

        public static bool Start()
        {
            if (hook != IntPtr.Zero) return true;
            hook = SetWindowsHookEx(WH_KEYBOARD_LL, proc, GetModuleHandle(null), 0);
            return hook != IntPtr.Zero;
        }

        public static void Stop()
        {
            if (hook == IntPtr.Zero) return;
            UnhookWindowsHookEx(hook);
            hook = IntPtr.Zero;
            Array.Clear(down, 0, down.Length);
            ReactiveLight.State.ReleaseAll();
        }

        static IntPtr Callback(int code, IntPtr wParam, IntPtr lParam)
        {
            try
            {
                if (code >= 0)
                {
                    var k = (KBDLLHOOKSTRUCT)Marshal.PtrToStructure(lParam, typeof(KBDLLHOOKSTRUCT));
                    bool extended = (k.flags & LLKHF_EXTENDED) != 0;
                    int idx = (k.scanCode & 0xFF) | (extended ? 0x100 : 0);
                    int msg = wParam.ToInt32();
                    if ((k.flags & LLKHF_INJECTED) == 0)
                    {
                        if (msg == WM_KEYDOWN || msg == WM_SYSKEYDOWN)
                        {
                            // Basılı tutunca gelen tekrarları sayma: yalnızca ilk basış.
                            if (!down[idx]) ReactiveLight.State.Press(k.scanCode & 0xFF, extended, ReactiveLight.Now());
                            down[idx] = true;
                        }
                        else
                        {
                            if (down[idx]) ReactiveLight.State.Release(ReactiveLight.Now());
                            down[idx] = false;
                        }
                    }
                }
            }
            catch (Exception) { }
            return CallNextHookEx(hook, code, wParam, lParam);
        }
    }
}
