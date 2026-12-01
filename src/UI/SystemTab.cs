using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Threading;
using System.Windows.Forms;

namespace Fanatic.UI
{
    // Laptop bilgisi ve elle model girişi, ekran yenileme hızı, fan testi, MyASUS bağlantısı.
    class SystemTab : UserControl
    {
        const string MyAsusPackage = "B9ECED6F.MyASUS_qmba6cd70vzyy";
        const string MyAsusStore = "ms-windows-store://pdp/?productid=9N7R5S6B0ZZH";
        const string SupportUrl = "https://www.asus.com/support/download-center/";
        const int FanTestSeconds = 15;

        readonly AsusAcpi acpi;
        readonly Settings settings;
        readonly string detectedModel;
        readonly Action<string> onModelChanged;
        readonly Action<string, Color> status;

        readonly Label usedModel = new Label();
        readonly TextBox modelBox = new TextBox();
        readonly FlowLayoutPanel rateButtons = new FlowLayoutPanel();
        readonly Label rateInfo = new Label();
        readonly FlatButton fanTestButton = new FlatButton(L.T("Testi başlat")) { Primary = true, Width = Theme.S(150) };
        readonly Label fanTestResult = new Label();
        bool testing;

        public SystemTab(AsusAcpi acpi, Settings settings, string detectedModel, int bios, Action<string> onModelChanged, Action<string, Color> status)
        {
            this.acpi = acpi;
            this.settings = settings;
            this.detectedModel = detectedModel;
            this.onModelChanged = onModelChanged;
            this.status = status;
            BackColor = Theme.Bg;
            Dock = DockStyle.Fill;

            var grid = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 3, RowCount = 2, BackColor = Theme.Bg };
            for (int i = 0; i < 3; i++) grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.33f));
            grid.RowStyles.Add(new RowStyle(SizeType.Percent, 60));
            grid.RowStyles.Add(new RowStyle(SizeType.Percent, 40));
            grid.Controls.Add(Wrap(BuildInfo(bios), 0, 0), 0, 0);
            grid.Controls.Add(Wrap(BuildDisplay(), 1, 0), 1, 0);
            grid.Controls.Add(Wrap(BuildBattery(), 2, 0), 2, 0);
            grid.Controls.Add(Wrap(BuildFanTest(), 0, 1), 0, 1);
            var asus = Wrap(BuildAsus(), 2, 1);
            grid.Controls.Add(asus, 1, 1);
            grid.SetColumnSpan(asus, 2);
            Controls.Add(grid);
        }

        static Card Wrap(Control body, int col, int row)
        {
            var card = new Card
            {
                Dock = DockStyle.Fill,
                Margin = new Padding(col == 0 ? 0 : Theme.S(6), row == 0 ? 0 : Theme.S(6), col == 2 ? 0 : Theme.S(6), row == 0 ? Theme.S(6) : 0),
                Padding = new Padding(Theme.S(20)),
            };
            body.Dock = DockStyle.Fill;
            card.Controls.Add(body);
            return card;
        }

        static FlowLayoutPanel Stack()
        {
            return new FlowLayoutPanel { FlowDirection = FlowDirection.TopDown, WrapContents = false, BackColor = Theme.Panel };
        }

        static Label Heading(string text)
        {
            return new Label { Text = text, Font = Theme.H2, ForeColor = Theme.Text, AutoSize = true, Margin = new Padding(0, 0, 0, Theme.S(10)) };
        }

        static Label Line(string text, Color color)
        {
            return new Label { Text = text, Font = Theme.Body, ForeColor = color, AutoSize = true, MaximumSize = new Size(Theme.S(285), 0), Margin = new Padding(0, Theme.S(2), 0, Theme.S(2)) };
        }

        // ---- Laptop bilgisi ve model girişi ----
        Control BuildInfo(int bios)
        {
            var s = Stack();
            s.Controls.Add(Heading(L.T("Laptop bilgisi")));
            s.Controls.Add(Line(L.F("Algılanan model:  {0}", detectedModel == "" ? L.T("okunamadı") : detectedModel), Theme.Muted));
            usedModel.Font = Theme.Bold;
            usedModel.ForeColor = Theme.Text;
            usedModel.AutoSize = true;
            usedModel.Margin = new Padding(0, Theme.S(2), 0, Theme.S(2));
            s.Controls.Add(usedModel);
            s.Controls.Add(Line("BIOS:  " + (bios < 0 ? L.T("okunamadı") : bios.ToString()), Theme.Muted));
            s.Controls.Add(Line(L.F("İşlemci:  {0}", Clean(SystemInfo.ReadWmi("Win32_Processor", "Name"))), Theme.Muted));
            s.Controls.Add(Line(L.F("Ekran kartı:  {0}", Clean(SystemInfo.ReadWmi("Win32_VideoController", "Name"))), Theme.Muted));
            s.Controls.Add(Line(L.F("Bellek:  {0}", RamText()), Theme.Muted));

            s.Controls.Add(new Label
            {
                Text = L.T("MODELİ ELLE GİR"), Font = Theme.Small, ForeColor = Theme.Muted, AutoSize = true, Margin = new Padding(0, Theme.S(10), 0, Theme.S(4)),
            });
            s.Controls.Add(Line(L.T("Yanlışsa doğrusunu yazın; güncellemeler bununla aranır."), Theme.Muted));

            var row = new FlowLayoutPanel { AutoSize = true, BackColor = Theme.Panel, Margin = new Padding(0, Theme.S(6), 0, 0), WrapContents = false };
            modelBox.Width = Theme.S(92);
            modelBox.Font = Theme.Bold;
            modelBox.BackColor = Theme.Panel2;
            modelBox.ForeColor = Theme.Text;
            modelBox.BorderStyle = BorderStyle.FixedSingle;
            modelBox.CharacterCasing = CharacterCasing.Upper;
            modelBox.MaxLength = 20;
            modelBox.Margin = new Padding(0, Theme.S(6), Theme.S(8), 0);
            modelBox.Text = settings.ModelOverride ?? "";
            modelBox.KeyDown += delegate (object o, KeyEventArgs e) { if (e.KeyCode == Keys.Enter) { e.SuppressKeyPress = true; SaveModel(); } };
            var save = new FlatButton(L.T("Kaydet")) { Width = Theme.S(76), Margin = new Padding(0, 0, Theme.S(8), 0) };
            var auto = new FlatButton(L.T("Otomatik")) { Width = Theme.S(86), Margin = new Padding(0) };
            save.Click += delegate { SaveModel(); };
            auto.Click += delegate { modelBox.Text = ""; SaveModel(); };
            row.Controls.Add(modelBox);
            row.Controls.Add(save);
            row.Controls.Add(auto);
            s.Controls.Add(row);
            ShowUsedModel();
            return s;
        }

        public string EffectiveModel()
        {
            return string.IsNullOrEmpty(settings.ModelOverride) ? detectedModel : settings.ModelOverride;
        }

        void ShowUsedModel()
        {
            string m = EffectiveModel() == "" ? L.T("yok") : EffectiveModel();
            usedModel.Text = string.IsNullOrEmpty(settings.ModelOverride) ? L.F("Kullanılan model:  {0}  (otomatik)", m) : L.F("Kullanılan model:  {0}  (elle girildi)", m);
        }

        void SaveModel()
        {
            string typed = modelBox.Text.Trim();
            string normalized = SystemInfo.NormalizeModel(typed);
            if (typed != "" && normalized == "")
            {
                status(L.T("Geçersiz model. Yalnızca harf ve rakam, 2–20 karakter (ör. FX506HC)."), Theme.Bad);
                return;
            }
            string before = EffectiveModel();
            settings.ModelOverride = normalized == "" ? null : normalized;
            // Yeni modelin tüm güncellemeleri "yeni" sayılıp bildirim yağmasın: bir sonraki kontrol sessizce başlar.
            if (EffectiveModel() != before) settings.SeenUpdates = null;
            modelBox.Text = normalized;
            try { settings.Save(Settings.DefaultPath()); }
            catch (Exception e) { status(L.F("Ayarlar kaydedilemedi: {0}", e.Message), Theme.Bad); return; }
            ShowUsedModel();
            onModelChanged(EffectiveModel());
            status(L.F("Model: {0}. Güncellemeler sekmesi bu modelle yenilenecek.", EffectiveModel()), Theme.Good);
        }

        static string Clean(string s)
        {
            return string.IsNullOrWhiteSpace(s) ? L.T("okunamadı") : System.Text.RegularExpressions.Regex.Replace(s.Replace("(R)", "").Replace("(TM)", "").Replace(" CPU", "").Trim(), @"\s+", " ");
        }

        static string RamText()
        {
            long bytes;
            return long.TryParse(SystemInfo.ReadWmi("Win32_ComputerSystem", "TotalPhysicalMemory"), out bytes)
                ? Math.Round(bytes / 1073741824.0) + " GB" : L.T("okunamadı");
        }

        // ---- Ekran yenileme hızı ----
        Control BuildDisplay()
        {
            var s = Stack();
            s.Controls.Add(Heading(L.T("Ekran yenileme hızı")));
            s.Controls.Add(Line(L.T("Oyunda yüksek hız akıcılık verir; pilde düşük hız pil süresini uzatır."), Theme.Muted));
            rateButtons.AutoSize = true;
            rateButtons.MaximumSize = new Size(Theme.S(290), 0);
            rateButtons.BackColor = Theme.Panel;
            rateButtons.Margin = new Padding(0, Theme.S(12), 0, Theme.S(8));
            rateInfo.AutoSize = true;
            rateInfo.ForeColor = Theme.Muted;
            rateInfo.Font = Theme.Small;
            s.Controls.Add(rateButtons);
            s.Controls.Add(rateInfo);
            RefreshRates();

            int od = acpi.GetOverdrive();
            var overdrive = new FlatButton(OverdriveText(od == 1)) { Width = Theme.S(200), Selected = od == 1, Enabled = od >= 0, Margin = new Padding(0, Theme.S(14), 0, Theme.S(6)) };
            overdrive.Click += delegate
            {
                bool on = !overdrive.Selected;
                if (acpi.SetOverdrive(on)) { overdrive.Selected = on; overdrive.Text = OverdriveText(on); status(on ? L.T("Ekran overdrive açıldı.") : L.T("Ekran overdrive kapatıldı."), Theme.Good); }
                else status(L.T("BIOS overdrive ayarını kabul etmedi."), Theme.Bad);
            };
            s.Controls.Add(overdrive);
            s.Controls.Add(Line(od < 0 ? L.T("Bu ekran overdrive desteklemiyor.") : L.T("Overdrive hızlı hareketlerdeki gölgelenmeyi azaltır."), Theme.Muted));
            return s;
        }

        void RefreshRates()
        {
            rateButtons.Controls.Clear();
            var rates = Display.RefreshRates();
            int current = Display.CurrentRate();
            foreach (var hz in rates)
            {
                int rate = hz;
                var b = new FlatButton(hz + " Hz") { Width = Theme.S(84), Selected = hz == current, Margin = new Padding(0, 0, Theme.S(8), Theme.S(8)) };
                b.Click += delegate { ApplyRate(rate); };
                rateButtons.Controls.Add(b);
            }
            rateInfo.Text = rates.Count == 0 ? L.T("Ekran modları okunamadı.") : L.F("Şu an: {0} Hz", current);
        }

        void ApplyRate(int hz)
        {
            var error = Display.SetRate(hz);
            if (error == null) status(L.F("Ekran {0} Hz'e ayarlandı.", hz), Theme.Good);
            else status(error, Theme.Bad);
            RefreshRates();
        }

        static string OverdriveText(bool on) { return L.F("Overdrive: {0}", on ? L.T("Açık") : L.T("Kapalı")); }

        // ---- Batarya şarj sınırı ----
        readonly Label batteryInfo = new Label();
        readonly List<FlatButton> limitButtons = new List<FlatButton>();

        Control BuildBattery()
        {
            var s = Stack();
            s.Controls.Add(Heading(L.T("Batarya şarj sınırı")));
            bool supported = acpi.Supports(AsusAcpi.BatteryLimitId);
            s.Controls.Add(Line(supported
                ? L.T("Laptop çoğunlukla prizdeyse %80 sınırı batarya ömrünü uzatır. Yolda tam şarj için %100 seçin.")
                : L.T("Bu modelin BIOS'u şarj sınırını desteklemiyor."), Theme.Muted));
            var row = new FlowLayoutPanel { AutoSize = true, BackColor = Theme.Panel, Margin = new Padding(0, Theme.S(12), 0, Theme.S(8)), MaximumSize = new Size(Theme.S(290), 0) };
            foreach (var pct in new[] { 60, 80, 100 })
            {
                int p = pct;
                var b = new FlatButton(L.F("%{0}", pct)) { Width = Theme.S(80), Enabled = supported, Selected = settings.BatteryLimit == pct, Margin = new Padding(0, 0, Theme.S(8), Theme.S(8)) };
                b.Click += delegate { SetLimit(p); };
                limitButtons.Add(b);
                row.Controls.Add(b);
            }
            s.Controls.Add(row);
            batteryInfo.AutoSize = true;
            batteryInfo.MaximumSize = new Size(Theme.S(285), 0);
            batteryInfo.Font = Theme.Small;
            batteryInfo.ForeColor = Theme.Muted;
            s.Controls.Add(batteryInfo);
            ShowBattery();
            return s;
        }

        void SetLimit(int pct)
        {
            if (!acpi.SetBatteryLimit(pct)) { status(L.T("BIOS şarj sınırını kabul etmedi."), Theme.Bad); return; }
            settings.BatteryLimit = pct;
            try { settings.Save(Settings.DefaultPath()); } catch (Exception) { }
            foreach (var b in limitButtons) b.Selected = b.Text == L.F("%{0}", pct);
            ShowBattery();
            status(L.F("Şarj sınırı %{0} olarak ayarlandı.", pct), Theme.Good);
        }

        void ShowBattery()
        {
            var charge = SystemInfo.ReadWmi("Win32_Battery", "EstimatedChargeRemaining");
            batteryInfo.Text = L.F("Şu an: {0}", charge == "" ? L.T("okunamadı") : L.F("%{0} dolu", charge)) +
                (settings.BatteryLimit > 0 ? L.F("   ·   Sınır: %{0}", settings.BatteryLimit) : "") +
                "\r\n" + L.T("Bazı modeller sınırı yeniden başlatınca sıfırlar. \"Windows ile başlat\" açıksa Fanatic her açılışta yeniden uygular.");
        }

        // ---- Klavye ışığı ----
        Control BuildKeyboard()
        {
            var s = Stack();
            s.Controls.Add(Heading(L.T("Klavye ışığı")));
            bool supported = acpi.Supports(AsusAcpi.KeyboardLight);
            s.Controls.Add(Line(supported ? L.T("Klavye arka ışığının parlaklığı.") : L.T("Bu model klavye ışığı kontrolünü desteklemiyor."), Theme.Muted));
            var row = new FlowLayoutPanel { AutoSize = true, BackColor = Theme.Panel, Margin = new Padding(0, Theme.S(12), 0, 0), MaximumSize = new Size(Theme.S(290), 0) };
            var names = new[] { L.T("Kapalı"), L.T("Düşük"), L.T("Orta"), L.T("Yüksek") };
            var buttons = new List<FlatButton>();
            for (int i = 0; i < 4; i++)
            {
                int level = i;
                var b = new FlatButton(names[i]) { Width = Theme.S(84), Enabled = supported, Margin = new Padding(0, 0, Theme.S(8), Theme.S(8)) };
                b.Click += delegate
                {
                    if (!acpi.SetKeyboardLevel(level)) { status(L.T("BIOS klavye ışığı ayarını kabul etmedi."), Theme.Bad); return; }
                    foreach (var other in buttons) other.Selected = other == b;
                    status(L.F("Klavye ışığı: {0}.", names[level]), Theme.Good);
                };
                buttons.Add(b);
                row.Controls.Add(b);
            }
            s.Controls.Add(row);
            return s;
        }

        // ---- Fan testi ----
        Control BuildFanTest()
        {
            var s = Stack();
            s.Controls.Add(Heading(L.T("Fan testi")));
            s.Controls.Add(Line(L.F("{0} saniye boyunca iki fanın devrini okur ve dönüp dönmediklerini söyler. Fan ayarlarını değiştirmez.", FanTestSeconds), Theme.Muted));
            fanTestButton.Margin = new Padding(0, Theme.S(12), 0, Theme.S(10));
            fanTestButton.Enabled = acpi.IsConnected;
            fanTestButton.Click += delegate { StartFanTest(); };
            fanTestResult.AutoSize = true;
            fanTestResult.Font = Theme.Body;
            fanTestResult.ForeColor = Theme.Text;
            fanTestResult.Text = acpi.IsConnected ? "" : L.T("ASUS donanım sürücüsü yok; test yapılamaz.");
            s.Controls.Add(fanTestButton);
            s.Controls.Add(fanTestResult);
            return s;
        }

        void StartFanTest()
        {
            if (testing) return;
            testing = true;
            fanTestButton.Enabled = false;
            var cpu = new List<int>();
            var gpu = new List<int>();
            var t = new Thread(delegate ()
            {
                for (int i = 1; i <= FanTestSeconds; i++)
                {
                    cpu.Add(acpi.GetFanRpm(false));
                    gpu.Add(acpi.GetFanRpm(true));
                    int left = FanTestSeconds - i, c = cpu[cpu.Count - 1], g = gpu[gpu.Count - 1];
                    if (!Post(delegate { fanTestResult.Text = L.F("Ölçülüyor… {0} sn   ·   CPU {1}   ·   GPU {2}", left, Rpm(c), Rpm(g)); })) return;
                    Thread.Sleep(1000);
                }
                Post(delegate { FinishFanTest(cpu, gpu); });
            }) { IsBackground = true, Name = "Fanatic fan testi" };
            t.Start();
        }

        bool Post(Action a)
        {
            try { BeginInvoke(a); return true; }
            catch (InvalidOperationException) { return false; }
        }

        static string Rpm(int r) { return r < 0 ? "—" : r + " RPM"; }

        void FinishFanTest(List<int> cpu, List<int> gpu)
        {
            testing = false;
            fanTestButton.Enabled = true;
            fanTestResult.Text = Summary(L.T("CPU fanı"), cpu) + "\r\n" + Summary(L.T("GPU fanı"), gpu);
            var bad = FanTest.Evaluate(cpu) != FanTestVerdict.Working || FanTest.Evaluate(gpu) != FanTestVerdict.Working;
            status(bad ? L.T("Fan testi: en az bir fan dönmüyor ya da okunamadı.") : L.T("Fan testi: iki fan da çalışıyor."), bad ? Theme.Bad : Theme.Good);
        }

        static string Summary(string name, List<int> samples)
        {
            var ok = samples.Where(r => r >= 0).ToList();
            string range = ok.Count == 0 ? "" : L.F("   ·   en düşük {0}, en yüksek {1} RPM", ok.Min(), ok.Max());
            return name + ":  " + FanTest.Describe(FanTest.Evaluate(samples)) + range;
        }

        // ---- MyASUS ve ASUS destek ----
        Control BuildAsus()
        {
            var s = Stack();
            s.Controls.Add(Heading(L.T("MyASUS ve başlangıç")));
            bool installed = Directory.Exists(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Packages", MyAsusPackage));
            s.Controls.Add(Line(installed
                ? L.T("MyASUS kurulu. Garanti, donanım tanılama ve ASUS hesabınız için açabilirsiniz.")
                : L.T("MyASUS kurulu değil. Garanti sorgusu ve donanım tanılama için Microsoft Store'dan kurabilirsiniz."), Theme.Muted));
            var row = new FlowLayoutPanel { AutoSize = true, BackColor = Theme.Panel, Margin = new Padding(0, Theme.S(12), 0, 0), WrapContents = true, MaximumSize = new Size(Theme.S(290), 0) };
            var my = new FlatButton(installed ? L.T("MyASUS'u aç") : L.T("MyASUS'u kur")) { Primary = true, Width = Theme.S(150), Margin = new Padding(0, 0, Theme.S(8), Theme.S(8)) };
            var support = new FlatButton(L.T("ASUS destek merkezi")) { Width = Theme.S(190), Margin = new Padding(0, 0, 0, Theme.S(8)) };
            my.Click += delegate
            {
                if (installed) Launch(System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "explorer.exe"), "shell:AppsFolder\\" + MyAsusPackage + "!App", L.T("MyASUS açılıyor."));
                else Launch(MyAsusStore, null, L.T("Microsoft Store'da MyASUS sayfası açıldı."));
            };
            support.Click += delegate { Launch(SupportUrl, null, L.T("ASUS destek merkezi tarayıcıda açıldı.")); };
            row.Controls.Add(my);
            row.Controls.Add(support);
            s.Controls.Add(row);

            bool auto = AutoStart.IsEnabled();
            var startup = new FlatButton(StartupText(auto)) { Width = Theme.S(250), Selected = auto, Margin = new Padding(0, Theme.S(10), 0, 0) };
            startup.Click += delegate
            {
                bool on = !startup.Selected;
                var error = AutoStart.Set(on, Application.ExecutablePath);
                if (error != null) { status(error, Theme.Bad); return; }
                startup.Selected = on;
                startup.Text = StartupText(on);
                status(on ? L.T("Fanatic Windows açılınca sistem tepsisinde başlayacak.") : L.T("Windows ile başlatma kapatıldı."), Theme.Good);
            };
            s.Controls.Add(startup);
            s.Controls.Add(new Label { Text = L.T("Kısayol: Ctrl+Alt+F performans modunu değiştirir."), Font = Theme.Small, ForeColor = Theme.Muted, AutoSize = true, Margin = new Padding(0, Theme.S(8), 0, 0) });

            // Dil seçimi: kaydedip uygulamayı yeniden başlatır.
            var lang = Stack();
            lang.Controls.Add(new Label { Text = "Dil / Language", Font = Theme.Small, ForeColor = Theme.Muted, AutoSize = true, Margin = new Padding(0, Theme.S(6), 0, Theme.S(8)) });
            var langRow = new FlowLayoutPanel { AutoSize = true, BackColor = Theme.Panel, Margin = new Padding(0), WrapContents = false };
            foreach (var code in new[] { "en", "tr" })
            {
                string c = code;
                var b = new FlatButton(c == "en" ? "English" : "Türkçe") { Width = Theme.S(110), Selected = L.Lang == c, Margin = new Padding(0, 0, Theme.S(8), 0) };
                b.Click += delegate { SwitchLanguage(c); };
                langRow.Controls.Add(b);
            }
            lang.Controls.Add(langRow);

            var split = new TableLayoutPanel { ColumnCount = 2, RowCount = 1, BackColor = Theme.Panel };
            split.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            split.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            s.Dock = lang.Dock = DockStyle.Fill;
            s.Margin = lang.Margin = new Padding(0);
            split.Controls.Add(s, 0, 0);
            split.Controls.Add(lang, 1, 0);
            return split;
        }

        void SwitchLanguage(string lang)
        {
            if (lang == L.Lang) return;
            settings.Language = lang;
            try { settings.Save(Settings.DefaultPath()); }
            catch (Exception e) { status(L.F("Ayarlar kaydedilemedi: {0}", e.Message), Theme.Bad); return; }
            // Yeni kopya, bu kopya kapanıp tek kopya kilidini bırakana kadar bekler (Program.cs, --restart).
            try { Process.Start(Application.ExecutablePath, "--restart"); }
            catch (Exception e) { status(L.F("Açılamadı: {0}", e.Message), Theme.Bad); return; }
            var form = FindForm();
            if (form != null) form.Close();
        }

        static string StartupText(bool on) { return L.F("Windows ile başlat: {0}", on ? L.T("Açık") : L.T("Kapalı")); }

        void Launch(string file, string args, string okMessage)
        {
            try
            {
                if (args == null) Process.Start(file); else Process.Start(file, args);
                status(okMessage, Theme.Good);
            }
            catch (Exception e) { status(L.F("Açılamadı: {0}", e.Message), Theme.Bad); }
        }
    }
}
