using System;

namespace Fanatic
{
    // ASUS fan eğrisi: 8 sıcaklık noktası (°C) ve her biri için fan hızı (%).
    // BIOS'a 16 bayt olarak gider: önce 8 sıcaklık, sonra 8 hız.
    public class FanCurve
    {
        public const int Points = 8;
        public const int MinTemp = 20, MaxTemp = 110;

        public byte[] Temps = new byte[Points];
        public byte[] Speeds = new byte[Points];

        public static FanCurve FromBytes(byte[] b)
        {
            if (b == null || b.Length != Points * 2) throw new ArgumentException("Fan eğrisi 16 bayt olmalı");
            var c = new FanCurve();
            Array.Copy(b, 0, c.Temps, 0, Points);
            Array.Copy(b, Points, c.Speeds, 0, Points);
            return c;
        }

        public byte[] ToBytes()
        {
            var b = new byte[Points * 2];
            Temps.CopyTo(b, 0);
            Speeds.CopyTo(b, Points);
            return b;
        }

        public static bool IsValid(byte[] b)
        {
            if (b == null || b.Length != Points * 2) return false;
            bool allZero = true;
            foreach (var x in b) if (x != 0) { allZero = false; break; }
            if (allZero) return false;
            for (int i = 0; i < Points; i++)
            {
                if (b[Points + i] > 100) return false;
                if (i > 0 && b[i] <= b[i - 1]) return false;
                if (i > 0 && b[Points + i] < b[Points + i - 1]) return false;
            }
            return true;
        }

        public FanCurve Fixed()
        {
            var c = new FanCurve();
            for (int i = 0; i < Points; i++)
            {
                int t = Math.Max(MinTemp + i, Math.Min(MaxTemp - (Points - 1 - i), (int)Temps[i]));
                if (i > 0 && t <= c.Temps[i - 1]) t = c.Temps[i - 1] + 1;
                c.Temps[i] = (byte)t;

                int s = Math.Min(100, (int)Speeds[i]);
                if (i > 0 && s < c.Speeds[i - 1]) s = c.Speeds[i - 1];
                c.Speeds[i] = (byte)s;
            }
            return c;
        }

        public static FanCurve FullSpeed()
        {
            var c = new FanCurve();
            for (int i = 0; i < Points; i++)
            {
                c.Temps[i] = (byte)(30 + i * 10);
                c.Speeds[i] = 100;
            }
            return c;
        }

        // BIOS'a gidecek hali: düzeltilmiş ve hızlar en fazla %99 (G-Helper gibi; bazı BIOS'lar 100'de sorun çıkarır).
        public FanCurve ForBios()
        {
            var c = Fixed();
            for (int i = 0; i < Points; i++)
            {
                int s = Math.Min(99, (int)c.Speeds[i]);
                if (c.Temps[i] >= 90) s = Math.Max(s, 50);          // güvenlik tabanı: sıcakken fan kapanamaz
                if (i == Points - 1) s = Math.Max(s, 60);
                if (i > 0) s = Math.Max(s, c.Speeds[i - 1]);
                c.Speeds[i] = (byte)s;
            }
            return c;
        }

        public FanCurve Clone()
        {
            return FromBytes(ToBytes());
        }

        // BIOS'tan gelen ham fan değeri -> RPM. Okunamazsa -1.
        public static int RawToRpm(int raw)
        {
            int fan = raw & 0xFFFF;
            if (fan > 120 || (fan == 0 && raw < 0)) return -1;
            return fan * 100;
        }
    }
}
