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
        readonly FlatButton fanTestButton = new FlatButton("Testi başlat") { Primary = true, Width = Theme.S(150) };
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

            var grid = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 2, BackColor = Theme.Bg };
            grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            grid.RowStyles.Add(new RowStyle(SizeType.Percent, 58));
            grid.RowStyles.Add(new RowStyle(SizeType.Percent, 42));
            grid.Controls.Add(Wrap(BuildInfo(bios), 0, 0), 0, 0);
            grid.Controls.Add(Wrap(BuildDisplay(), 1, 0), 1, 0);
            grid.Controls.Add(Wrap(BuildFanTest(), 0, 1), 0, 1);
            grid.Controls.Add(Wrap(BuildAsus(), 1, 1), 1, 1);
            Controls.Add(grid);
        }

        static Card Wrap(Control body, int col, int row)
        {
            var card = new Card
            {
                Dock = DockStyle.Fill,
                Margin = new Padding(col == 0 ? 0 : Theme.S(6), row == 0 ? 0 : Theme.S(6), col == 0 ? Theme.S(6) : 0, row == 0 ? Theme.S(6) : 0),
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
            return new Label { Text = text, Font = Theme.Body, ForeColor = color, AutoSize = true, MaximumSize = new Size(Theme.S(440), 0), Margin = new Padding(0, Theme.S(2), 0, Theme.S(2)) };
        }

        // ---- Laptop bilgisi ve model girişi ----
        Control BuildInfo(int bios)
        {
            var s = Stack();
            s.Controls.Add(Heading("Laptop bilgisi"));
            s.Controls.Add(Line("Algılanan model:  " + (detectedModel == "" ? "okunamadı" : detectedModel), Theme.Muted));
            usedModel.Font = Theme.Bold;
            usedModel.ForeColor = Theme.Text;
            usedModel.AutoSize = true;
            usedModel.Margin = new Padding(0, Theme.S(2), 0, Theme.S(2));
            s.Controls.Add(usedModel);
            s.Controls.Add(Line("BIOS:  " + (bios < 0 ? "okunamadı" : bios.ToString()), Theme.Muted));
            s.Controls.Add(Line("İşlemci:  " + Clean(SystemInfo.ReadWmi("Win32_Processor", "Name")), Theme.Muted));
            s.Controls.Add(Line("Ekran kartı:  " + Clean(SystemInfo.ReadWmi("Win32_VideoController", "Name")), Theme.Muted));
            s.Controls.Add(Line("Bellek:  " + RamText(), Theme.Muted));

            s.Controls.Add(new Label
            {
                Text = "MODELİ ELLE GİR", Font = Theme.Small, ForeColor = Theme.Muted, AutoSize = true, Margin = new Padding(0, Theme.S(16), 0, Theme.S(6)),
            });
            s.Controls.Add(Line("Model yanlış algılandıysa (ör. FX506HC) buraya yazın. Güncellemeler bu modelle aranır.", Theme.Muted));

            var row = new FlowLayoutPanel { AutoSize = true, BackColor = Theme.Panel, Margin = new Padding(0, Theme.S(6), 0, 0), WrapContents = false };
            modelBox.Width = Theme.S(160);
            modelBox.Font = Theme.Bold;
            modelBox.BackColor = Theme.Panel2;
            modelBox.ForeColor = Theme.Text;
            modelBox.BorderStyle = BorderStyle.FixedSingle;
            modelBox.CharacterCasing = CharacterCasing.Upper;
            modelBox.MaxLength = 20;
            modelBox.Margin = new Padding(0, Theme.S(6), Theme.S(8), 0);
            modelBox.Text = settings.ModelOverride ?? "";
            modelBox.KeyDown += delegate (object o, KeyEventArgs e) { if (e.KeyCode == Keys.Enter) { e.SuppressKeyPress = true; SaveModel(); } };
            var save = new FlatButton("Kaydet") { Width = Theme.S(96), Margin = new Padding(0, 0, Theme.S(8), 0) };
            var auto = new FlatButton("Otomatik") { Width = Theme.S(110), Margin = new Padding(0) };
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
            usedModel.Text = "Kullanılan model:  " + (EffectiveModel() == "" ? "yok" : EffectiveModel()) +
                             (string.IsNullOrEmpty(settings.ModelOverride) ? "  (otomatik)" : "  (elle girildi)");
        }

        void SaveModel()
        {
            string typed = modelBox.Text.Trim();
            string normalized = SystemInfo.NormalizeModel(typed);
            if (typed != "" && normalized == "")
            {
                status("Geçersiz model. Yalnızca harf ve rakam, 2–20 karakter (ör. FX506HC).", Theme.Bad);
                return;
            }
            settings.ModelOverride = normalized == "" ? null : normalized;
            modelBox.Text = normalized;
            try { settings.Save(Settings.DefaultPath()); }
            catch (Exception e) { status("Ayarlar kaydedilemedi: " + e.Message, Theme.Bad); return; }
            ShowUsedModel();
            onModelChanged(EffectiveModel());
            status("Model: " + EffectiveModel() + ". Güncellemeler sekmesi bu modelle yenilenecek.", Theme.Good);
        }

        static string Clean(string s)
        {
            return string.IsNullOrWhiteSpace(s) ? "okunamadı" : System.Text.RegularExpressions.Regex.Replace(s.Trim(), @"\s+", " ");
        }

        static string RamText()
        {
            long bytes;
            return long.TryParse(SystemInfo.ReadWmi("Win32_ComputerSystem", "TotalPhysicalMemory"), out bytes)
                ? Math.Round(bytes / 1073741824.0) + " GB" : "okunamadı";
        }

        // ---- Ekran yenileme hızı ----
        Control BuildDisplay()
        {
            var s = Stack();
            s.Controls.Add(Heading("Ekran yenileme hızı"));
            s.Controls.Add(Line("Oyunda yüksek hız akıcılık verir; pilde düşük hız pil süresini uzatır.", Theme.Muted));
            rateButtons.AutoSize = true;
            rateButtons.MaximumSize = new Size(Theme.S(460), 0);
            rateButtons.BackColor = Theme.Panel;
            rateButtons.Margin = new Padding(0, Theme.S(12), 0, Theme.S(8));
            rateInfo.AutoSize = true;
            rateInfo.ForeColor = Theme.Muted;
            rateInfo.Font = Theme.Small;
            s.Controls.Add(rateButtons);
            s.Controls.Add(rateInfo);
            RefreshRates();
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
                var b = new FlatButton(hz + " Hz") { Width = Theme.S(92), Selected = hz == current, Margin = new Padding(0, 0, Theme.S(8), Theme.S(8)) };
                b.Click += delegate { ApplyRate(rate); };
                rateButtons.Controls.Add(b);
            }
            rateInfo.Text = rates.Count == 0 ? "Ekran modları okunamadı." : "Şu an: " + current + " Hz";
        }

        void ApplyRate(int hz)
        {
            var error = Display.SetRate(hz);
            if (error == null) status("Ekran " + hz + " Hz'e ayarlandı.", Theme.Good);
            else status(error, Theme.Bad);
            RefreshRates();
        }

        // ---- Fan testi ----
        Control BuildFanTest()
        {
            var s = Stack();
            s.Controls.Add(Heading("Fan testi"));
            s.Controls.Add(Line(FanTestSeconds + " saniye boyunca iki fanın devrini okur ve dönüp dönmediklerini söyler. Fan ayarlarını değiştirmez.", Theme.Muted));
            fanTestButton.Margin = new Padding(0, Theme.S(12), 0, Theme.S(10));
            fanTestButton.Enabled = acpi.IsConnected;
            fanTestButton.Click += delegate { StartFanTest(); };
            fanTestResult.AutoSize = true;
            fanTestResult.Font = Theme.Body;
            fanTestResult.ForeColor = Theme.Text;
            fanTestResult.Text = acpi.IsConnected ? "" : "ASUS donanım sürücüsü yok; test yapılamaz.";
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
                    if (!Post(delegate { fanTestResult.Text = "Ölçülüyor… " + left + " sn   ·   CPU " + Rpm(c) + "   ·   GPU " + Rpm(g); })) return;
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
            fanTestResult.Text = Summary("CPU fanı", cpu) + "\r\n" + Summary("GPU fanı", gpu);
            var bad = FanTest.Evaluate(cpu) != FanTestVerdict.Working || FanTest.Evaluate(gpu) != FanTestVerdict.Working;
            status(bad ? "Fan testi: en az bir fan dönmüyor ya da okunamadı." : "Fan testi: iki fan da çalışıyor.", bad ? Theme.Bad : Theme.Good);
        }

        static string Summary(string name, List<int> samples)
        {
            var ok = samples.Where(r => r >= 0).ToList();
            string range = ok.Count == 0 ? "" : "   ·   en düşük " + ok.Min() + ", en yüksek " + ok.Max() + " RPM";
            return name + ":  " + FanTest.Describe(FanTest.Evaluate(samples)) + range;
        }

        // ---- MyASUS ve ASUS destek ----
        Control BuildAsus()
        {
            var s = Stack();
            s.Controls.Add(Heading("MyASUS ve ASUS destek"));
            bool installed = Directory.Exists(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Packages", MyAsusPackage));
            s.Controls.Add(Line(installed
                ? "MyASUS kurulu. Garanti, donanım tanılama ve ASUS hesabınız için açabilirsiniz."
                : "MyASUS kurulu değil. Garanti sorgusu ve donanım tanılama için Microsoft Store'dan kurabilirsiniz.", Theme.Muted));
            var row = new FlowLayoutPanel { AutoSize = true, BackColor = Theme.Panel, Margin = new Padding(0, Theme.S(12), 0, 0), WrapContents = true, MaximumSize = new Size(Theme.S(460), 0) };
            var my = new FlatButton(installed ? "MyASUS'u aç" : "MyASUS'u kur") { Primary = true, Width = Theme.S(150), Margin = new Padding(0, 0, Theme.S(8), Theme.S(8)) };
            var support = new FlatButton("ASUS destek merkezi") { Width = Theme.S(190), Margin = new Padding(0, 0, 0, Theme.S(8)) };
            my.Click += delegate
            {
                if (installed) Launch("explorer.exe", "shell:AppsFolder\\" + MyAsusPackage + "!App", "MyASUS açılıyor.");
                else Launch(MyAsusStore, null, "Microsoft Store'da MyASUS sayfası açıldı.");
            };
            support.Click += delegate { Launch(SupportUrl, null, "ASUS destek merkezi tarayıcıda açıldı."); };
            row.Controls.Add(my);
            row.Controls.Add(support);
            s.Controls.Add(row);
            return s;
        }

        void Launch(string file, string args, string okMessage)
        {
            try
            {
                if (args == null) Process.Start(file); else Process.Start(file, args);
                status(okMessage, Theme.Good);
            }
            catch (Exception e) { status("Açılamadı: " + e.Message, Theme.Bad); }
        }
    }
}
