using System.Drawing;
using System.Linq;
using T = Fanatic.Tests.TestRunner;

namespace Fanatic.Tests
{
    public static class ReactiveTests
    {
        public static void TestScanCodeLayout()
        {
            int r, c;
            T.True(KeyLayout.TryLocate(0x10, false, out r, out c) && r == 1 && c == 1, "Q: satır 1, sütun 1");
            T.True(KeyLayout.TryLocate(0x1E, false, out r, out c) && r == 2 && c == 1, "A: satır 2, sütun 1");
            T.True(KeyLayout.TryLocate(0x39, false, out r, out c) && r == 4 && c == 4, "boşluk: satır 4, sütun 4");
            T.True(KeyLayout.TryLocate(0x1D, true, out r, out c) && r == 4 && c == 9, "sağ Ctrl (genişletilmiş)");
            T.True(KeyLayout.TryLocate(0x0E, false, out r, out c) && r == 0 && c == 13, "Backspace satır sonu");
            T.True(!KeyLayout.TryLocate(0x3B, false, out r, out c), "F1 önizlemede yok");
        }

        public static void TestKeyFades()
        {
            var s = new ReactiveState();
            s.Press(0x10, false, 10.0);
            T.True(s.KeyIntensity(1, 1, 10.0, 0.6) > 0.99, "basınca tam parlak");
            T.True(s.KeyIntensity(1, 1, 10.3, 0.6) > 0.4 && s.KeyIntensity(1, 1, 10.3, 0.6) < 0.6, "yarı yolda yarı parlak");
            T.Eq(0.0, s.KeyIntensity(1, 1, 11.0, 0.6), "sönmüş");
            T.Eq(0.0, s.KeyIntensity(2, 1, 10.0, 0.6), "basılmayan tuş sönük");
            T.True(s.RowIntensity(1, 10.0, 0.6) > 0.99, "satır parlak");
            T.Eq(0.0, s.RowIntensity(2, 10.0, 0.6), "başka satır sönük");
            T.True(s.GlobalIntensity(10.1, 0.6) > 0.8, "genel parlaklık");
        }

        public static void TestUnmappedKeyStillFlashesGlobally()
        {
            var s = new ReactiveState();
            s.Press(0x3B, false, 5.0);   // F1
            T.True(s.GlobalIntensity(5.0, 0.6) > 0.99, "F1 de bütün klavyeyi parlatır");
        }

        public static void TestTypingRate()
        {
            var s = new ReactiveState();
            for (int i = 0; i < 12; i++) s.Press(0x10, false, 20.0 + i * 0.25);   // 3 sn'de 12 tuş
            double rate = s.TypingRate(23.0);
            T.True(rate > 3.5 && rate < 4.5, "saniyede ~4 tuş: " + rate);
            T.Eq(0.0, s.TypingRate(40.0), "uzun süre basılmazsa 0");
        }

        public static void TestReactiveEffects()
        {
            T.True(ReactiveEffects.All.Count >= 4, "en az 4 tepki efekti");
            T.True(ReactiveEffects.All.Select(e => e.Id).Distinct().Count() == ReactiveEffects.All.Count, "benzersiz kimlik");
            T.True(ReactiveEffects.All.All(e => RgbEffects.Find(e.Id) == null), "mevcut efekt kimlikleriyle çakışmaz");
            var ctx = new RgbContext { Primary = Color.White, Secondary = Color.FromArgb(0, 0, 255), Speed = 1, CpuTemp = -1 };
            var s = ReactiveLight.State;
            s.Clear();
            var flash = ReactiveEffects.Find("tus-parlamasi");
            var idle = flash.Frame(100.0, ctx);
            s.Press(0x10, false, ReactiveLight.Now());
            var lit = flash.Frame(ReactiveLight.Now(), ctx);
            T.True(lit.R + lit.G + lit.B > idle.R + idle.G + idle.B, "basınca daha parlak");
            foreach (var e in ReactiveEffects.All)
                for (double t = 0; t < 5; t += 0.37)
                    T.Eq(255, (int)e.Frame(t, ctx).A, e.Id + " opak");
            s.Clear();
        }
    }
}
