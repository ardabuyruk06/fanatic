using System;
using System.Runtime.InteropServices;

namespace Fanatic
{
    // ASUS BIOS'una (ATKACPI sürücüsü) konuşan ince katman. G-Helper ile aynı arayüz ve aynı paket düzeni.
    public class AsusAcpi : IDisposable
    {
        const string DefaultDevice = @"\\.\ATKACPI";
        const uint ControlCode = 0x0022240C;
        const uint DSTS = 0x53545344;
        const uint DEVS = 0x53564544;

        public const uint CPU_Fan = 0x00110013;
        public const uint GPU_Fan = 0x00110014;
        public const uint PerformanceMode = 0x00120075;
        public const uint DevsCPUFanCurve = 0x00110024;
        public const uint DevsGPUFanCurve = 0x00110025;

        public const int ModeBalanced = 0, ModeTurbo = 1, ModeSilent = 2;

        public const uint BatteryLimitId = 0x00120057;   // şarj sınırı (%)
        public const uint PanelOverdrive = 0x00050019;   // ekran overdrive (0/1)
        public const uint KeyboardLight = 0x00050021;
        public const uint GpuEco = 0x00090020;           // 1 = Eco (ekran kartı kapalı)    // klavye ışığı (0x80 | 0..3)

        const uint GENERIC_READ = 0x80000000, GENERIC_WRITE = 0x40000000;
        const uint FILE_SHARE_READ = 1, FILE_SHARE_WRITE = 2, OPEN_EXISTING = 3;

        [DllImport("kernel32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
        static extern IntPtr CreateFile(string name, uint access, uint share, IntPtr security, uint creation, uint flags, IntPtr template);

        [DllImport("kernel32.dll", SetLastError = true)]
        static extern bool DeviceIoControl(IntPtr h, uint code, byte[] inBuf, uint inSize, byte[] outBuf, uint outSize, out uint returned, IntPtr overlapped);

        [DllImport("kernel32.dll", SetLastError = true)]
        static extern bool CloseHandle(IntPtr h);

        IntPtr handle;

        public AsusAcpi() : this(DefaultDevice) { }

        public AsusAcpi(string devicePath)
        {
            handle = CreateFile(devicePath, GENERIC_READ | GENERIC_WRITE, FILE_SHARE_READ | FILE_SHARE_WRITE,
                                IntPtr.Zero, OPEN_EXISTING, 0, IntPtr.Zero);
        }

        public bool IsConnected { get { return handle != IntPtr.Zero && handle != new IntPtr(-1); } }

        readonly object sync = new object();

        byte[] CallMethod(uint methodId, byte[] args)
        {
            lock (sync)
            {
                if (!IsConnected) return null;
                return CallMethodUnlocked(methodId, args);
            }
        }

        byte[] CallMethodUnlocked(uint methodId, byte[] args)
        {
            var buf = new byte[8 + args.Length];
            BitConverter.GetBytes(methodId).CopyTo(buf, 0);
            BitConverter.GetBytes((uint)args.Length).CopyTo(buf, 4);
            Array.Copy(args, 0, buf, 8, args.Length);
            var outBuf = new byte[16];
            uint returned;
            if (!DeviceIoControl(handle, ControlCode, buf, (uint)buf.Length, outBuf, (uint)outBuf.Length, out returned, IntPtr.Zero))
                return null;
            return outBuf;
        }

        public int DeviceGet(uint id)
        {
            if (!IsConnected) return -1;
            var args = new byte[8];
            BitConverter.GetBytes(id).CopyTo(args, 0);
            var r = CallMethod(DSTS, args);
            if (r == null) return -1;
            return BitConverter.ToInt32(r, 0) - 65536;
        }

        public int DeviceSet(uint id, int value)
        {
            if (!IsConnected) return -1;
            var args = new byte[8];
            BitConverter.GetBytes(id).CopyTo(args, 0);
            BitConverter.GetBytes((uint)value).CopyTo(args, 4);
            var r = CallMethod(DEVS, args);
            return r == null ? -1 : BitConverter.ToInt32(r, 0);
        }

        public int DeviceSet(uint id, byte[] data)
        {
            if (!IsConnected) return -1;
            var args = new byte[4 + data.Length];
            BitConverter.GetBytes(id).CopyTo(args, 0);
            data.CopyTo(args, 4);
            var r = CallMethod(DEVS, args);
            return r == null ? -1 : BitConverter.ToInt32(r, 0);
        }

        public byte[] DeviceGetBuffer(uint id, uint arg)
        {
            if (!IsConnected) return new byte[16];
            var args = new byte[8];
            BitConverter.GetBytes(id).CopyTo(args, 0);
            BitConverter.GetBytes(arg).CopyTo(args, 4);
            return CallMethod(DSTS, args) ?? new byte[16];
        }

        public int GetFanRpm(bool gpu)
        {
            if (!IsConnected) return -1;
            return FanCurve.RawToRpm(DeviceGet(gpu ? GPU_Fan : CPU_Fan));
        }

        // Eğri aygıtı DSTS'de durum değil 16 baytlık varsayılan eğriyi döndürür (G-Helper, Linux asus-wmi).
        // Geçerli bir eğri gelmiyorsa (FX506HC/BIOS 316: tamamen sıfır) BIOS özel eğriyi desteklemiyor.
        public bool SupportsFanCurves
        {
            get { return IsConnected && FanCurve.IsValid(DeviceGetBuffer(DevsCPUFanCurve, 0)); }
        }

        // Durum aygıtları (mod, batarya, overdrive, klavye) için DSTS'deki 0x00010000 "var" biti.
        // 0xFFFFFFFE / 0xFFFFFFFF ASUS'ta "desteklenmiyor" demektir.
        public static bool IsPresent(int deviceGetValue)
        {
            int raw = deviceGetValue + 65536;
            if (deviceGetValue == -1 || raw == -1 || raw == -2) return false;
            return (raw & 0x00010000) != 0;
        }

        public bool Supports(uint id) { return IsConnected && IsPresent(DeviceGet(id)); }

        public static int ClampBatteryLimit(int pct) { return Math.Max(40, Math.Min(100, pct)); }

        public bool SetBatteryLimit(int pct) { return DeviceSet(BatteryLimitId, ClampBatteryLimit(pct)) == 1; }

        // Overdrive: 1 açık, 0 kapalı, -1 okunamadı.
        public int GetOverdrive()
        {
            int v = DeviceGet(PanelOverdrive);
            return IsPresent(v) ? ((v + 65536) & 1) : -1;
        }

        public bool SetOverdrive(bool on) { return DeviceSet(PanelOverdrive, on ? 1 : 0) == 1; }

        // GPU Eco: 1 açık, 0 kapalı, -1 desteklenmiyor
        public int GetGpuEco()
        {
            int v = DeviceGet(GpuEco);
            return IsPresent(v) ? ((v + 65536) & 1) : -1;
        }

        public bool SetGpuEco(bool on) { return DeviceSet(GpuEco, on ? 1 : 0) == 1; }

        public static int KeyboardValue(int level) { return 0x80 | Math.Max(0, Math.Min(3, level)); }

        public bool SetKeyboardLevel(int level) { return DeviceSet(KeyboardLight, KeyboardValue(level)) == 1; }

        public bool SetMode(int mode)
        {
            return DeviceSet(PerformanceMode, mode) == 1;
        }

        // BIOS'un o mod için varsayılan eğrisi. Geçersizse null.
        public FanCurve GetDefaultCurve(bool gpu, int mode)
        {
            if (!IsConnected) return null;
            // ASUS'ta bu çağrıda Turbo (1) ile Sessiz (2) yer değiştirmiş.
            uint arg = (uint)(mode == 1 ? 2 : mode == 2 ? 1 : mode);
            var b = DeviceGetBuffer(gpu ? DevsGPUFanCurve : DevsCPUFanCurve, arg);
            return FanCurve.IsValid(b) ? FanCurve.FromBytes(b) : null;
        }

        public bool SetCurve(bool gpu, FanCurve c)
        {
            if (!IsConnected) return false;
            return DeviceSet(gpu ? DevsGPUFanCurve : DevsCPUFanCurve, c.ForBios().ToBytes()) == 1;
        }

        public void Dispose()
        {
            lock (sync)
            {
                if (IsConnected) CloseHandle(handle);
                handle = IntPtr.Zero;
            }
        }
    }
}
