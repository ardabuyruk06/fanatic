using System;
using Microsoft.Win32;

namespace Fanatic
{
    // "Windows ile başlat": yalnızca bu kullanıcının Run anahtarı (yönetici izni gerekmez).
    public static class AutoStart
    {
        const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
        const string Name = "Fanatic";

        public static string Command(string exePath)
        {
            return "\"" + exePath + "\" --tray";
        }

        public static bool IsEnabled()
        {
            try
            {
                using (var k = Registry.CurrentUser.OpenSubKey(RunKey))
                    return k != null && k.GetValue(Name) != null;
            }
            catch (Exception) { return false; }
        }

        public static string StoredCommand()
        {
            try
            {
                using (var k = Registry.CurrentUser.OpenSubKey(RunKey))
                    return k == null ? null : k.GetValue(Name) as string;
            }
            catch (Exception) { return null; }
        }

        // Başarılıysa null, değilse Türkçe hata.
        public static string Set(bool enabled, string exePath)
        {
            try
            {
                using (var k = Registry.CurrentUser.CreateSubKey(RunKey))
                {
                    if (enabled) k.SetValue(Name, Command(exePath));
                    else if (k.GetValue(Name) != null) k.DeleteValue(Name);
                }
                return null;
            }
            catch (Exception e) { return L.F("Başlangıç ayarı değiştirilemedi: {0}", e.Message); }
        }
    }
}
