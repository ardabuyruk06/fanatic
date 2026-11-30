using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;

namespace Fanatic
{
    // Ana ekranın yenileme hızı (Hz). Çözünürlük değişmez, yalnızca hız.
    public static class Display
    {
        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        struct DEVMODE
        {
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string dmDeviceName;
            public short dmSpecVersion, dmDriverVersion, dmSize, dmDriverExtra;
            public int dmFields;
            public int dmPositionX, dmPositionY, dmDisplayOrientation, dmDisplayFixedOutput;
            public short dmColor, dmDuplex, dmYResolution, dmTTOption, dmCollate;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string dmFormName;
            public short dmLogPixels;
            public int dmBitsPerPel, dmPelsWidth, dmPelsHeight, dmDisplayFlags, dmDisplayFrequency;
            public int dmICMMethod, dmICMIntent, dmMediaType, dmDitherType, dmReserved1, dmReserved2, dmPanningWidth, dmPanningHeight;
        }

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        static extern bool EnumDisplaySettings(string device, int mode, ref DEVMODE dm);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        static extern int ChangeDisplaySettingsEx(string device, ref DEVMODE dm, IntPtr hwnd, int flags, IntPtr param);

        const int ENUM_CURRENT_SETTINGS = -1;
        const int DM_DISPLAYFREQUENCY = 0x400000;
        const int CDS_UPDATEREGISTRY = 1, CDS_TEST = 2;

        static DEVMODE NewMode()
        {
            var dm = new DEVMODE();
            dm.dmSize = (short)Marshal.SizeOf(typeof(DEVMODE));
            return dm;
        }

        public static int CurrentRate()
        {
            var dm = NewMode();
            return EnumDisplaySettings(null, ENUM_CURRENT_SETTINGS, ref dm) ? dm.dmDisplayFrequency : -1;
        }

        // Geçerli çözünürlükte desteklenen hızlar.
        public static List<int> RefreshRates()
        {
            var cur = NewMode();
            if (!EnumDisplaySettings(null, ENUM_CURRENT_SETTINGS, ref cur)) return new List<int>();
            var modes = new List<int[]>();
            var dm = NewMode();
            for (int i = 0; EnumDisplaySettings(null, i, ref dm); i++)
                modes.Add(new[] { dm.dmPelsWidth, dm.dmPelsHeight, dm.dmDisplayFrequency });
            return RatesFor(modes, cur.dmPelsWidth, cur.dmPelsHeight);
        }

        // modes: {genişlik, yükseklik, Hz}. 48 Hz altı (video modları) gösterilmez.
        public static List<int> RatesFor(IEnumerable<int[]> modes, int width, int height)
        {
            return modes.Where(m => m[0] == width && m[1] == height && m[2] >= 48)
                        .Select(m => m[2]).Distinct().OrderBy(f => f).ToList();
        }

        // Başarılıysa null, değilse Türkçe hata.
        public static string SetRate(int hz)
        {
            var dm = NewMode();
            if (!EnumDisplaySettings(null, ENUM_CURRENT_SETTINGS, ref dm)) return L.T("Ekran ayarları okunamadı.");
            dm.dmDisplayFrequency = hz;
            dm.dmFields = DM_DISPLAYFREQUENCY;
            if (ChangeDisplaySettingsEx(null, ref dm, IntPtr.Zero, CDS_TEST, IntPtr.Zero) != 0)
                return L.F("Ekran {0} Hz'i desteklemiyor.", hz);
            int r = ChangeDisplaySettingsEx(null, ref dm, IntPtr.Zero, CDS_UPDATEREGISTRY, IntPtr.Zero);
            return r == 0 ? null : r == 1 ? L.T("Değişiklik yeniden başlatmadan sonra geçerli olacak.") : L.F("Yenileme hızı değiştirilemedi (kod {0}).", r);
        }
    }

    public enum FanTestVerdict { Working, Stopped, Unreadable }

    public static class FanTest
    {
        public static FanTestVerdict Evaluate(IEnumerable<int> rpmSamples)
        {
            var readable = rpmSamples.Where(r => r >= 0).ToList();
            if (readable.Count == 0) return FanTestVerdict.Unreadable;
            return readable.Any(r => r > 0) ? FanTestVerdict.Working : FanTestVerdict.Stopped;
        }

        public static string Describe(FanTestVerdict v)
        {
            return v == FanTestVerdict.Working ? L.T("Çalışıyor") : v == FanTestVerdict.Stopped ? L.T("Dönmüyor (0 RPM)") : L.T("Okunamadı");
        }
    }
}
