using System;
using System.Drawing;
using System.Linq;
using System.Threading;
using System.Windows.Forms;

namespace Fanatic.UI
{
    class FanTab : UserControl
    {
        static readonly string[] ModeNames = { "Sessiz", "Dengeli", "Turbo" };
        static readonly string[] ModeSubs = { "Düşük ses", "Günlük kullanım", "Oyun · en yüksek soğutma" };
        static readonly int[] ModeValues = { AsusAcpi.ModeSilent, AsusAcpi.ModeBalanced, AsusAcpi.ModeTurbo };

        readonly AsusAcpi acpi;
        readonly Settings settings;
        readonly Action<string, Color> status;
        readonly bool curvesSupported;

        readonly FlatButton[] modeButtons = new FlatButton[3];
        readonly StatTile cpuTempTile = new StatTile { Caption = "CPU SICAKLIĞI", Unit = "°C" };
        readonly StatTile cpuFanTile = new StatTile { Caption = "CPU FANI", Unit = "RPM" };
        readonly StatTile gpuTempTile = new StatTile { Caption = "GPU SICAKLIĞI", Unit = "°C" };
        readonly StatTile gpuFanTile = new StatTile { Caption = "GPU FANI", Unit = "RPM" };
        readonly LiveChart rpmChart = new LiveChart(120) { Title = "Fan devri · son 2 dakika", AutoMax = true, MinMax = 5000 };
        readonly LiveChart tempChart = new LiveChart(120) { Title = "Sıcaklık · son 2 dakika", MinMax = 100 };
        CurveEditor cpuEditor, gpuEditor;

        int peakCpu = -1, peakGpu = -1;
        volatile bool running;
        volatile int generation;
        bool modeChosen;   // bu oturumda kullanıcı bir mod seçti mi

        public FanTab(AsusAcpi acpi, Settings settings, Action<string, Color> status)
        {
            this.acpi = acpi;
            this.settings = settings;
            this.status = status;
            curvesSupported = acpi.SupportsFanCurves;

            BackColor = Theme.Bg;
            Dock = DockStyle.Fill;
            rpmChart.AddSeries("CPU", Theme.Accent);
            rpmChart.AddSeries("GPU", Theme.Gpu);
            tempChart.AddSeries("CPU", Theme.Accent);
            tempChart.AddSeries("GPU", Theme.Gpu);

            var grid = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 4, BackColor = Theme.Bg };
            grid.RowStyles.Add(new RowStyle(SizeType.Absolute, Theme.S(104)));
            grid.RowStyles.Add(new RowStyle(SizeType.Absolute, Theme.S(120)));
            grid.RowStyles.Add(new RowStyle(SizeType.Absolute, Theme.S(220)));
            grid.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            grid.Controls.Add(BuildModes(), 0, 0);
            grid.Controls.Add(BuildTiles(), 0, 1);
            grid.Controls.Add(BuildCharts(), 0, 2);
            grid.Controls.Add(curvesSupported ? BuildCurves() : BuildNoCurveInfo(), 0, 3);
            Controls.Add(grid);

            if (!acpi.IsConnected)
                foreach (var b in modeButtons) b.Enabled = false;
        }

        Control BuildModes()
        {
            var panel = new Panel { Dock = DockStyle.Fill, BackColor = Theme.Bg, Margin = new Padding(0, 0, 0, Theme.S(8)) };
            var label = new Label { Text = "PERFORMANS MODU", Font = Theme.Small, ForeColor = Theme.Muted, AutoSize = true, Location = new Point(0, 0) };
            var row = new TableLayoutPanel { ColumnCount = 3, RowCount = 1, BackColor = Theme.Bg, Location = new Point(0, Theme.S(22)), Anchor = AnchorStyles.Left | AnchorStyles.Right | AnchorStyles.Top };
            for (int i = 0; i < 3; i++) row.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.33f));
            for (int i = 0; i < 3; i++)
            {
                int index = i;
                var b = new FlatButton(ModeNames[i]) { SubText = ModeSubs[i], Dock = DockStyle.Fill, Margin = new Padding(i == 0 ? 0 : Theme.S(6), 0, i == 2 ? 0 : Theme.S(6), 0) };
                b.Click += delegate { SetMode(index); };
                modeButtons[i] = b;
                row.Controls.Add(b, i, 0);
            }
            panel.Controls.Add(label);
            panel.Controls.Add(row);
            panel.Resize += delegate { row.Size = new Size(panel.Width, panel.Height - Theme.S(22) - Theme.S(8)); };
            return panel;
        }

        Control BuildTiles()
        {
            var row = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 4, RowCount = 1, BackColor = Theme.Bg, Margin = new Padding(0, 0, 0, Theme.S(8)) };
            var tiles = new[] { cpuTempTile, cpuFanTile, gpuTempTile, gpuFanTile };
            for (int i = 0; i < 4; i++)
            {
                row.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25));
                tiles[i].Dock = DockStyle.Fill;
                tiles[i].Margin = new Padding(i == 0 ? 0 : Theme.S(5), 0, i == 3 ? 0 : Theme.S(5), 0);
                row.Controls.Add(tiles[i], i, 0);
            }
            return row;
        }

        Control BuildCharts()
        {
            var card = new Card { Dock = DockStyle.Fill, Margin = new Padding(0, 0, 0, Theme.S(10)) };
            var row = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, BackColor = Theme.Panel };
            row.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            row.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            rpmChart.Dock = DockStyle.Fill;
            tempChart.Dock = DockStyle.Fill;
            rpmChart.Margin = new Padding(0, 0, Theme.S(12), 0);
            tempChart.Margin = new Padding(Theme.S(12), 0, 0, 0);
            row.Controls.Add(rpmChart, 0, 0);
            row.Controls.Add(tempChart, 1, 0);
            card.Controls.Add(row);
            return card;
        }

        Control BuildCurves()
        {
            var card = new Card { Dock = DockStyle.Fill, Margin = new Padding(0) };
            var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 2, BackColor = Theme.Panel };
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, Theme.S(48)));

            cpuEditor = new CurveEditor { Title = "CPU fan eğrisi", LineColor = Theme.Accent, Dock = DockStyle.Fill, Margin = new Padding(0, 0, Theme.S(12), 0) };
            gpuEditor = new CurveEditor { Title = "GPU fan eğrisi", LineColor = Theme.Gpu, Dock = DockStyle.Fill, Margin = new Padding(Theme.S(12), 0, 0, 0) };
            cpuEditor.Curve = InitialCurve(false);
            gpuEditor.Curve = InitialCurve(true);

            var buttons = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.RightToLeft, BackColor = Theme.Panel, Padding = new Padding(0, Theme.S(8), 0, 0) };
            var apply = new FlatButton("Uygula") { Primary = true };
            var defaults = new FlatButton("BIOS varsayılanı") { Width = Theme.S(150) };
            var full = new FlatButton("Tam hız");
            apply.Click += delegate { ApplyCurves(); };
            defaults.Click += delegate { LoadBiosDefaults(); };
            full.Click += delegate
            {
                cpuEditor.Curve = FanCurve.FullSpeed();
                gpuEditor.Curve = FanCurve.FullSpeed();
                status("Tam hız eğrisi hazır. Göndermek için Uygula'ya basın.", Theme.Muted);
            };
            buttons.Controls.Add(apply);
            buttons.Controls.Add(defaults);
            buttons.Controls.Add(full);

            layout.Controls.Add(cpuEditor, 0, 0);
            layout.Controls.Add(gpuEditor, 1, 0);
            layout.Controls.Add(buttons, 0, 1);
            layout.SetColumnSpan(buttons, 2);
            card.Controls.Add(layout);
            return card;
        }

        Control BuildNoCurveInfo()
        {
            var card = new Card { Dock = DockStyle.Fill, Margin = new Padding(0), Fill = Theme.Mix(Theme.Panel, Theme.Accent, 0.06f) };
            var title = new Label
            {
                Text = acpi.IsConnected ? "Bu laptopun BIOS'u özel fan eğrisine izin vermiyor" : "ASUS donanım sürücüsü (ATKACPI) bulunamadı",
                Font = Theme.H2, ForeColor = Theme.Accent, BackColor = Color.Transparent, AutoSize = true, Dock = DockStyle.Top,
            };
            var body = new Label
            {
                Font = Theme.Body, ForeColor = Theme.Text, BackColor = Color.Transparent, Dock = DockStyle.Fill,
                Padding = new Padding(0, Theme.S(8), 0, 0),
                Text = acpi.IsConnected
                    ? "BIOS fan eğrisi komutunu reddediyor; G-Helper'daki eğri ayarları da bu yüzden hiç uygulanmıyordu. " +
                      "Fan hızını BIOS, seçtiğiniz performans moduna göre kendisi belirler.\r\n\r\n" +
                      "•  Oyunda en yüksek soğutma için Turbo modunu seçin (Fn+F5 ile de değişir).\r\n" +
                      "•  Yukarıdaki grafik oyun sırasında fanın gerçekte kaç devre çıktığını gösterir; kutucuklardaki \"zirve\" en yüksek değeri tutar.\r\n" +
                      "•  Sert ve düz bir yüzey, temiz hava girişleri ve soğutucu altlık, hiçbir yazılımın yapamadığı kadar fark yaratır."
                    : "Fanatic yalnızca ASUS laptoplarda çalışır. ASUS System Control Interface sürücüsünün kurulu olduğundan emin olun. " +
                      "Güncellemeler sekmesi yine de kullanılabilir.",
            };
            card.Controls.Add(body);
            card.Controls.Add(title);
            return card;
        }

        FanCurve InitialCurve(bool gpu)
        {
            var saved = gpu ? settings.GpuCurve : settings.CpuCurve;
            if (saved != null) return FanCurve.FromBytes(saved.Select(v => (byte)v).ToArray());
            return acpi.GetDefaultCurve(gpu, settings.Mode) ?? FanCurve.FullSpeed();
        }

        // Tepsi menüsünden de çağrılır. index: 0 Sessiz, 1 Dengeli, 2 Turbo
        public void SelectMode(int index) { SetMode(index); }

        // Pencere gizliyken sensör okuması durur (ekran kartı uyanmasın, CPU harcanmasın).
        public volatile bool Paused;

        void SetMode(int index)
        {
            if (!acpi.SetMode(ModeValues[index]))
            {
                status("BIOS " + ModeNames[index] + " modunu kabul etmedi.", Theme.Bad);
                return;
            }
            for (int i = 0; i < 3; i++) modeButtons[i].Selected = i == index;
            settings.Mode = ModeValues[index];
            modeChosen = true;
            SaveSettings();
            status(ModeNames[index] + " modu uygulandı." + (curvesSupported ? " Kendi eğrinizi geri yüklemek için Uygula'ya basın." : ""), Theme.Good);
        }

        void ApplyCurves()
        {
            // Mod yalnızca bu oturumda seçildiyse yeniden gönderilir; kullanıcının modu sessizce değişmesin.
            bool ok = !modeChosen || acpi.SetMode(settings.Mode);
            ok &= acpi.SetCurve(false, cpuEditor.Curve);
            ok &= acpi.SetCurve(true, gpuEditor.Curve);
            settings.CpuCurve = cpuEditor.Curve.Fixed().ToBytes().Select(b => (int)b).ToArray();
            settings.GpuCurve = gpuEditor.Curve.Fixed().ToBytes().Select(b => (int)b).ToArray();
            SaveSettings();
            status(ok ? "Fan eğrileri uygulandı." : "BIOS eğrilerden en az birini kabul etmedi.", ok ? Theme.Good : Theme.Bad);
        }

        void LoadBiosDefaults()
        {
            var c = acpi.GetDefaultCurve(false, settings.Mode);
            var g = acpi.GetDefaultCurve(true, settings.Mode);
            if (c == null || g == null) { status("BIOS varsayılan eğrisi okunamadı.", Theme.Bad); return; }
            cpuEditor.Curve = c;
            gpuEditor.Curve = g;
            status("BIOS varsayılanı yüklendi. Göndermek için Uygula'ya basın.", Theme.Muted);
        }

        void SaveSettings()
        {
            try { settings.Save(Settings.DefaultPath()); }
            catch (Exception e) { status("Ayarlar kaydedilemedi: " + e.Message, Theme.Bad); }
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            running = true;
            int gen = ++generation;
            var t = new Thread(delegate () { SampleLoop(gen); }) { IsBackground = true, Name = "Fanatic sensörleri" };
            t.Start();
        }

        protected override void OnHandleDestroyed(EventArgs e)
        {
            running = false;
            base.OnHandleDestroyed(e);
        }

        // Saniyede bir örnek. GPU sıcaklığı 5 sn'de bir: nvidia-smi her çağrıda ekran kartını uyandırır.
        void SampleLoop(int gen)
        {
            int tick = 0, gpuTemp = -1;
            while (running && gen == generation)
            {
                var sw = System.Diagnostics.Stopwatch.StartNew();
                if (Paused) { Thread.Sleep(1000); continue; }
                int cpuRpm = acpi.GetFanRpm(false);
                int gpuRpm = acpi.GetFanRpm(true);
                int cpuTemp = Sensors.CpuTemp();
                if (tick++ % 5 == 0) gpuTemp = Sensors.GpuTemp();
                int gt = gpuTemp;
                if (!running) break;
                try { BeginInvoke(new Action(delegate { Show(cpuRpm, gpuRpm, cpuTemp, gt); })); }
                catch (InvalidOperationException) { break; }
                Thread.Sleep(Math.Max(0, 1000 - (int)sw.ElapsedMilliseconds));
            }
        }

        static Color TempColor(int t)
        {
            return t >= 90 ? Theme.Bad : t >= 80 ? Theme.Warn : Theme.Text;
        }

        void Show(int cpuRpm, int gpuRpm, int cpuTemp, int gpuTemp)
        {
            peakCpu = Math.Max(peakCpu, cpuRpm);
            peakGpu = Math.Max(peakGpu, gpuRpm);
            cpuTempTile.Set(cpuTemp < 0 ? "—" : cpuTemp.ToString(), "Windows termal bölgesi", TempColor(cpuTemp));
            gpuTempTile.Set(gpuTemp < 0 ? "—" : gpuTemp.ToString(), "NVIDIA sürücüsü", TempColor(gpuTemp));
            cpuFanTile.Set(cpuRpm < 0 ? "—" : cpuRpm.ToString(), peakCpu < 0 ? "" : "Oturum zirvesi: " + peakCpu + " RPM", Theme.Accent);
            gpuFanTile.Set(gpuRpm < 0 ? "—" : gpuRpm.ToString(), peakGpu < 0 ? "" : "Oturum zirvesi: " + peakGpu + " RPM", Theme.Gpu);
            rpmChart.Push(cpuRpm, gpuRpm);
            tempChart.Push(cpuTemp, gpuTemp);
            if (cpuEditor != null) { cpuEditor.CurrentTemp = cpuTemp; cpuEditor.Invalidate(); }
            if (gpuEditor != null) { gpuEditor.CurrentTemp = gpuTemp; gpuEditor.Invalidate(); }
        }
    }
}
