using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Threading;
using System.Windows.Forms;

namespace Fanatic.UI
{
    // Prizde / pilde ayrı güç profili. Otomatik açıkken güç kaynağı değişince doğru profil uygulanır.
    class PowerTab : UserControl
    {
        readonly AsusAcpi acpi;
        readonly Settings settings;
        readonly Action<string, Color> status;
        readonly Label sourceLabel = new Label();
        readonly FlatButton autoButton = new FlatButton("");
        readonly FlatButton gameButton = new FlatButton("");
        readonly FlatButton ecoButton = new FlatButton("");
        readonly List<Action> refreshers = new List<Action>();
        int maxHz;

        public PowerTab(AsusAcpi acpi, Settings settings, Action<string, Color> status)
        {
            this.acpi = acpi;
            this.settings = settings;
            this.status = status;
            BackColor = Theme.Bg;
            Dock = DockStyle.Fill;
            if (settings.PowerAc == null) settings.PowerAc = PowerProfile.PluggedIn();
            if (settings.PowerDc == null) settings.PowerDc = PowerProfile.BatteryGaming();
            var rates = Display.RefreshRates();
            maxHz = rates.Count > 0 ? rates.Max() : 0;

            var grid = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 3, BackColor = Theme.Bg };
            grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            grid.RowStyles.Add(new RowStyle(SizeType.Absolute, Theme.S(64)));
            grid.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            grid.RowStyles.Add(new RowStyle(SizeType.Absolute, Theme.S(140)));

            var top = BuildTop();
            grid.Controls.Add(top, 0, 0);
            grid.SetColumnSpan(top, 2);
            grid.Controls.Add(BuildProfileCard(true), 0, 1);
            grid.Controls.Add(BuildProfileCard(false), 1, 1);
            var tips = BuildTips();
            grid.Controls.Add(tips, 0, 2);
            grid.SetColumnSpan(tips, 2);
            Controls.Add(grid);
            RefreshAll();
        }

        public static bool OnAc()
        {
            return SystemInformation.PowerStatus.PowerLineStatus != PowerLineStatus.Offline;
        }

        Control BuildTop()
        {
            var row = new FlowLayoutPanel { Dock = DockStyle.Fill, BackColor = Theme.Bg, Margin = new Padding(0, 0, 0, Theme.S(8)), WrapContents = false };
            sourceLabel.AutoSize = true;
            sourceLabel.Font = Theme.H2;
            sourceLabel.ForeColor = Theme.Text;
            sourceLabel.Margin = new Padding(0, Theme.S(14), Theme.S(24), 0);
            autoButton.Width = Theme.S(250);
            autoButton.Height = Theme.S(38);
            autoButton.Margin = new Padding(0, Theme.S(6), Theme.S(10), 0);
            autoButton.Click += delegate
            {
                settings.PowerAuto = !settings.PowerAuto;
                Save();
                RefreshAll();
                if (settings.PowerAuto) ApplyCurrent();
            };
            var now = new FlatButton(L.T("Şimdi uygula")) { Primary = true, Width = Theme.S(150), Height = Theme.S(38), Margin = new Padding(0, Theme.S(6), 0, 0) };
            now.Click += delegate { ApplyCurrent(); };
            row.Controls.Add(sourceLabel);
            row.Controls.Add(autoButton);
            row.Controls.Add(now);
            gameButton.Width = Theme.S(220);
            gameButton.Height = Theme.S(38);
            gameButton.Margin = new Padding(Theme.S(10), Theme.S(6), 0, 0);
            gameButton.Click += delegate { settings.GameDetect = !settings.GameDetect; Save(); RefreshAll(); };
            row.Controls.Add(gameButton);
            return row;
        }

        Control BuildProfileCard(bool ac)
        {
            var card = new Card { Dock = DockStyle.Fill, Margin = new Padding(ac ? 0 : Theme.S(6), 0, ac ? Theme.S(6) : 0, Theme.S(10)), Padding = new Padding(Theme.S(20)) };
            var s = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, WrapContents = false, BackColor = Theme.Panel };
            s.Controls.Add(new Label { Text = ac ? L.T("Prizdeyken") : L.T("Pildeyken"), Font = Theme.H2, ForeColor = Theme.Text, AutoSize = true, Margin = new Padding(0, 0, 0, Theme.S(8)) });
            Func<PowerProfile> get = delegate { return ac ? settings.PowerAc : settings.PowerDc; };

            Segment(s, L.T("PERFORMANS MODU"), new[] { L.T("Sessiz"), L.T("Dengeli"), L.T("Turbo") }, new[] { AsusAcpi.ModeSilent, AsusAcpi.ModeBalanced, AsusAcpi.ModeTurbo },
                delegate { return get().Mode; }, delegate (int v) { get().Mode = v; });
            Segment(s, L.T("İŞLEMCİ TURBOSU"), new[] { L.T("Kapalı"), L.T("Açık"), L.T("Agresif") }, new[] { PowerProfile.BoostOff, PowerProfile.BoostEnabled, PowerProfile.BoostAggressive },
                delegate { return get().CpuBoost; }, delegate (int v) { get().CpuBoost = v; });
            Segment(s, L.T("İŞLEMCİ ÜST SINIRI"), new[] { "60%", "80%", "100%" }, new[] { 60, 80, 100 },
                delegate { return get().CpuMax; }, delegate (int v) { get().CpuMax = v; });
            Segment(s, L.T("EKRAN"), new[] { L.T("Dokunma"), "60 Hz", maxHz > 0 ? maxHz + " Hz" : L.T("En yüksek") }, new[] { 0, 60, maxHz },
                delegate { return get().RefreshHz; }, delegate (int v) { get().RefreshHz = v; });

            if (!ac && acpi.GetGpuEco() >= 0)
                Segment(s, L.T("PİLDE GPU ECO"), new[] { L.T("Kapalı"), L.T("Açık") }, new[] { 0, 1 },
                    delegate { return get().GpuEco ? 1 : 0; }, delegate (int v) { get().GpuEco = v == 1; });
            if (ac)
            {
                s.Controls.Add(new Label { Text = L.T("EKRAN KARTI"), Font = Theme.Caps, ForeColor = Theme.Dim, AutoSize = true, Margin = new Padding(0, Theme.S(6), 0, Theme.S(4)) });
                ecoButton.Width = Theme.S(220);
                ecoButton.Height = Theme.S(32);
                ecoButton.Enabled = acpi.GetGpuEco() >= 0;
                ecoButton.Click += delegate { ToggleEco(); };
                s.Controls.Add(ecoButton);
            }
            if (!ac)
            {
                var presets = new FlowLayoutPanel { AutoSize = true, BackColor = Theme.Panel, Margin = new Padding(0, Theme.S(8), 0, 0) };
                var game = new FlatButton(L.T("Pilde oyun")) { Width = Theme.S(130), Height = Theme.S(32), Margin = new Padding(0, 0, Theme.S(8), 0) };
                var saver = new FlatButton(L.T("Tasarruf")) { Width = Theme.S(110), Height = Theme.S(32) };
                game.Click += delegate { settings.PowerDc = PowerProfile.BatteryGaming(); Save(); RefreshAll(); };
                saver.Click += delegate { settings.PowerDc = PowerProfile.BatterySaver(); Save(); RefreshAll(); };
                presets.Controls.Add(game);
                presets.Controls.Add(saver);
                s.Controls.Add(new Label { Text = L.T("HAZIR AYAR"), Font = Theme.Caps, ForeColor = Theme.Dim, AutoSize = true, Margin = new Padding(0, Theme.S(6), 0, Theme.S(4)) });
                s.Controls.Add(presets);
            }
            card.Controls.Add(s);
            return card;
        }

        void Segment(FlowLayoutPanel parent, string caption, string[] names, int[] values, Func<int> get, Action<int> set)
        {
            parent.Controls.Add(new Label { Text = caption, Font = Theme.Caps, ForeColor = Theme.Dim, AutoSize = true, Margin = new Padding(0, Theme.S(6), 0, Theme.S(4)) });
            var row = new FlowLayoutPanel { AutoSize = true, BackColor = Theme.Panel, Margin = new Padding(0) };
            var buttons = new List<FlatButton>();
            for (int i = 0; i < names.Length; i++)
            {
                int v = values[i];
                var b = new FlatButton(names[i]) { Width = Theme.S(104), Height = Theme.S(32), Margin = new Padding(0, 0, Theme.S(8), Theme.S(4)) };
                b.Click += delegate { set(v); Save(); RefreshAll(); };
                buttons.Add(b);
                row.Controls.Add(b);
            }
            refreshers.Add(delegate { for (int i = 0; i < buttons.Count; i++) buttons[i].Selected = get() == values[i]; });
            parent.Controls.Add(row);
        }

        Control BuildTips()
        {
            var card = new Card { Dock = DockStyle.Fill, Margin = new Padding(0), Padding = new Padding(Theme.S(20)) };
            var body = new Label
            {
                Dock = DockStyle.Fill, Font = Theme.Body, ForeColor = Theme.Muted, BackColor = Color.Transparent,
                Text = L.T("Pilde kasma neden olur?") + "\r\n" +
                       L.T("•  Batarya prizin verdiği gücü veremez; ekran kartı ve işlemci pilde daha düşük güçte çalışır. Ağır oyunlar için prize takın.") + "\r\n" +
                       L.T("•  NVIDIA uygulamasındaki \"Battery Boost\" pilde FPS'i 30'a sabitler. Oyunda kasma varsa NVIDIA uygulamasından kapatın.") + "\r\n" +
                       L.T("•  \"Pilde oyun\" ayarı Turbo modunu ve işlemci turbosunu açık tutar; \"Tasarruf\" pili uzatır."),
            };
            card.Controls.Add(body);
            return card;
        }

        void ToggleEco()
        {
            int now = acpi.GetGpuEco();
            if (now < 0) return;
            bool on = now == 0;
            if (on && MessageBox.Show(FindForm(), L.T("Eco modu ekran kartını kapatır ve pili uzatır. Açık oyunlar ve ekran kartını kullanan uygulamalar kapanabilir. Devam edilsin mi?"),
                    "Fanatic", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes) return;
            if (acpi.SetGpuEco(on)) status(on ? L.T("GPU Eco açıldı: ekran kartı kapalı.") : L.T("GPU Eco kapatıldı: ekran kartı açık."), Theme.Good);
            else status(L.T("BIOS GPU Eco ayarını kabul etmedi."), Theme.Bad);
            RefreshAll();
        }

        void Save()
        {
            try { settings.Save(Settings.DefaultPath()); } catch (Exception) { }
        }

        public void RefreshAll()
        {
            sourceLabel.Text = OnAc() ? L.T("Şu an: prizde") : L.T("Şu an: pilde");
            autoButton.Text = settings.PowerAuto ? L.T("Otomatik geçiş: Açık") : L.T("Otomatik geçiş: Kapalı");
            autoButton.Selected = settings.PowerAuto;
            gameButton.Text = settings.GameDetect ? L.T("Oyun algılama: Açık") : L.T("Oyun algılama: Kapalı");
            gameButton.Selected = settings.GameDetect;
            int eco = acpi.GetGpuEco();
            ecoButton.Text = eco < 0 ? L.T("GPU Eco desteklenmiyor") : eco == 1 ? L.T("GPU Eco: Açık") : L.T("GPU Eco: Kapalı");
            ecoButton.Selected = eco == 1;
            foreach (var r in refreshers) r();
        }

        // Etkin güç kaynağının profilini arka planda uygular (powercfg pencereyi dondurmasın).
        public void ApplyCurrent()
        {
            bool ac = OnAc();
            var profile = (ac ? settings.PowerAc : settings.PowerDc) ?? (ac ? PowerProfile.PluggedIn() : PowerProfile.BatteryGaming());
            var t = new Thread(delegate ()
            {
                var failed = profile.Apply(acpi, ac);
                try
                {
                    BeginInvoke(new Action(delegate
                    {
                        RefreshAll();
                        if (failed.Count == 0) status(ac ? L.T("Prizde profili uygulandı.") : L.T("Pilde profili uygulandı."), Theme.Good);
                        else status(L.F("Uygulanamadı: {0}", string.Join(", ", failed.Select(L.T))), Theme.Bad);
                    }));
                }
                catch (InvalidOperationException) { }
            }) { IsBackground = true, Name = "Fanatic güç profili" };
            t.Start();
        }
    }
}
