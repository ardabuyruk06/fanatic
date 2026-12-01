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
        public bool FirstRunDone;
        public string RgbEffect;       // seçilen ışık efektinin kimliği; null = hiç seçilmedi
        public int RgbPrimary;         // ARGB
        public int RgbSecondary;
        public double RgbSpeed;
        public bool PowerAuto;
        public bool GameDetect;            // oyun açılınca Turbo
        public bool TempAlert = true;      // uzun süre çok sıcaksa uyar
        public string[] GameList;          // her zaman oyun sayılacak exe adları            // prize takınca / çıkarınca profili kendiliğinden uygula
        public PowerProfile PowerAc;      // prizde
        public PowerProfile PowerDc;      // pilde       // 0 = hiç ayarlanmadı, aksi halde 40..100   // elle girilen model; null = otomatik
        public string Language;        // arayüz dili: "en" ya da "tr"; null/geçersiz -> "en"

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
                return new Settings { Language = "en" };
            }
            if (s.Language != "en" && s.Language != "tr") s.Language = "en";
            if (s.Mode < 0 || s.Mode > 2) s.Mode = AsusAcpi.ModeTurbo;
            if (s.ModelOverride != null && SystemInfo.NormalizeModel(s.ModelOverride) != s.ModelOverride) s.ModelOverride = null;
            if (s.BatteryLimit != 0 && (s.BatteryLimit < 40 || s.BatteryLimit > 100)) s.BatteryLimit = 0;
            if (s.RgbEffect != null && Lights.Find(s.RgbEffect) == null) s.RgbEffect = null;
            if (s.RgbSpeed != 0 && (double.IsNaN(s.RgbSpeed) || s.RgbSpeed < 0.25 || s.RgbSpeed > 3)) s.RgbSpeed = 1;
            if (s.PowerAc != null) s.PowerAc = s.PowerAc.Validated();
            if (s.PowerDc != null) s.PowerDc = s.PowerDc.Validated();
            if (!ValidCurve(s.CpuCurve)) s.CpuCurve = null;
            if (!ValidCurve(s.GpuCurve)) s.GpuCurve = null;
            return s;
        }

        static bool ValidCurve(int[] c)
        {
            return c != null && c.Length == 16 && c.All(v => v >= 0 && v <= 255)
                && FanCurve.IsValid(c.Select(v => (byte)v).ToArray());
        }

        static readonly object SaveLock = new object();

        // Önce geçici dosyaya yazar, sonra yerine koyar: yarım yazılmış ayar dosyası oluşmaz.
        public void Save(string path)
        {
            lock (SaveLock)
            {
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                var tmp = path + ".tmp";
                File.WriteAllText(tmp, new JavaScriptSerializer().Serialize(this));
                if (File.Exists(path)) File.Replace(tmp, path, null);
                else File.Move(tmp, path);
            }
        }
    }
}
