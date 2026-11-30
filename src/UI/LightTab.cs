using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace Fanatic.UI
{
    // Klavye ışığı: 26 efekt, canlı önizleme, iki renk, hız ve parlaklık. Efekte tıklamak hemen uygular.
    class LightTab : UserControl
    {
        readonly IKeyboardLight light;
        readonly RgbEngine engine;
        readonly AsusAcpi acpi;
        readonly Settings settings;
        readonly Action<string, Color> status;

        readonly KeyboardPreview preview = new KeyboardPreview();
        readonly Timer previewTimer = new Timer { Interval = 40 };
        readonly Stopwatch clock = Stopwatch.StartNew();
        readonly List<FlatButton> effectButtons = new List<FlatButton>();
        readonly List<FlatButton> speedButtons = new List<FlatButton>();
        readonly FlatButton primarySwatch = new FlatButton(L.T("Ana renk")) { Width = Theme.S(150), Height = Theme.S(34) };
        readonly FlatButton secondarySwatch = new FlatButton(L.T("İkinci renk")) { Width = Theme.S(150), Height = Theme.S(34) };
        readonly Label effectName = new Label();
        readonly Label reactiveNote = new Label();

        RgbEffect current;
        Color primary, secondary;
        double speed;

        readonly string[] SpeedNames = { L.T("Yavaş"), L.T("Normal"), L.T("Hızlı") };
        static readonly double[] SpeedValues = { 0.55, 1.0, 1.9 };

        public LightTab(IKeyboardLight light, RgbEngine engine, AsusAcpi acpi, Settings settings, Action<string, Color> status)
        {
            this.light = light;
            this.engine = engine;
            this.acpi = acpi;
            this.settings = settings;
            this.status = status;
            BackColor = Theme.Bg;
            Dock = DockStyle.Fill;

            current = Lights.Find(settings.RgbEffect ?? "") ?? RgbEffects.Find("gokkusagi-akisi") ?? RgbEffects.All[0];
            primary = Color.FromArgb(255, Color.FromArgb(settings.RgbPrimary == 0 ? unchecked((int)0xFFFFFFFF) : settings.RgbPrimary));
            secondary = Color.FromArgb(255, Color.FromArgb(settings.RgbSecondary == 0 ? unchecked((int)0xFF2EA8FF) : settings.RgbSecondary));
            speed = settings.RgbSpeed <= 0 ? 1.0 : settings.RgbSpeed;

            var grid = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, BackColor = Theme.Bg };
            grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 56));
            grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 44));
            grid.Controls.Add(BuildGallery(), 0, 0);
            grid.Controls.Add(BuildControls(), 1, 0);
            Controls.Add(grid);

            previewTimer.Tick += delegate
            {
                var form = FindForm();
                if (!Visible || Parent == null || form == null || !form.Visible) return;   // görünmüyorken çizme
                var ctx = new RgbContext { Primary = primary, Secondary = secondary, Speed = speed, CpuTemp = lastTemp };
                bool reactive = ReactiveEffects.IsReactive(current);
                preview.KeyColor = current.Frame(reactive ? ReactiveLight.Now() : clock.Elapsed.TotalSeconds, ctx);
                var fx = current;
                if (fx.Id == "tek-tus" || fx.Id == "satir")
                    preview.KeyColorAt = delegate (int r, int c) { return ReactiveEffects.KeyFrame(fx, r, c, ctx); };
                else
                    preview.KeyColorAt = null;
                preview.Invalidate();
            };
            previewTimer.Start();
            RefreshState();
        }

        int lastTemp = -1;
        public void SetTemperature(int t) { lastTemp = t; }

        Control BuildGallery()
        {
            var card = new Card { Dock = DockStyle.Fill, Margin = new Padding(0, 0, Theme.S(8), 0), Padding = new Padding(Theme.S(20)) };
            var flow = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, WrapContents = false, BackColor = Theme.Panel };
            foreach (var group in Lights.All.Select(e => e.Group).Distinct())
            {
                flow.Controls.Add(new Label
                {
                    Text = L.T(group).ToUpper(Theme.Turkish), Font = Theme.Caps, ForeColor = Theme.Dim, AutoSize = true,
                    Margin = new Padding(0, flow.Controls.Count == 0 ? 0 : Theme.S(8), 0, Theme.S(6)),
                });
                var row = new FlowLayoutPanel { AutoSize = true, BackColor = Theme.Panel, MaximumSize = new Size(Theme.S(560), 0), Margin = new Padding(0) };
                foreach (var effect in Lights.All.Where(e => e.Group == group))
                {
                    var fx = effect;
                    var b = new FlatButton(L.T(fx.Name)) { Width = Theme.S(128), Height = Theme.S(30), Tag = fx, Margin = new Padding(0, 0, Theme.S(8), Theme.S(6)) };
                    b.Click += delegate { current = fx; Apply(); };
                    effectButtons.Add(b);
                    row.Controls.Add(b);
                }
                flow.Controls.Add(row);
            }
            card.Controls.Add(flow);
            return card;
        }

        Control BuildControls()
        {
            var card = new Card { Dock = DockStyle.Fill, Margin = new Padding(Theme.S(8), 0, 0, 0), Padding = new Padding(Theme.S(20)) };
            var s = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, WrapContents = false, BackColor = Theme.Panel };

            preview.Size = new Size(Theme.S(400), Theme.S(170));
            preview.Margin = new Padding(0, 0, 0, Theme.S(12));
            s.Controls.Add(preview);

            effectName.Font = Theme.H2;
            effectName.ForeColor = Theme.Text;
            effectName.AutoSize = true;
            effectName.Margin = new Padding(0, 0, 0, Theme.S(14));
            s.Controls.Add(effectName);
            reactiveNote.Text = L.T("Bu klavye tek bölgeli: tuşa basınca bütün klavye parlar. Önizleme tek tuşu ya da satırı gösterir. Basılan tuş kaydedilmez.");
            reactiveNote.Font = Theme.Small;
            reactiveNote.ForeColor = Theme.Muted;
            reactiveNote.AutoSize = true;
            reactiveNote.MaximumSize = new Size(Theme.S(400), 0);
            reactiveNote.Margin = new Padding(0, Theme.S(-8), 0, Theme.S(12));
            s.Controls.Add(reactiveNote);

            s.Controls.Add(Caption(L.T("RENKLER")));
            var colors = Row();
            primarySwatch.Click += delegate { PickColor(true); };
            secondarySwatch.Click += delegate { PickColor(false); };
            colors.Controls.Add(primarySwatch);
            colors.Controls.Add(secondarySwatch);
            s.Controls.Add(colors);

            s.Controls.Add(Caption(L.T("HIZ")));
            var speeds = Row();
            for (int i = 0; i < 3; i++)
            {
                double v = SpeedValues[i];
                var b = new FlatButton(SpeedNames[i]) { Width = Theme.S(90), Height = Theme.S(34), Margin = new Padding(0, 0, Theme.S(8), Theme.S(8)), Tag = v };
                b.Click += delegate { speed = v; Apply(); };
                speedButtons.Add(b);
                speeds.Controls.Add(b);
            }
            s.Controls.Add(speeds);

            s.Controls.Add(Caption(L.T("PARLAKLIK")));
            var levels = Row();
            var names = new[] { L.T("Kapalı"), L.T("Düşük"), L.T("Orta"), L.T("Yüksek") };
            var levelButtons = new List<FlatButton>();
            bool kbOk = acpi.Supports(AsusAcpi.KeyboardLight);
            for (int i = 0; i < 4; i++)
            {
                int level = i;
                var b = new FlatButton(names[i]) { Width = Theme.S(78), Height = Theme.S(34), Enabled = kbOk, Margin = new Padding(0, 0, Theme.S(8), Theme.S(8)) };
                b.Click += delegate
                {
                    if (!acpi.SetKeyboardLevel(level)) { status(L.T("BIOS parlaklık ayarını kabul etmedi."), Theme.Bad); return; }
                    foreach (var o in levelButtons) o.Selected = o == b;
                    status(L.F("Klavye parlaklığı: {0}.", names[level]), Theme.Good);
                };
                levelButtons.Add(b);
                levels.Controls.Add(b);
            }
            s.Controls.Add(levels);

            string note = light == null
                ? L.T("Bu laptopta desteklenen bir klavye ışığı bulunamadı.")
                : light.Tested ? L.F("{0} · bu modelde test edildi", light.Name) : L.F("{0} · bu yol henüz gerçek cihazda test edilmedi", light.Name);
            s.Controls.Add(new Label { Text = note, Font = Theme.MonoSmall, ForeColor = Theme.Dim, AutoSize = true, MaximumSize = new Size(Theme.S(400), 0), Margin = new Padding(0, Theme.S(10), 0, 0) });

            card.Controls.Add(s);
            s.Resize += delegate { preview.Width = Math.Max(Theme.S(200), s.ClientSize.Width - Theme.S(4)); };
            if (light == null) foreach (var b in effectButtons) b.Enabled = false;
            return card;
        }

        static Label Caption(string text)
        {
            return new Label { Text = text, Font = Theme.Caps, ForeColor = Theme.Dim, AutoSize = true, Margin = new Padding(0, Theme.S(6), 0, Theme.S(8)) };
        }

        static FlowLayoutPanel Row()
        {
            return new FlowLayoutPanel { AutoSize = true, BackColor = Theme.Panel, WrapContents = true, MaximumSize = new Size(Theme.S(420), 0), Margin = new Padding(0) };
        }

        void PickColor(bool isPrimary)
        {
            using (var dlg = new ColorDialog { FullOpen = true, AnyColor = true, Color = isPrimary ? primary : secondary })
            {
                if (dlg.ShowDialog(FindForm()) != DialogResult.OK) return;
                if (isPrimary) primary = dlg.Color; else secondary = dlg.Color;
                Apply();
            }
        }

        void Apply()
        {
            if (light != null && engine != null)
            {
                engine.Start(current, primary, secondary, speed);
                // Klavye kancası yalnızca tepki efekti seçiliyken açık (tuşun yalnızca konumu ve zamanı kullanılır).
                if (ReactiveEffects.IsReactive(current)) KeyHook.Start(); else KeyHook.Stop();
                status(L.F("Işık: {0}.", L.T(current.Name)), Theme.Good);
            }
            settings.RgbEffect = current.Id;
            settings.RgbPrimary = primary.ToArgb();
            settings.RgbSecondary = secondary.ToArgb();
            settings.RgbSpeed = speed;
            try { settings.Save(Settings.DefaultPath()); } catch (Exception) { }
            RefreshState();
        }

        void RefreshState()
        {
            effectName.Text = current.IsHardware ? L.F("{0}  ·  klavyenin kendi efekti", L.T(current.Name))
                : ReactiveEffects.IsReactive(current) ? L.F("{0}  ·  tuşa basınca", L.T(current.Name))
                : L.F("{0}  ·  Fanatic efekti", L.T(current.Name));
            reactiveNote.Visible = ReactiveEffects.IsReactive(current);
            foreach (var b in effectButtons) b.Selected = b.Tag == current;
            foreach (var b in speedButtons) b.Selected = Math.Abs((double)b.Tag - speed) < 0.01;
            primarySwatch.Text = L.F("Ana  #{0}", (primary.ToArgb() & 0xFFFFFF).ToString("X6"));
            secondarySwatch.Text = L.F("İkinci  #{0}", (secondary.ToArgb() & 0xFFFFFF).ToString("X6"));
            secondarySwatch.Enabled = current.UsesSecondary;
            primarySwatch.AccentColor = primary;
            secondarySwatch.AccentColor = secondary;
            primarySwatch.Selected = true;
            secondarySwatch.Selected = current.UsesSecondary;
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) previewTimer.Dispose();
            base.Dispose(disposing);
        }
    }
}
