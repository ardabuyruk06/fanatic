using System.IO;
using System.Linq;
using T = Fanatic.Tests.TestRunner;

namespace Fanatic.Tests
{
    public static class PowerTests
    {
        public static void TestPresets()
        {
            var ac = PowerProfile.PluggedIn();
            T.Eq(AsusAcpi.ModeTurbo, ac.Mode, "prizde Turbo");
            T.Eq(PowerProfile.BoostAggressive, ac.CpuBoost, "prizde agresif turbo");
            T.Eq(100, ac.CpuMax, "prizde %100");
            var game = PowerProfile.BatteryGaming();
            T.Eq(AsusAcpi.ModeTurbo, game.Mode, "pilde oyun: Turbo");
            T.True(game.CpuBoost != PowerProfile.BoostOff, "pilde oyun: turbo açık");
            var save = PowerProfile.BatterySaver();
            T.Eq(AsusAcpi.ModeSilent, save.Mode, "tasarruf: Sessiz");
            T.Eq(PowerProfile.BoostOff, save.CpuBoost, "tasarruf: turbo kapalı");
            T.Eq(60, save.RefreshHz, "tasarruf: 60 Hz");
        }

        public static void TestPowercfgArgs()
        {
            var p = new PowerProfile { Mode = 1, CpuBoost = PowerProfile.BoostAggressive, CpuMax = 80, RefreshHz = 0 };
            var args = p.PowercfgArgs(false);
            T.True(args.SequenceEqual(new[]
            {
                "/setdcvalueindex SCHEME_CURRENT SUB_PROCESSOR PERFBOOSTMODE 2",
                "/setdcvalueindex SCHEME_CURRENT SUB_PROCESSOR PROCTHROTTLEMAX 80",
                "/setactive SCHEME_CURRENT",
            }), "pil (DC) komutları: " + string.Join(" | ", args));
            T.True(p.PowercfgArgs(true)[0].StartsWith("/setacvalueindex"), "priz (AC) komutları");
        }

        public static void TestValidation()
        {
            var p = new PowerProfile { Mode = 9, CpuBoost = 7, CpuMax = 5, RefreshHz = -3 }.Validated();
            T.Eq(AsusAcpi.ModeBalanced, p.Mode, "geçersiz mod -> Dengeli");
            T.Eq(PowerProfile.BoostEnabled, p.CpuBoost, "geçersiz turbo -> açık");
            T.Eq(50, p.CpuMax, "işlemci en az %50");
            T.Eq(0, p.RefreshHz, "geçersiz Hz -> dokunma");
        }

        public static void TestSettingsRoundTrip()
        {
            var path = Path.Combine(Path.GetTempPath(), "fanatic-test", Path.GetRandomFileName(), "ayarlar.json");
            new Settings { PowerAuto = true, PowerAc = PowerProfile.PluggedIn(), PowerDc = PowerProfile.BatterySaver() }.Save(path);
            var s = Settings.Load(path);
            T.True(s.PowerAuto, "otomatik kaydedilir");
            T.Eq(AsusAcpi.ModeSilent, s.PowerDc.Mode, "pil profili kaydedilir");
            T.Eq(60, s.PowerDc.RefreshHz, "pil Hz kaydedilir");
        }
    }
}
