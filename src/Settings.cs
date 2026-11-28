using System;
using System.IO;
using System.Linq;
using System.Web.Script.Serialization;

namespace Fanatic
{
    public class Settings
    {
        public int Mode = AsusAcpi.ModeTurbo;
        public int[] CpuCurve;
        public int[] GpuCurve;
        public string ModelOverride;
        public int BatteryLimit;
        public string[] SeenUpdates;   // bildirilmiş/görülmüş güncellemeler; null = hiç kontrol edilmedi
        public bool FirstRunDone;       // 0 = hiç ayarlanmadı, aksi halde 40..100   // elle girilen model; null = otomatik

        public static string DefaultPath()
        {
            return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Fanatic", "ayarlar.json");
        }

        public static Settings Load(string path)
        {
            Settings s;
            try
            {
                s = new JavaScriptSerializer().Deserialize<Settings>(File.ReadAllText(path)) ?? new Settings();
            }
            catch (Exception)
            {
                return new Settings();
            }
            if (s.Mode < 0 || s.Mode > 2) s.Mode = AsusAcpi.ModeTurbo;
            if (s.ModelOverride != null && SystemInfo.NormalizeModel(s.ModelOverride) != s.ModelOverride) s.ModelOverride = null;
            if (s.BatteryLimit != 0 && (s.BatteryLimit < 40 || s.BatteryLimit > 100)) s.BatteryLimit = 0;
            if (!ValidCurve(s.CpuCurve)) s.CpuCurve = null;
            if (!ValidCurve(s.GpuCurve)) s.GpuCurve = null;
            return s;
        }

        static bool ValidCurve(int[] c)
        {
            return c != null && c.Length == 16 && c.All(v => v >= 0 && v <= 255)
                && FanCurve.IsValid(c.Select(v => (byte)v).ToArray());
        }

        public void Save(string path)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            File.WriteAllText(path, new JavaScriptSerializer().Serialize(this));
        }
    }
}
