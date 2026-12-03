using System;
using System.Drawing;
using Fanatic.Studio;
using T = Fanatic.Tests.TestRunner;

namespace Fanatic.Tests
{
    public static class GridModesTests
    {
        static int Lum(Color c) { return Math.Max(c.R, Math.Max(c.G, c.B)); }

        static ReactiveState PressAt(int scan, double t)
        {
            var st = new ReactiveState();
            st.Press(scan, false, t);
            return st;
        }

        public static void TestUnknownKeyMapsToCenter()
        {
            var st = PressAt(0x3B, 10);   // F1: haritada yok
            T.Eq(2, st.LastRow, "merkez satır");
            T.Eq(7, st.LastCol, "merkez sütun");
            T.Eq(10.0, st.KeyTime(2, 7), "merkez hücre zamanı");
        }

        public static void TestPerKeyLightsOnlyPressedKey()
        {
            var st = PressAt(0x1E, 10);   // A -> (2,1)
            var p = new StudioParams();
            T.True(Lum(GridModes.Key("perkey", 2, 1, 10.05, st, p)) > 150, "basılan tuş parlak");
            T.Eq(0, Lum(GridModes.Key("perkey", 2, 5, 10.05, st, p)), "başka tuş karanlık");
        }

        public static void TestRowStrikeStaysInRow()
        {
            var st = PressAt(0x1E, 10);
            var p = new StudioParams();
            T.True(Lum(GridModes.Key("rowstrike", 2, 10, 10.02, st, p)) > 50, "aynı satır yanar");
            T.Eq(0, Lum(GridModes.Key("rowstrike", 1, 1, 10.02, st, p)), "başka satır yanmaz");
        }

        public static void TestXBurstOnlyDiagonals()
        {
            var st = PressAt(0x1E, 10);   // (2,1)
            var p = new StudioParams();
            T.True(Lum(GridModes.Key("xburst", 0, 3, 10.2, st, p)) > 0, "çapraz hücre yanar");
            T.Eq(0, Lum(GridModes.Key("xburst", 0, 2, 10.2, st, p)), "çapraz dışı yanmaz");
        }

        public static void TestHeatRisesAndCools()
        {
            var st = new ReactiveState();
            for (int i = 0; i < 4; i++) st.Press(0x1E, false, 10 + i * 0.1);
            double hot = st.Heat(2, 1, 10.4);
            T.True(hot > 0.7, "4 basışta ısınır: " + hot);
            T.True(st.Heat(2, 1, 40) < 0.05, "zamanla soğur");
        }

        public static void TestGlobalOutputsAreValid()
        {
            var st = PressAt(0x1E, 10);
            var inp = new StudioInputs(); inp.Keys = st; inp.LastPress = 10;
            foreach (var id in GridModes.Ids)
                foreach (double t in new[] { 9.0, 10.0, 10.1, 10.5, 30.0 })
                    T.Eq(255, (int)GridModes.Global(id, t, inp, new StudioParams()).A, id + " opak @" + t);
        }
    }
}
