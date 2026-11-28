using System;
using System.Drawing;
using System.Windows.Forms;

namespace Fanatic.UI
{
    class MainForm : Form
    {
        readonly AsusAcpi acpi;
        readonly FanTab fanTab;
        readonly UpdatesTab updatesTab;
        readonly SystemTab systemTab;
        readonly FlatButton systemButton = new FlatButton("Sistem");
        readonly FlatButton fanButton = new FlatButton("Fan");
        readonly FlatButton updatesButton = new FlatButton("Güncellemeler") { };
        readonly Panel content = new Panel();
        readonly Label statusLabel = new Label();
        readonly string subtitle;
        readonly NotifyIcon tray = new NotifyIcon();
        readonly Settings settings;
        bool startHidden;

        public MainForm()
        {
            Theme.Init(this);
            Text = "Fanatic";
            BackColor = Theme.Bg;
            ForeColor = Theme.Text;
            Font = Theme.Body;
            StartPosition = FormStartPosition.CenterScreen;
            ClientSize = new Size(Theme.S(1040), Theme.S(880));
            MinimumSize = new Size(Theme.S(980), Theme.S(820));
            try { Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }

            string model = SystemInfo.ReadModel();
            int bios = SystemInfo.ParseBiosVersion(SystemInfo.ReadBiosRaw());
            subtitle = (model == "" ? "Model okunamadı" : model) + "   ·   BIOS " + (bios < 0 ? "?" : bios.ToString()) + "   ·   ASUS laptoplar için fan ve güncelleme aracı";

            acpi = new AsusAcpi();
            settings = Settings.Load(Settings.DefaultPath());
            Action<string, Color> setStatus = SetStatus;
            fanTab = new FanTab(acpi, settings, setStatus);
            string effective = string.IsNullOrEmpty(settings.ModelOverride) ? model : settings.ModelOverride;
            updatesTab = new UpdatesTab(effective, bios, setStatus);
            systemTab = new SystemTab(acpi, settings, model, bios, delegate (string m) { updatesTab.SetModel(m); }, setStatus);

            content.Dock = DockStyle.Fill;
            content.BackColor = Theme.Bg;
            content.Padding = new Padding(Theme.S(24), Theme.S(8), Theme.S(24), Theme.S(12));

            var header = new Panel { Dock = DockStyle.Top, Height = Theme.S(88), BackColor = Theme.Bg };
            header.Paint += PaintHeader;
            fanButton.Anchor = updatesButton.Anchor = systemButton.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            fanButton.Width = Theme.S(96);
            updatesButton.Width = Theme.S(150);
            systemButton.Width = Theme.S(100);
            fanButton.Height = updatesButton.Height = systemButton.Height = Theme.S(36);
            header.Controls.Add(fanButton);
            header.Controls.Add(updatesButton);
            header.Controls.Add(systemButton);
            header.Resize += delegate
            {
                systemButton.Location = new Point(header.Width - Theme.S(24) - systemButton.Width, Theme.S(26));
                updatesButton.Location = new Point(systemButton.Left - Theme.S(8) - updatesButton.Width, Theme.S(26));
                fanButton.Location = new Point(updatesButton.Left - Theme.S(8) - fanButton.Width, Theme.S(26));
            };
            fanButton.Click += delegate { ShowTab(0); };
            updatesButton.Click += delegate { ShowTab(1); };
            systemButton.Click += delegate { ShowTab(2); };

            var statusBar = new Panel { Dock = DockStyle.Bottom, Height = Theme.S(32), BackColor = Theme.Panel, Padding = new Padding(Theme.S(24), 0, Theme.S(24), 0) };
            statusLabel.Dock = DockStyle.Fill;
            statusLabel.TextAlign = ContentAlignment.MiddleLeft;
            statusLabel.Font = Theme.Small;
            statusLabel.ForeColor = Theme.Muted;
            statusLabel.Text = acpi.IsConnected
                ? (acpi.SupportsFanCurves ? "Hazır. Özel fan eğrisi destekleniyor." : "Hazır. Bu modelde fanı performans modu yönetir.")
                : "ASUS donanım sürücüsü bulunamadı; fan kontrolü kapalı.";
            statusBar.Controls.Add(statusLabel);

            Controls.Add(content);
            Controls.Add(statusBar);
            var conflicts = SystemInfo.RunningConflicts();
            if (conflicts.Count > 0) Controls.Add(BuildBanner(string.Join(" ve ", conflicts)));
            Controls.Add(header);

            ShowTab(0);
            BuildTray();
            updatesTab.Loaded = OnUpdatesLoaded;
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
                SetStatus(error ?? "Fanatic artık Windows açılınca tepside başlayacak. Sistem sekmesinden kapatabilirsiniz.", error == null ? Theme.Good : Theme.Bad);
            }
            else if (AutoStart.IsEnabled() && AutoStart.StoredCommand() != AutoStart.Command(exe))
            {
                AutoStart.Set(true, exe);   // exe taşındıysa başlangıç kaydını düzelt
            }

            // Güncelleme kontrolü: 15 sn sonra, sonra 6 saatte bir (tepsideyken de).
            updateTimer.Interval = 15000;
            updateTimer.Tick += delegate
            {
                updateTimer.Interval = 6 * 60 * 60 * 1000;
                updatesTab.LoadUpdates();
            };
            updateTimer.Start();
        }

        readonly Timer updateTimer = new Timer();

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
                SetStatus("Yeni güncelleme: " + text + ". Güncellemeler sekmesinden indirebilirsiniz.", Theme.Good);
            tray.BalloonTipTitle = "Fanatic · yeni güncelleme";
            tray.BalloonTipText = text + "\nGörmek ve indirmek için tıklayın.";
            tray.ShowBalloonTip(10000);
        }
        Control BuildBanner(string names)
        {
            var banner = new Panel { Dock = DockStyle.Top, Height = Theme.S(40), BackColor = Theme.Warn, Padding = new Padding(Theme.S(24), 0, Theme.S(16), 0) };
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

        void PaintHeader(object sender, PaintEventArgs e)
        {
            var g = e.Graphics;
            Theme.Prepare(g);
            Logo.Draw(g, new RectangleF(Theme.S(24), Theme.S(18), Theme.S(52), Theme.S(52)), true);
            TextRenderer.DrawText(g, "Fanatic", Theme.Title, new Point(Theme.S(88), Theme.S(16)), Theme.Text);
            TextRenderer.DrawText(g, subtitle, Theme.Small, new Point(Theme.S(91), Theme.S(52)), Theme.Muted);
        }

        // 0: Fan, 1: Güncellemeler, 2: Sistem
        void ShowTab(int tab)
        {
            fanButton.Selected = tab == 0;
            updatesButton.Selected = tab == 1;
            systemButton.Selected = tab == 2;
            content.SuspendLayout();
            content.Controls.Clear();
            content.Controls.Add(tab == 0 ? (Control)fanTab : tab == 1 ? (Control)updatesTab : systemTab);
            content.ResumeLayout();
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

        // Ctrl+1: Fan, Ctrl+2: Güncellemeler, Ctrl+3: Sistem
        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            if (keyData == (Keys.Control | Keys.D1)) { ShowTab(0); return true; }
            if (keyData == (Keys.Control | Keys.D2)) { ShowTab(1); return true; }
            if (keyData == (Keys.Control | Keys.D3)) { ShowTab(2); return true; }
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
            fanTab.Dispose();
            updatesTab.Dispose();
            systemTab.Dispose();
            acpi.Dispose();
            base.OnFormClosed(e);
        }
    }
}
