using System.Linq;
using T = Fanatic.Tests.TestRunner;

namespace Fanatic.Tests
{
    public static class SystemInfoTests
    {
        public static void TestParseModel()
        {
            T.Eq("FX506HC", SystemInfo.ParseModel("ASUS TUF Gaming F15 FX506HC_FX506HC"), "tam ad");
            T.Eq("FX506HC", SystemInfo.ParseModel("FX506HC"), "yalın");
            T.Eq("", SystemInfo.ParseModel(""), "boş");
        }

        public static void TestParseBiosVersion()
        {
            T.Eq(311, SystemInfo.ParseBiosVersion("FX506HC.311"), "FX506HC.311");
            T.Eq(-1, SystemInfo.ParseBiosVersion("abc"), "abc");
        }

        public static void TestFindConflicts()
        {
            var found = SystemInfo.FindConflicts(new[] { "explorer", "ghelper", "ArmouryCrate.UserSessionHelper", "ArmouryCrate" });
            T.True(found.SequenceEqual(new[] { "G-Helper", "Armoury Crate" }), "bulunan: " + string.Join(",", found));
        }
    }
}
