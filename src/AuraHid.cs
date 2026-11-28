using System;
using System.Drawing;
using System.Linq;
using System.Runtime.InteropServices;

namespace Fanatic
{
    // ROG / Strix / Zephyrus klavyeleri: ASUS Aura USB HID aygıtı.
    // Protokol G-Helper'dan (seerge/g-helper, app/USB/AsusHid.cs ve app/USB/Aura.cs). Bu makinede (TUF) denenemedi.
    public class AuraHidLight : IKeyboardLight, IDisposable
    {
        // Kaynak: AsusHid.cs  ASUS_ID = 0x0b05, AURA_ID = 0x5d
        public const ushort AsusVid = 0x0B05;
        public const byte AuraReportId = 0x5D;

        // Kaynak: AsusHid.cs MAIN_AURA_PIDS (yinelenen 0x1854 bir kez) + REAR_LIGHT_PIDS 0x18c6 hariç (arka ışık, klavye değil).
        public static readonly ushort[] AuraPids =
        {
            0x1a30, 0x1854, 0x1869, 0x1866, 0x19b6, 0x1822, 0x1837, 0x184a, 0x183d, 0x8502, 0x1807, 0x17e0,
            0x1abe, 0x1b4c, 0x1b6e, 0x1b2c, 0x8854, 0x1ce7, 0x1ce6, 0x1bf2, 0x1bf3, 0x1cd7, 0x1cd8, 0x4b42
        };

        // Kaynak: Aura.cs  MESSAGE_SET = { AURA_ID, 0xb5, 0, 0, 0 }, MESSAGE_APPLY = { AURA_ID, 0xb4 }
        public static readonly byte[] MessageSet = { AuraReportId, 0xb5, 0, 0, 0 };
        public static readonly byte[] MessageApply = { AuraReportId, 0xb4 };

        IntPtr handle = IntPtr.Zero;
        int featureLen, outputLen;
        readonly object sync = new object();

        public AuraHidLight()
        {
            try { Open(); } catch { Close(); }
        }

        public string Name { get { return "ROG Aura (USB)"; } }
        public bool Tested { get { return false; } }
        public bool IsAvailable { get { lock (sync) { return Valid(handle); } } }

        // 17 baytlık efekt mesajı. Kaynak: Aura.cs AuraMessage(mode, color, color2, speed):
        // [0]=0x5d [1]=0xb3 [2]=bölge 0 [3]=mod [4..6]=R,G,B [7]=hız baytı [8]=yön 0
        // [9]=rastgele renk bayrağı (renk siyahsa 0xff, Nefes'te 0x01, aksi 0x00) [10..12]=ikinci renk, [13..16]=0.
        public static byte[] Message(int mode, Color c, Color c2, byte speedByte)
        {
            var m = new byte[17];
            m[0] = AuraReportId;
            m[1] = 0xb3;
            m[2] = 0x00;
            m[3] = (byte)mode;
            m[4] = c.R; m[5] = c.G; m[6] = c.B;
            m[7] = speedByte;
            m[8] = 0x00;
            m[9] = (c.R == 0 && c.G == 0 && c.B == 0) ? (byte)0xff : (mode == AuraModes.Breathe ? (byte)0x01 : (byte)0x00);
            m[10] = c2.R; m[11] = c2.G; m[12] = c2.B;
            return m;
        }

        // Tek renk: G-Helper ApplyDirect()'in "direct RGB yok" dalı, her Aura klavyede çalışan yol:
        // SetFeatureAura(AuraMessage(AuraStatic, color, color, 0xeb)); SetFeatureAura(MESSAGE_SET);  (MESSAGE_APPLY yok = kaydetmez)
        // (Strix'e özgü 0xBC bölge/tuş paketleri modele bağlı olduğundan kullanılmadı.)
        public bool SetColor(Color c)
        {
            lock (sync)
            {
                if (!Valid(handle)) return false;
                return SetFeature(Message(AuraModes.Static, c, c, 0xeb)) && SetFeature(MessageSet);
            }
        }

        // Donanım efekti: G-Helper ApplyAura(): AsusHid.Write([AuraMessage(Mode, c1, c2, speed), MESSAGE_SET, MESSAGE_APPLY]).
        // G-Helper burada çıkış raporu (WriteFile) kullanır; aygıtın çıkış raporu yoksa/başarısızsa özellik raporuna düşülür.
        public bool SetHardwareMode(int mode, Color c, int speed)
        {
            lock (sync)
            {
                if (!Valid(handle)) return false;
                var msgs = new[] { Message(mode, c, c, AuraModes.SpeedByte(speed)), MessageSet, MessageApply };
                bool ok = true;
                foreach (var m in msgs) ok &= (Write(m) || SetFeature(m));
                return ok;
            }
        }

        public void Dispose() { Close(); }

        void Close()
        {
            lock (sync)
            {
                if (Valid(handle)) { try { CloseHandle(handle); } catch { } }
                handle = IntPtr.Zero;
            }
        }

        static bool Valid(IntPtr h) { return h != IntPtr.Zero && h != new IntPtr(-1); }

        static byte[] Pad(byte[] data, int len)
        {
            var b = new byte[Math.Max(len, data.Length)];
            Array.Copy(data, b, data.Length);
            return b;
        }

        bool SetFeature(byte[] data)
        {
            if (featureLen <= 0) return false;
            try { var b = Pad(data, featureLen); return HidD_SetFeature(handle, b, b.Length); }
            catch { return false; }
        }

        bool Write(byte[] data)
        {
            if (outputLen <= 0) return false;
            try
            {
                var b = Pad(data, outputLen);
                uint written;
                return WriteFile(handle, b, (uint)b.Length, out written, IntPtr.Zero) && written == b.Length;
            }
            catch { return false; }
        }

        // ---- Aygıt bulma ----
        // Filtre: VID 0x0B05 + G-Helper PID listesi (yazma erişimi açmadan, 0 erişimle okunur), sonra
        // özellik raporu 0x5d'yi bildiren ve üretici tanımlı usage page'e (>= 0xFF00; Aura koleksiyonu 0xFF31) sahip koleksiyon.
        // G-Helper FindDevices(): ProductID listede && GetMaxFeatureReportLength() > 0 && TryGetReport(Feature, 0x5d).
        // Usage page koşulu G-Helper'da yok; ek güvenlik için eklendi. Hiçbir aşamada başka aygıta veri gönderilmez.
        void Open()
        {
            Guid hidGuid;
            HidD_GetHidGuid(out hidGuid);
            IntPtr set = SetupDiGetClassDevs(ref hidGuid, IntPtr.Zero, IntPtr.Zero, DIGCF_PRESENT | DIGCF_DEVICEINTERFACE);
            if (!Valid(set)) return;
            try
            {
                for (uint i = 0; i < 512; i++)
                {
                    var ifd = new SP_DEVICE_INTERFACE_DATA();
                    ifd.cbSize = Marshal.SizeOf(typeof(SP_DEVICE_INTERFACE_DATA));
                    if (!SetupDiEnumDeviceInterfaces(set, IntPtr.Zero, ref hidGuid, i, ref ifd)) break;
                    string path = InterfacePath(set, ref ifd);
                    if (path == null) continue;
                    int fl, ol;
                    if (!Matches(path, out fl, out ol)) continue;
                    IntPtr h = CreateFile(path, GENERIC_READ | GENERIC_WRITE, FILE_SHARE_READ | FILE_SHARE_WRITE,
                                          IntPtr.Zero, OPEN_EXISTING, 0, IntPtr.Zero);
                    if (!Valid(h)) continue;
                    lock (sync) { handle = h; featureLen = fl; outputLen = ol; }
                    return;
                }
            }
            finally { SetupDiDestroyDeviceInfoList(set); }
        }

        static string InterfacePath(IntPtr set, ref SP_DEVICE_INTERFACE_DATA ifd)
        {
            uint required;
            SetupDiGetDeviceInterfaceDetail(set, ref ifd, IntPtr.Zero, 0, out required, IntPtr.Zero);
            if (required == 0 || required > 4096) return null;
            IntPtr buf = Marshal.AllocHGlobal((int)required);
            try
            {
                // SP_DEVICE_INTERFACE_DETAIL_DATA_W.cbSize: x64'te 8, x86'da 6.
                Marshal.WriteInt32(buf, IntPtr.Size == 8 ? 8 : 6);
                if (!SetupDiGetDeviceInterfaceDetail(set, ref ifd, buf, required, out required, IntPtr.Zero)) return null;
                return Marshal.PtrToStringUni(new IntPtr(buf.ToInt64() + 4));
            }
            finally { Marshal.FreeHGlobal(buf); }
        }

        static bool Matches(string path, out int featureLen, out int outputLen)
        {
            featureLen = 0; outputLen = 0;
            // 0 erişim: yalnızca öznitelik/tanımlayıcı okunur, veri gönderilemez.
            IntPtr h = CreateFile(path, 0, FILE_SHARE_READ | FILE_SHARE_WRITE, IntPtr.Zero, OPEN_EXISTING, 0, IntPtr.Zero);
            if (!Valid(h)) return false;
            IntPtr pre = IntPtr.Zero;
            try
            {
                var attr = new HIDD_ATTRIBUTES();
                attr.Size = Marshal.SizeOf(typeof(HIDD_ATTRIBUTES));
                if (!HidD_GetAttributes(h, ref attr)) return false;
                if (attr.VendorID != AsusVid || !AuraPids.Contains(attr.ProductID)) return false;

                if (!HidD_GetPreparsedData(h, out pre)) return false;
                HIDP_CAPS caps;
                if (HidP_GetCaps(pre, out caps) != HIDP_STATUS_SUCCESS) return false;
                if (caps.UsagePage < 0xFF00) return false;
                if (caps.FeatureReportByteLength < 17) return false;   // 17 baytlık AuraMessage sığmalı
                if (!HasFeatureReport(pre, caps, AuraReportId)) return false;
                featureLen = caps.FeatureReportByteLength;
                outputLen = caps.OutputReportByteLength;
                return true;
            }
            catch { return false; }
            finally
            {
                if (pre != IntPtr.Zero) HidD_FreePreparsedData(pre);
                CloseHandle(h);
            }
        }

        // HIDP_VALUE_CAPS ve HIDP_BUTTON_CAPS 72 bayt; ReportID her ikisinde de 2. baytta.
        const int CapsSize = 72, CapsReportIdOffset = 2;

        static bool HasFeatureReport(IntPtr pre, HIDP_CAPS caps, byte id)
        {
            return ScanCaps(pre, caps.NumberFeatureValueCaps, false, id) || ScanCaps(pre, caps.NumberFeatureButtonCaps, true, id);
        }

        static bool ScanCaps(IntPtr pre, ushort count, bool buttons, byte id)
        {
            if (count == 0) return false;
            IntPtr buf = Marshal.AllocHGlobal(CapsSize * count);
            try
            {
                ushort n = count;
                int st = buttons ? HidP_GetButtonCaps(HidP_Feature, buf, ref n, pre) : HidP_GetValueCaps(HidP_Feature, buf, ref n, pre);
                if (st != HIDP_STATUS_SUCCESS) return false;
                for (int i = 0; i < n && i < count; i++)
                    if (Marshal.ReadByte(buf, i * CapsSize + CapsReportIdOffset) == id) return true;
                return false;
            }
            finally { Marshal.FreeHGlobal(buf); }
        }

        // ---- P/Invoke ----
        const uint DIGCF_PRESENT = 0x02, DIGCF_DEVICEINTERFACE = 0x10;
        const uint GENERIC_READ = 0x80000000, GENERIC_WRITE = 0x40000000;
        const uint FILE_SHARE_READ = 1, FILE_SHARE_WRITE = 2, OPEN_EXISTING = 3;
        const int HIDP_STATUS_SUCCESS = 0x00110000;
        const int HidP_Feature = 2;

        [StructLayout(LayoutKind.Sequential)]
        struct SP_DEVICE_INTERFACE_DATA
        {
            public int cbSize;
            public Guid InterfaceClassGuid;
            public int Flags;
            public IntPtr Reserved;
        }

        [StructLayout(LayoutKind.Sequential)]
        struct HIDD_ATTRIBUTES
        {
            public int Size;
            public ushort VendorID;
            public ushort ProductID;
            public ushort VersionNumber;
        }

        [StructLayout(LayoutKind.Sequential)]
        struct HIDP_CAPS
        {
            public ushort Usage;
            public ushort UsagePage;
            public ushort InputReportByteLength;
            public ushort OutputReportByteLength;
            public ushort FeatureReportByteLength;
            [MarshalAs(UnmanagedType.ByValArray, SizeConst = 17)]
            public ushort[] Reserved;
            public ushort NumberLinkCollectionNodes;
            public ushort NumberInputButtonCaps;
            public ushort NumberInputValueCaps;
            public ushort NumberInputDataIndices;
            public ushort NumberOutputButtonCaps;
            public ushort NumberOutputValueCaps;
            public ushort NumberOutputDataIndices;
            public ushort NumberFeatureButtonCaps;
            public ushort NumberFeatureValueCaps;
            public ushort NumberFeatureDataIndices;
        }

        [DllImport("hid.dll")]
        static extern void HidD_GetHidGuid(out Guid guid);

        [DllImport("hid.dll", SetLastError = true)]
        static extern bool HidD_GetAttributes(IntPtr h, ref HIDD_ATTRIBUTES attr);

        [DllImport("hid.dll", SetLastError = true)]
        static extern bool HidD_GetPreparsedData(IntPtr h, out IntPtr preparsed);

        [DllImport("hid.dll")]
        static extern bool HidD_FreePreparsedData(IntPtr preparsed);

        [DllImport("hid.dll")]
        static extern int HidP_GetCaps(IntPtr preparsed, out HIDP_CAPS caps);

        [DllImport("hid.dll")]
        static extern int HidP_GetValueCaps(int reportType, IntPtr caps, ref ushort length, IntPtr preparsed);

        [DllImport("hid.dll")]
        static extern int HidP_GetButtonCaps(int reportType, IntPtr caps, ref ushort length, IntPtr preparsed);

        [DllImport("hid.dll", SetLastError = true)]
        static extern bool HidD_SetFeature(IntPtr h, byte[] buffer, int length);

        [DllImport("setupapi.dll", SetLastError = true, CharSet = CharSet.Unicode)]
        static extern IntPtr SetupDiGetClassDevs(ref Guid classGuid, IntPtr enumerator, IntPtr parent, uint flags);

        [DllImport("setupapi.dll", SetLastError = true)]
        static extern bool SetupDiEnumDeviceInterfaces(IntPtr set, IntPtr devInfo, ref Guid guid, uint index, ref SP_DEVICE_INTERFACE_DATA data);

        [DllImport("setupapi.dll", SetLastError = true, CharSet = CharSet.Unicode)]
        static extern bool SetupDiGetDeviceInterfaceDetail(IntPtr set, ref SP_DEVICE_INTERFACE_DATA data, IntPtr detail, uint detailSize, out uint required, IntPtr devInfo);

        [DllImport("setupapi.dll", SetLastError = true)]
        static extern bool SetupDiDestroyDeviceInfoList(IntPtr set);

        [DllImport("kernel32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
        static extern IntPtr CreateFile(string name, uint access, uint share, IntPtr security, uint creation, uint flags, IntPtr template);

        [DllImport("kernel32.dll", SetLastError = true)]
        static extern bool WriteFile(IntPtr h, byte[] buffer, uint count, out uint written, IntPtr overlapped);

        [DllImport("kernel32.dll", SetLastError = true)]
        static extern bool CloseHandle(IntPtr h);
    }
}
