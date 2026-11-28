using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Management;
using System.Text.RegularExpressions;

namespace Fanatic
{
    public static class SystemInfo
    {
        // "ASUS TUF Gaming F15 FX506HC_FX506HC" -> "FX506HC"
        public static string ParseModel(string wmiModel)
        {
            if (string.IsNullOrWhiteSpace(wmiModel)) return "";
            var last = wmiModel.Trim().Split(' ').Last();
            return last.Split('_')[0];
        }

        // "FX506HC.311" -> 311
        public static int ParseBiosVersion(string smbios)
        {
            if (string.IsNullOrEmpty(smbios)) return -1;
            var m = Regex.Match(smbios, @"\.(\d+)\s*$");
            int v;
            return m.Success && int.TryParse(m.Groups[1].Value, out v) ? v : -1;
        }

        // Kullanıcının elle girdiği model: harf ve rakam, en fazla 20 karakter; "_" sonrası atılır. Geçersizse "".
        public static string NormalizeModel(string input)
        {
            if (string.IsNullOrWhiteSpace(input)) return "";
            var m = input.Trim().Split('_')[0].ToUpperInvariant();
            return Regex.IsMatch(m, "^[A-Z0-9]{2,20}$") ? m : "";
        }

        public static string ReadModel()
        {
            return ParseModel(ReadWmi("Win32_ComputerSystem", "Model"));
        }

        public static string ReadBiosRaw()
        {
            return ReadWmi("Win32_BIOS", "SMBIOSBIOSVersion");
        }

        public static string ReadWmi(string cls, string prop)
        {
            try
            {
                using (var s = new ManagementObjectSearcher("SELECT " + prop + " FROM " + cls))
                    foreach (ManagementObject o in s.Get())
                    {
                        var v = o[prop];
                        if (v != null) return v.ToString();
                    }
            }
            catch (Exception) { }
            return "";
        }

        static readonly string[][] ConflictTable =
        {
            new[] { "ghelper", "G-Helper" },
            new[] { "armourycrate", "Armoury Crate" },
            new[] { "armourycrate.usersessionhelper", "Armoury Crate" },
            // Pencere kapalıyken de çalışan ve modu yeniden uygulayabilen servis
            new[] { "armourycratecontrolinterface", "Armoury Crate servisi" },
        };

        public static List<string> FindConflicts(IEnumerable<string> processNames)
        {
            var found = new List<string>();
            foreach (var p in processNames)
                foreach (var row in ConflictTable)
                    if (string.Equals(p, row[0], StringComparison.OrdinalIgnoreCase) && !found.Contains(row[1]))
                        found.Add(row[1]);
            return found;
        }

        public static List<string> RunningConflicts()
        {
            return FindConflicts(Process.GetProcesses().Select(p => p.ProcessName));
        }
    }
}
