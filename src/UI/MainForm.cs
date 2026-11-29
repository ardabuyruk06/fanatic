using System;
using System.Drawing;
using System.Windows.Forms;

namespace Fanatic.UI
{
    // Gösterge paneli düzeni: solda numaralı menü ve canlı mini gösterge, sağda büyük başlıklı sayfa.
    class MainForm : Form
    {
        readonly AsusAcpi acpi;
        readonly Settings settings;
        readonly IKeyboardLight light;
        readonly RgbEngine engine;
        readonly FanTab fanTab;
        readonly UpdatesTab updatesTab;
        readonly LightTab lightTab;
        readonly SystemTab systemTab;
        readonly NavItem[] nav;
        readonly Control[] pages;
        readonly string[] titles = { "Fan", "Güncellemeler", "Işık", "Sistem" };
        readonly string[] subtitles = new string[4];

        readonly Panel rail = new Panel();
        readonly Panel pageHeader = new Panel();
        readonly Panel content = new Panel();
        readonly Label statusLabel = new Label();
        readonly NotifyIcon tray = new NotifyIcon();
        readonly Timer updateTimer = new Timer();
        readonly string model;
        readonly int bios;
        int currentTab;
        bool startHidden;

        // sol alttaki canlı gösterge
        int liveCpuT = -1, liveRpm = -1, liveGpuT = -1;

        public MainForm()
        {
            Theme.Init(this);
            Text = "Fanatic";
            BackColor = Theme.Bg;
            ForeColor = Theme.Text;
            Font = Theme.Body;
            StartPosition = FormStartPosition.CenterScreen;
            ClientSize = new Size(Theme.S(1220), Theme.S(900));
            MinimumSize = new Size(Theme.S(1160), Theme.S(880));
            try { Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }

            model = SystemInfo.ReadModel();
            bios = SystemInfo.ParseBiosVersion(SystemInfo.ReadBiosRaw());
            acpi = new AsusAcpi();
            settings = Settings.Load(Settings.DefaultPath());
            try { light = KeyboardLights.Detect(acpi); } catch (Exception) { light = null; }
            if (light != null) engine = new RgbEngine(light, Sensors.CpuTemp);

            Action<string, Color> setStatus = SetStatus;
            fanTab = new FanTab(acpi, settings, setStatus);
            string effective = string.IsNullOrEmpty(settings.ModelOverride) ? model : settings.ModelOverride;
            updatesTab = new UpdatesTab(effective, bios, setStatus);
            lightTab = new LightTab(light, engine, acpi, settings, setStatus);
            systemTab = new SystemTab(acpi, settings, model, bios, delegate (string m) { updatesTab.SetModel(m); subtitles[1] = UpdatesSubtitle(m); pageHeader.Invalidate(); }, setStatus);
            pages = new Control[] { fanTab, updatesTab, lightTab, systemTab };

            subtitles[0] = acpi.SupportsFanCurves ? "Performans modu, fan eğrisi, canlı devir ve sıcaklık" : "Performans modu, canlı devir ve sıcaklık";
            subtitles[1] = UpdatesSubtitle(effective);
            subtitles[2] = RgbEffects.All.Count + " klavye efekti" + (light == null ? " · bu laptopta ışık bulunamadı" : " · " + light.Name);
            subtitles[3] = "Ekran, batarya, fan testi ve başlangıç";

            // --- sol menü ---
            rail.Dock = DockStyle.Left;
            rail.Width = Theme.S(236);
            rail.BackColor = Theme.Rail;
            rail.Paint += PaintRail;
            nav = new[] { new NavItem("01", "Fan"), new NavItem("02", "Güncellemeler"), new NavItem("03", "Işık"), new NavItem("04", "Sistem") };
            for (int i = 0; i < nav.Length; i++)
            {
                int index = i;
                nav[i].Location = new Point(0, Theme.S(150) + i * Theme.S(54));
                nav[i].Width = rail.Width;
                nav[i].Click += delegate { ShowTab(index); };
                rail.Controls.Add(nav[i]);
            }

            // --- sağ taraf ---
            var right = new Panel { Dock = DockStyle.Fill, BackColor = Theme.Bg };
            pageHeader.Dock = DockStyle.Top;
            pageHeader.Height = Theme.S(104);
            pageHeader.BackColor = Theme.Bg;
            pageHeader.Paint += PaintPageHeader;
            Theme.DoubleBuffer(pageHeader);

            content.Dock = DockStyle.Fill;
            content.BackColor = Theme.Bg;
            content.Padding = new Padding(Theme.S(36), 0, Theme.S(36), Theme.S(20));

            var statusBar = new Panel { Dock = DockStyle.Bottom, Height = Theme.S(30), BackColor = Theme.Rail, Padding = new Padding(Theme.S(36), 0, Theme.S(36), 0) };
            statusLabel.Dock = DockStyle.Fill;
            statusLabel.TextAlign = ContentAlignment.MiddleLeft;
            statusLabel.Font = Theme.MonoSmall;
            statusLabel.ForeColor = Theme.Muted;
            statusLabel.Text = acpi.IsConnected
                ? (acpi.SupportsFanCurves ? "hazır · özel fan eğrisi destekleniyor" : "hazır · bu modelde fanı performans modu yönetir")
                : "ASUS donanım sürücüsü bulunamadı · fan kontrolü kapalı";
            statusBar.Controls.Add(statusLabel);

            right.Controls.Add(content);
            right.Controls.Add(pageHeader);
            var conflicts = SystemInfo.RunningConflicts();
            if (conflicts.Count > 0) right.Controls.Add(BuildBanner(string.Join(" ve ", conflicts)));
            right.Controls.Add(statusBar);

            Controls.Add(right);
            Controls.Add(rail);

            fanTab.Sampled += delegate (int cpuRpm, int gpuRpm, int cpuT, int gpuT)
            {
                liveCpuT = cpuT; liveGpuT = gpuT; liveRpm = Math.Max(cpuRpm, gpuRpm);
                lightTab.SetTemperature(cpuT);
                rail.Invalidate(new Rectangle(0, rail.Height - Theme.S(170), rail.Width, Theme.S(170)));
            };

            ShowTab(0);
            BuildTray();
            updatesTab.Loaded = OnUpdatesLoaded;
        }

        string UpdatesSubtitle(string m)
        {
            return "ASUS'un resmi sunucusundan · " + (m == "" ? "model okunamadı" : m) + " · BIOS " + (bios < 0 ? "?" : bios.ToString());
        }

        // Normal açılışta (ekran görüntüsü modunda değil) çağrılır.
        public void InitializeForUser()
        {
            string exe = Application.ExecutablePath;
            if (!settings.FirstRunDone)
            {
                // İlk çalıştırma: Windows ile başlat varsayılan olarak açılır (Sistem sekmesinden kapatılabilir).
                var error = AutoStart.Set(true, exe);
                settings.FirstRunDone = true;
                SaveSettings();
                SetStatus(error ?? "Fanatic artık Windows açılınca tepside başlayacak · Sistem sekmesinden kapatabilirsiniz", error == null ? Theme.Good : Theme.Bad);
            }
            else if (AutoStart.IsEnabled() && AutoStart.StoredCommand() != AutoStart.Command(exe))
            {
                AutoStart.Set(true, exe);   // exe taşındıysa başlangıç kaydını düzelt
            }

            // Kayıtlı ışık efektini geri getir (kullanıcı bir efekt seçtiyse).
            var fx = RgbEffects.Find(settings.RgbEffect ?? "");
            if (engine != null && fx != null)
                engine.Start(fx, Color.FromArgb(255, Color.FromArgb(settings.RgbPrimary)), Color.FromArgb(255, Color.FromArgb(settings.RgbSecondary)), settings.RgbSpeed <= 0 ? 1 : settings.RgbSpeed);

            // Güncelleme kontrolü: 15 sn sonra, sonra 6 saatte bir (tepsideyken de).
            updateTimer.Interval = 15000;
            updateTimer.Tick += delegate
            {
                updateTimer.Interval = 6 * 60 * 60 * 1000;
                updatesTab.LoadUpdates();
            };
            updateTimer.Start();
        }

        void SaveSettings()
        {
            try { settings.Save(Settings.DefaultPath()); } catch (Exception) { }
        }

        void OnUpdatesLoaded(FetchResult[] results)
        {
            if (results[0].Error != null || results[1].Error != null) return;
            var items = new System.Collections.Generic.List<UpdateItem>(results[0].Items);
            items.AddRange(results[1].Items);
            var fresh = UpdateTracker.Check(settings, items);
            SaveSettings();
            if (fresh.Count == 0) return;
            string text = fresh.Count == 1 ? fresh[0].Title + " " + fresh[0].Version : fresh.Count + " yeni güncelleme: " + fresh[0].Title + " ve diğerleri";
            if (Visible && WindowState != FormWindowState.Minimized)
                SetStatus("yeni güncelleme · " + text, Theme.Good);
            tray.BalloonTipTitle = "Fanatic · yeni güncelleme";
            tray.BalloonTipText = text + "\nGörmek ve indirmek için tıklayın.";
            tray.ShowBalloonTip(10000);
        }

        Control BuildBanner(string names)
        {
            var banner = new Panel { Dock = DockStyle.Top, Height = Theme.S(38), BackColor = Theme.Warn, Padding = new Padding(Theme.S(36), 0, Theme.S(20), 0) };
            var text = new Label
            {
                Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft, ForeColor = Theme.Bg, Font = Theme.Bold,
                Text = names + " çalışıyor. Fanatic ile aynı anda kullanmayın; fan modunu ve ayarları değiştirebilir.",
            };
            var close = new Label
            {
                Dock = DockStyle.Right, Width = Theme.S(80), TextAlign = ContentAlignment.MiddleRight, Cursor = Cursors.Hand,
                ForeColor = Theme.Bg, Font = Theme.Small, Text = "Kapat ✕",
            };
            close.Click += delegate { banner.Visible = false; };
            banner.Controls.Add(text);
            banner.Controls.Add(close);
            return banner;
        }

        void PaintRail(object sender, PaintEventArgs e)
        {
            var g = e.Graphics;
            Theme.Prepare(g);
            int x = Theme.S(26);
            Logo.Draw(g, new RectangleF(x, Theme.S(30), Theme.S(40), Theme.S(40)), true);
            Theme.DrawSpaced(g, "FANATIC", Theme.Caps, Theme.Text, x + Theme.S(52), Theme.S(34), Theme.S(3.2f));
            TextRenderer.DrawText(g, (model == "" ? "ASUS" : model) + " · BIOS " + (bios < 0 ? "?" : bios.ToString()), Theme.MonoSmall, new Point(x + Theme.S(52), Theme.S(54)), Theme.Dim);

            // ince ayırıcı ve canlı gösterge
            int y = rail.Height - Theme.S(160);
            using (var line = new Pen(Theme.Border)) g.DrawLine(line, x, y, rail.Width - x, y);
            TextRenderer.DrawText(g, "CANLI", Theme.Caps, new Point(x, y + Theme.S(14)), Theme.Dim);
            DrawReadout(g, "CPU", liveCpuT < 0 ? "—" : liveCpuT + "°", x, y + Theme.S(40));
            DrawReadout(g, "GPU", liveGpuT < 0 ? "—" : liveGpuT + "°", x + Theme.S(96), y + Theme.S(40));
            DrawReadout(g, "FAN", liveRpm < 0 ? "—" : liveRpm.ToString(), x, y + Theme.S(92));
            TextRenderer.DrawText(g, "v1.0", Theme.MonoSmall, new Point(rail.Width - x - Theme.S(30), y + Theme.S(118)), Theme.Dim);
        }

        static void DrawReadout(Graphics g, string label, string value, int x, int y)
        {
            TextRenderer.DrawText(g, label, Theme.MonoSmall, new Point(x, y), Theme.Dim);
            TextRenderer.DrawText(g, value, Theme.MonoBig, new Point(x - Theme.S(2), y + Theme.S(14)), Theme.Text);
        }

        void PaintPageHeader(object sender, PaintEventArgs e)
        {
            var g = e.Graphics;
            Theme.Prepare(g);
            int x = Theme.S(36);
            TextRenderer.DrawText(g, (currentTab + 1).ToString("00"), Theme.MonoSmall, new Point(x + Theme.S(2), Theme.S(26)), Theme.Dim);
            TextRenderer.DrawText(g, titles[currentTab], Theme.Display, new Point(x - Theme.S(3), Theme.S(36)), Theme.Text);
            var ts = TextRenderer.MeasureText(g, titles[currentTab], Theme.Display);
            TextRenderer.DrawText(g, subtitles[currentTab], Theme.Body, new Point(x + ts.Width + Theme.S(8), Theme.S(36) + ts.Height - Theme.S(30)), Theme.Muted);
        }

        // 0: Fan, 1: Güncellemeler, 2: Işık, 3: Sistem
        void ShowTab(int tab)
        {
            currentTab = tab;
            for (int i = 0; i < nav.Length; i++) nav[i].Selected = i == tab;
            content.SuspendLayout();
            content.Controls.Clear();
            content.Controls.Add(pages[tab]);
            content.ResumeLayout();
            pageHeader.Invalidate();
            if (tab == 1) updatesTab.EnsureLoaded();
        }

        void SetStatus(string text, Color color)
        {
            statusLabel.Text = DateTime.Now.ToString("HH:mm:ss") + "   " + text;
            statusLabel.ForeColor = color;
        }

        void BuildTray()
        {
            tray.Icon = Icon ?? SystemIcons.Application;
            tray.Text = "Fanatic";
            var menu = new ContextMenuStrip();
            menu.Items.Add("Fanatic'i aç", null, delegate { RestoreFromTray(); });
            menu.Items.Add(new ToolStripSeparator());
            var names = new[] { "Sessiz", "Dengeli", "Turbo" };
            for (int i = 0; i < 3; i++)
            {
                int index = i;
                menu.Items.Add(names[i], null, delegate { fanTab.SelectMode(index); }).Enabled = acpi.IsConnected;
            }
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add("Çıkış", null, delegate { Close(); });
            tray.ContextMenuStrip = menu;
            tray.DoubleClick += delegate { RestoreFromTray(); };
            tray.BalloonTipClicked += delegate { RestoreFromTray(); ShowTab(1); };
            tray.Visible = true;
        }

        public void RestoreFromTray()
        {
            Show();
            if (WindowState == FormWindowState.Minimized) WindowState = FormWindowState.Normal;
            fanTab.Paused = false;
            Activate();
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            if (WindowState == FormWindowState.Minimized && tray.Visible)
            {
                Hide();
                fanTab.Paused = true;
            }
            if (rail != null) rail.Invalidate();
        }

        // Windows ile başlarken (--tray): pencere açılmaz, tepsiye iner; kayıtlı şarj sınırı yeniden uygulanır.
        public void StartInTray()
        {
            startHidden = true;
            fanTab.Paused = true;
            if (settings.BatteryLimit > 0 && acpi.Supports(AsusAcpi.BatteryLimitId)) acpi.SetBatteryLimit(settings.BatteryLimit);
        }

        protected override void SetVisibleCore(bool value)
        {
            if (startHidden && !IsHandleCreated)
            {
                CreateHandle();
                value = false;
                startHidden = false;
            }
            base.SetVisibleCore(value);
        }

        // Pencereyi ekran dışında açar, birkaç saniye veri toplar, kendini PNG'ye çizer ve kapanır.
        public void CaptureOffscreen(string path, int tab, int seconds)
        {
            StartPosition = FormStartPosition.Manual;
            Location = new Point(-30000, -30000);
            ShowInTaskbar = false;
            tray.Visible = false;
            Shown += delegate
            {
                ShowTab(tab);
                var timer = new Timer { Interval = seconds * 1000 };
                timer.Tick += delegate
                {
                    timer.Stop();
                    var origin = PointToScreen(Point.Empty);
                    var client = new Rectangle(origin.X - Left, origin.Y - Top, ClientSize.Width, ClientSize.Height);
                    using (var full = new Bitmap(Width, Height))
                    {
                        DrawToBitmap(full, new Rectangle(Point.Empty, Size));
                        using (var bmp = full.Clone(client, full.PixelFormat))
                            bmp.Save(path, System.Drawing.Imaging.ImageFormat.Png);
                    }
                    Close();
                };
                timer.Start();
            };
        }

        // Ctrl+1..4: sekmeler
        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            Keys[] keys = { Keys.D1, Keys.D2, Keys.D3, Keys.D4 };
            for (int i = 0; i < keys.Length; i++)
                if (keyData == (Keys.Control | keys[i])) { ShowTab(i); return true; }
            return base.ProcessCmdKey(ref msg, keyData);
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            Theme.DarkTitleBar(Handle);
        }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            tray.Visible = false;
            tray.Dispose();
            updateTimer.Dispose();
            if (engine != null)
            {
                var fx = engine.Current;
                engine.Dispose();
                // Yazılım efekti kapanınca klavye son rengiyle donmasın: ana renkte sabit bırak.
                if (fx != null && !fx.IsHardware && light != null)
                    try { light.SetHardwareMode(AuraModes.Static, Color.FromArgb(255, Color.FromArgb(settings.RgbPrimary == 0 ? -1 : settings.RgbPrimary)), 1); } catch (Exception) { }
            }
            var hid = light as IDisposable;
            if (hid != null) hid.Dispose();
            fanTab.Dispose();
            updatesTab.Dispose();
            lightTab.Dispose();
            systemTab.Dispose();
            acpi.Dispose();
            base.OnFormClosed(e);
        }
    }
}
