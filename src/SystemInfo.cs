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
            return m.Success ? int.Parse(m.Groups[1].Value) : -1;
        }

        public static string ReadModel()
        {
            return ParseModel(ReadWmi("Win32_ComputerSystem", "Model"));
        }

        public static string ReadBiosRaw()
        {
            return ReadWmi("Win32_BIOS", "SMBIOSBIOSVersion");
        }

        static string ReadWmi(string cls, string prop)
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
