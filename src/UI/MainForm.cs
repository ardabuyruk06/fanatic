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
        readonly PowerTab powerTab;
        readonly NavItem[] nav;
        readonly Control[] pages;
        readonly string[] titles = { L.T("Fan"), L.T("Güncellemeler"), L.T("Işık"), L.T("Sistem"), L.T("Güç") };
        readonly string[] subtitles = new string[5];

        readonly Panel rail = new Panel();
        readonly Panel pageHeader = new Panel();
        readonly Panel content = new Panel();
        readonly Label statusLabel = new Label();
        readonly NotifyIcon tray = new NotifyIcon();
        readonly Timer updateTimer = new Timer();
        readonly string model;
        readonly int bios;
        int currentTab;
        readonly UpdateAlertPanel alertPanel = new UpdateAlertPanel();
        readonly BellButton bell = new BellButton();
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
            powerTab = new PowerTab(acpi, settings, setStatus);
            pages = new Control[] { fanTab, updatesTab, lightTab, systemTab, powerTab };

            subtitles[0] = acpi.SupportsFanCurves ? L.T("Performans modu, fan eğrisi, canlı devir ve sıcaklık") : L.T("Performans modu, canlı devir ve sıcaklık");
            subtitles[1] = UpdatesSubtitle(effective);
            subtitles[2] = light == null ? L.F("{0} klavye efekti · bu laptopta ışık bulunamadı", Lights.All.Count) : L.F("{0} klavye efekti · {1}", Lights.All.Count, light.Name);
            subtitles[3] = L.T("Ekran, batarya, fan testi ve başlangıç");
            subtitles[4] = L.T("Prizde ve pilde ayrı performans; pilde kasmaya karşı");

            // --- sol menü ---
            rail.Dock = DockStyle.Left;
            rail.Width = Theme.S(236);
            rail.BackColor = Theme.Rail;
            rail.Paint += PaintRail;
            nav = new[] { new NavItem("01", titles[0]), new NavItem("02", titles[1]), new NavItem("03", titles[2]), new NavItem("04", titles[3]), new NavItem("05", titles[4]) };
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
                ? (acpi.SupportsFanCurves ? L.T("hazır · özel fan eğrisi destekleniyor") : L.T("hazır · bu modelde fanı performans modu yönetir"))
                : L.T("ASUS donanım sürücüsü bulunamadı · fan kontrolü kapalı");
            statusBar.Controls.Add(statusLabel);

            right.Controls.Add(content);
            right.Controls.Add(pageHeader);
            var conflicts = SystemInfo.RunningConflicts();
            if (conflicts.Count > 0) right.Controls.Add(BuildBanner(string.Join(L.T(" ve "), conflicts.ConvertAll(L.T))));
            right.Controls.Add(statusBar);
            right.Controls.Add(alertPanel);

            bell.Location = new Point(rail.Width - Theme.S(50), Theme.S(94));
            bell.Click += delegate
            {
                if (alertPanel.Count > 0) alertPanel.Visible = !alertPanel.Visible;
                else SetStatus(L.T("yeni güncelleme yok"), Theme.Muted);
            };
            rail.Controls.Add(bell);
            alertPanel.Changed += delegate { bell.Count = alertPanel.Count; };

            Controls.Add(right);
            Controls.Add(rail);

            fanTab.Sampled += delegate (int cpuRpm, int gpuRpm, int cpuT, int gpuT)
            {
                liveCpuT = cpuT; liveGpuT = gpuT; liveRpm = Math.Max(cpuRpm, gpuRpm);
                lightTab.SetTemperature(cpuT);
                FeedTemps(cpuT, gpuT);
                rail.Invalidate(new Rectangle(0, rail.Height - Theme.S(170), rail.Width, Theme.S(170)));
            };

            ShowTab(0);
            BuildTray();
            updatesTab.Loaded = OnUpdatesLoaded;
        }

        string UpdatesSubtitle(string m)
        {
            return L.F("ASUS'un resmi sunucusundan · {0} · BIOS {1}", m == "" ? L.T("model okunamadı") : m, bios < 0 ? "?" : bios.ToString());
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
                SetStatus(error ?? L.T("Fanatic artık Windows açılınca tepside başlayacak · Sistem sekmesinden kapatabilirsiniz"), error == null ? Theme.Good : Theme.Bad);
            }
            else if (AutoStart.IsEnabled() && AutoStart.StoredCommand() != AutoStart.Command(exe))
            {
                AutoStart.Set(true, exe);   // exe taşındıysa başlangıç kaydını düzelt
            }

            // Kayıtlı ışık efektini geri getir (kullanıcı bir efekt seçtiyse).
            var fx = Lights.Find(settings.RgbEffect ?? "");
            if (engine != null && fx != null)
            {
                engine.Start(fx, Color.FromArgb(255, Color.FromArgb(settings.RgbPrimary)), Color.FromArgb(255, Color.FromArgb(settings.RgbSecondary)), settings.RgbSpeed <= 0 ? 1 : settings.RgbSpeed);
                if (ReactiveEffects.IsReactive(fx)) KeyHook.Start();
            }

            // Güncelleme kontrolü: 15 sn sonra, sonra 6 saatte bir (tepsideyken de).
            updateTimer.Interval = 15000;
            updateTimer.Tick += delegate
            {
                updateTimer.Interval = 6 * 60 * 60 * 1000;
                updatesTab.LoadUpdates();
            };
            updateTimer.Start();

            // Güç profilleri: açılışta ve prize takınca / çıkarınca etkin kaynağın profili.
            if (settings.PowerAuto) powerTab.ApplyCurrent();
            Microsoft.Win32.SystemEvents.PowerModeChanged += OnPowerModeChanged;
            StartWatchers();
        }

        void OnPowerModeChanged(object sender, Microsoft.Win32.PowerModeChangedEventArgs e)
        {
            if (e.Mode != Microsoft.Win32.PowerModes.StatusChange) return;
            try
            {
                BeginInvoke(new Action(delegate
                {
                    powerTab.RefreshAll();
                    if (settings.PowerAuto) powerTab.ApplyCurrent();
                }));
            }
            catch (InvalidOperationException) { }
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
            alertPanel.Add(fresh);
            if (Visible && WindowState != FormWindowState.Minimized) alertPanel.Visible = true;
            string text = fresh.Count == 1 ? fresh[0].Title + " " + fresh[0].Version : L.F("{0} yeni güncelleme: {1} ve diğerleri", fresh.Count, fresh[0].Title);
            if (Visible && WindowState != FormWindowState.Minimized)
                SetStatus(L.F("yeni güncelleme · {0}", text), Theme.Good);
            tray.BalloonTipTitle = L.T("Fanatic · yeni güncelleme");
            tray.BalloonTipText = L.F("{0}\nGörmek ve indirmek için tıklayın.", text);
            tray.ShowBalloonTip(10000);
        }

        Control BuildBanner(string names)
        {
            var banner = new Panel { Dock = DockStyle.Top, Height = Theme.S(38), BackColor = Theme.Warn, Padding = new Padding(Theme.S(36), 0, Theme.S(20), 0) };
            var text = new Label
            {
                Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft, ForeColor = Theme.Bg, Font = Theme.Bold,
                Text = L.F("{0} çalışıyor. Fanatic ile aynı anda kullanmayın; fan modunu ve ayarları değiştirebilir.", names),
            };
            var close = new Label
            {
                Dock = DockStyle.Right, Width = Theme.S(80), TextAlign = ContentAlignment.MiddleRight, Cursor = Cursors.Hand,
                ForeColor = Theme.Bg, Font = Theme.Small, Text = L.T("Kapat ✕"),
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
            TextRenderer.DrawText(g, L.T("CANLI"), Theme.Caps, new Point(x, y + Theme.S(14)), Theme.Dim);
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
            TextRenderer.DrawText(g, (currentTab + 1).ToString("00"), Theme.MonoSmall, new Point(x + Theme.S(2), Theme.S(26)), Theme.Signal);
            float k = 1 - (float)Math.Pow(1 - headerAnim, 3);   // yumuşak yavaşlama
            using (var b = new SolidBrush(Theme.Signal)) g.FillRectangle(b, x + Theme.S(24), Theme.S(32), Theme.S(56) * k, Theme.S(2));
            TextRenderer.DrawText(g, titles[currentTab], Theme.Display, new Point(x - Theme.S(3), Theme.S(36)), Theme.Text);
            var ts = TextRenderer.MeasureText(g, titles[currentTab], Theme.Display);
            TextRenderer.DrawText(g, subtitles[currentTab], Theme.Body, new Point(x + ts.Width + Theme.S(8), Theme.S(36) + ts.Height - Theme.S(30)), Theme.Muted);
        }

        // 0: Fan, 1: Güncellemeler, 2: Işık, 3: Sistem
        float headerAnim = 1;
        readonly Timer headerTimer = new Timer { Interval = 15 };

        void ShowTab(int tab)
        {
            headerAnim = 0;
            if (!headerTimer.Enabled)
            {
                headerTimer.Tick -= HeaderTick;
                headerTimer.Tick += HeaderTick;
                headerTimer.Start();
            }
            currentTab = tab;
            for (int i = 0; i < nav.Length; i++) nav[i].Selected = i == tab;
            content.SuspendLayout();
            content.Controls.Clear();
            content.Controls.Add(pages[tab]);
            content.ResumeLayout();
            pageHeader.Invalidate();
            if (tab == 1) updatesTab.EnsureLoaded();
        }

        void HeaderTick(object sender, EventArgs e)
        {
            headerAnim = Math.Min(1, headerAnim + 0.07f);
            pageHeader.Invalidate(new Rectangle(0, 0, pageHeader.Width, Theme.S(40)));
            if (headerAnim >= 1) headerTimer.Stop();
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
            menu.Items.Add(L.T("Fanatic'i aç"), null, delegate { RestoreFromTray(); });
            menu.Items.Add(new ToolStripSeparator());
            var names = new[] { L.T("Sessiz"), L.T("Dengeli"), L.T("Turbo") };
            for (int i = 0; i < 3; i++)
            {
                int index = i;
                menu.Items.Add(names[i], null, delegate { fanTab.SelectMode(index); }).Enabled = acpi.IsConnected;
            }
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add(L.T("Çıkış"), null, delegate { Close(); });
            tray.ContextMenuStrip = menu;
            tray.DoubleClick += delegate { RestoreFromTray(); };
            tray.BalloonTipClicked += delegate { RestoreFromTray(); ShowTab(1); if (alertPanel.Count > 0) alertPanel.Visible = true; };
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
        bool capturing;

        public void CaptureOffscreen(string path, int tab, int seconds)
        {
            capturing = true;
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

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == HotKeys.WM_HOTKEY && m.WParam.ToInt32() == HotKeys.ModeCycleId && acpi.IsConnected)
            {
                int next = HotKeys.NextMode(settings.Mode);
                int index = next == AsusAcpi.ModeSilent ? 0 : next == AsusAcpi.ModeBalanced ? 1 : 2;
                fanTab.SelectMode(index);
                string[] names = { L.T("Sessiz"), L.T("Dengeli"), L.T("Turbo") };
                Osd.ShowMessage(names[index], L.T("Performans modu · Ctrl+Alt+F"));
            }
            base.WndProc(ref m);
        }

        // --- oyun algılama ve sıcaklık uyarısı ---
        readonly Timer watchTimer = new Timer { Interval = 5000 };
        readonly TempAlert tempAlert = new TempAlert(95, 90, 30, 600);
        bool gameOn;
        int gameMissing;
        int modeBeforeGame;

        void StartWatchers()
        {
            watchTimer.Tick += delegate
            {
                if (settings.GameDetect) CheckGame();
                else if (gameOn) EndGame();
                // pencere gizliyken sensör örnekleyici durur: oyun sırasında sıcaklığı buradan izle
                if (settings.TempAlert && fanTab.Paused && gameOn)
                    System.Threading.ThreadPool.QueueUserWorkItem(delegate
                    {
                        int c = Sensors.CpuTemp(), g = Sensors.GpuTemp();
                        try { BeginInvoke(new Action(delegate { FeedTemps(c, g); })); } catch (InvalidOperationException) { }
                    });
            };
            watchTimer.Start();
        }

        void CheckGame()
        {
            string name = GameDetector.ForegroundProcessName();
            bool game = GameDetector.IsGame(GameDetector.QueryState(), name, settings.GameList);
            if (game && !gameOn)
            {
                gameOn = true;
                PowerProfile.GameRunning = true;
                gameMissing = 0;
                modeBeforeGame = settings.Mode;
                acpi.SetMode(AsusAcpi.ModeTurbo);
                if (!PowerTab.OnAc())
                    System.Threading.ThreadPool.QueueUserWorkItem(delegate { PowerProfile.BatteryGaming().Apply(acpi, false); });
                Notify(L.F("Oyun algılandı: {0} · Turbo", name));
            }
            else if (game) gameMissing = 0;
            else if (gameOn && ++gameMissing >= 2) EndGame();
        }

        void EndGame()
        {
            gameOn = false;
            PowerProfile.GameRunning = false;
            if (settings.PowerAuto) powerTab.ApplyCurrent();
            else acpi.SetMode(modeBeforeGame);
            SetStatus(L.T("Oyun kapandı, önceki ayarlara dönüldü."), Theme.Muted);
        }

        void FeedTemps(int cpuT, int gpuT)
        {
            if (!settings.TempAlert) return;
            var msg = tempAlert.Feed(cpuT, gpuT, ReactiveLight.Now());
            if (msg != null) Notify(msg);
        }

        void Notify(string text)
        {
            SetStatus(text, Theme.Good);
            if (!Visible || WindowState == FormWindowState.Minimized || gameOn)
            {
                tray.BalloonTipTitle = "Fanatic";
                tray.BalloonTipText = text;
                tray.ShowBalloonTip(6000);
            }
        }

        // Ctrl+1..4: sekmeler
        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            Keys[] keys = { Keys.D1, Keys.D2, Keys.D3, Keys.D4, Keys.D5 };
            for (int i = 0; i < keys.Length; i++)
                if (keyData == (Keys.Control | keys[i])) { ShowTab(i); return true; }
            return base.ProcessCmdKey(ref msg, keyData);
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            Theme.DarkTitleBar(Handle);
            if (!capturing && !HotKeys.RegisterModeCycle(Handle)) SetStatus(L.T("Ctrl+Alt+F kısayolu başka bir program tarafından kullanılıyor."), Theme.Muted);
        }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            tray.Visible = false;
            tray.Dispose();
            updateTimer.Dispose();
            if (engine != null)
            {
                var fx = engine.Current;
                KeyHook.Stop();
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
            Microsoft.Win32.SystemEvents.PowerModeChanged -= OnPowerModeChanged;
            watchTimer.Dispose();
            headerTimer.Dispose();
            if (IsHandleCreated) HotKeys.Unregister(Handle);
            systemTab.Dispose();
            powerTab.Dispose();
            acpi.Dispose();
            base.OnFormClosed(e);
        }
    }
}
