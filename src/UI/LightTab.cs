using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using Fanatic.Studio;

namespace Fanatic.UI
{
    // Işık Stüdyosu: canlı klavye ikizi, görselleştirici, 20 mod, renk/hareket, ADSR + tepki katmanı, atmosferler,
    // donanım ve kısayollar, uygulama profilleri. Klavyeye bu sekme yazmaz: StudioController.Set ile LightStudio'ya verir.
    // Önizleme zamanlayıcısı (~60 fps) yalnızca sekme görünürken çalışır ve donanıma dokunmaz.
    class LightTab : UserControl
    {
        readonly StudioController ctl;
        readonly AsusAcpi acpi;
        readonly Action<string, Color> status;
        readonly Settings settings;

        readonly StudioScroll scroll = new StudioScroll();
        readonly Panel page = new Panel();
        readonly Timer anim = new Timer { Interval = 16 };
        int tick, lastFrames;
        double lastFramesAt = double.NaN, fps;
        VisualKind kind;
        double speedNow = 1;
        Form hostForm;

        readonly StatusBanner banner = new StatusBanner();
        readonly FlatButton bannerButton = new FlatButton(L.T("Ayarları aç"));
        readonly GlassCard hero = new GlassCard(), vibesCard = new GlassCard(), modesCard = new GlassCard(), motionCard = new GlassCard(),
                           reactCard = new GlassCard(), hwCard = new GlassCard(), profilesCard = new GlassCard();
        readonly KeyboardPreview twin = new KeyboardPreview();
        readonly StudioVisualizer viz = new StudioVisualizer();
        readonly Label modeTitle = new Label(), modeSub = new Label();
        readonly List<ModeTile> tiles = new List<ModeTile>();
        readonly List<VibeCard> vibeCards = new List<VibeCard>();
        readonly FlatButton primarySwatch = new FlatButton(""), secondarySwatch = new FlatButton("");
        readonly StudioSlider speed = new StudioSlider(), bright = new StudioSlider(), gain = new StudioSlider(), blend = new StudioSlider();
        readonly AdsrEditor adsr = new AdsrEditor();
        readonly FlatButton layerButton = new FlatButton("");
        readonly ContextMenuStrip layerMenu = new ContextMenuStrip();
        readonly Label layerLabel = new Label(), hookNote = new Label();
        readonly Label writeLabel = new Label(), writeNote = new Label(), levelLabel = new Label(), fnLabel = new Label();
        readonly FlatButton writeFast = new FlatButton(L.T("Hızlı (0xB3)")), writePersist = new FlatButton(L.T("Kalıcı (0xB4)"));
        readonly List<FlatButton> levelButtons = new List<FlatButton>();
        readonly ToggleSwitch altToggle = new ToggleSwitch(L.T("Ctrl+Alt+→ / Ctrl+Alt+← alternatif kısayol")),
                              miniToggle = new ToggleSwitch(L.T("Mini çubuk (ekranın üstünde)")),
                              glowToggle = new ToggleSwitch(L.T("Pencere kenarı klavye rengini alsın")),
                              autoToggle = new ToggleSwitch(L.T("Otomatik uygulama profilleri"));
        readonly ListBox profileList = new ListBox();
        readonly Label profilesEmpty = new Label(), exeLabel = new Label(), defaultNote = new Label();
        readonly Panel exeFrame = new Panel();
        readonly TextBox exeBox = new TextBox();
        readonly FlatButton addProfile = new FlatButton(L.T("Ekle · geçerli ayarlarla")), removeProfile = new FlatButton(L.T("Seçileni kaldır")),
                            defaultProfile = new FlatButton(L.T("Varsayılan = geçerli ayarlar"));
        IList<AppProfile> shownProfiles;

        public LightTab(StudioController ctl, AsusAcpi acpi, Settings settings, Action<string, Color> status)
        {
            this.ctl = ctl;
            this.acpi = acpi;
            this.settings = settings;
            this.status = status;
            BackColor = Theme.Bg;
            Dock = DockStyle.Fill;

            scroll.Dock = DockStyle.Fill;
            scroll.AutoScroll = true;
            scroll.BackColor = Theme.Bg;
            Theme.DarkScroll(scroll);
            page.BackColor = Theme.Bg;
            page.Location = Point.Empty;
            scroll.Controls.Add(page);
            Controls.Add(scroll);

            BuildBanner();
            BuildHero();
            BuildVibes();
            BuildModes();
            BuildMotion();
            BuildReaction();
            BuildHardware();
            BuildProfiles();
            foreach (var c in new Control[] { banner, hero, vibesCard, modesCard, motionCard, reactCard, hwCard, profilesCard }) page.Controls.Add(c);
            banner.Visible = false;

            scroll.Resize += delegate { DoLayout(); };
            anim.Tick += delegate { Tick(); };
            ctl.Changed += delegate { if (!IsDisposed) Sync(); };
            VisibleChanged += delegate { UpdateAnim(); };
            ParentChanged += delegate { HookForm(); UpdateAnim(); };
            Sync();
            RefreshStatus();
        }

        // --- yerleşim ---
        void DoLayout()
        {
            int W = scroll.Width - SystemInformation.VerticalScrollBarWidth - Theme.S(8);
            if (W < Theme.S(300)) return;
            int gap = Theme.S(14), y = 0;
            if (banner.Visible) { banner.SetBounds(0, y, W, Theme.S(50)); y += Theme.S(50) + gap; }
            hero.SetBounds(0, y, W, Theme.S(276)); y += hero.Height + gap;
            vibesCard.SetBounds(0, y, W, Theme.S(134)); y += vibesCard.Height + gap;
            int lw = (int)((W - gap) * 0.56), rw = W - gap - lw;
            int h3 = Theme.S(290);
            modesCard.SetBounds(0, y, lw, h3);
            motionCard.SetBounds(lw + gap, y, rw, h3);
            y += h3 + gap;
            int h4 = Theme.S(368);
            reactCard.SetBounds(0, y, lw, h4);
            hwCard.SetBounds(lw + gap, y, rw, h4);
            y += h4 + gap;
            profilesCard.SetBounds(0, y, W, Theme.S(256));
            y += profilesCard.Height;
            page.Size = new Size(W, y + Theme.S(8));
            scroll.AutoScrollMinSize = new Size(0, page.Height);   // kaydırma aralığı açıkça (çocuk boyutundan hesaplanmayabilir)
            scroll.PerformLayout();   // sekme gizliyken istenen yerleşim ertelenmiş olabilir
        }

        static Label MakeLabel(Label l, Font font, Color color)
        {
            l.Font = font;
            l.ForeColor = color;
            l.BackColor = Color.Transparent;
            l.AutoSize = false;
            return l;
        }

        int Pad { get { return Theme.S(18); } }

        void BuildBanner()
        {
            bannerButton.Width = Theme.S(150);
            bannerButton.Height = Theme.S(32);
            bannerButton.Visible = false;
            bannerButton.Click += delegate
            {
                try { Process.Start("ms-settings:personalization-lighting"); }
                catch (Exception) { status(L.T("Windows Ayarları açılamadı."), Theme.Bad); }
            };
            banner.Controls.Add(bannerButton);
            banner.Resize += delegate
            {
                bannerButton.Location = new Point(banner.Width - bannerButton.Width - Theme.S(10), (banner.Height - bannerButton.Height) / 2);
                banner.TextRight = bannerButton.Visible ? bannerButton.Width + Theme.S(12) : 0;
            };
        }

        void BuildHero()
        {
            hero.Caption = L.T("Canlı önizleme");
            MakeLabel(modeTitle, Theme.H2, Theme.Text);
            MakeLabel(modeSub, Theme.Small, Theme.Muted);
            twin.BackColor = GlassCard.Fill;
            hero.Controls.Add(modeTitle);
            hero.Controls.Add(modeSub);
            hero.Controls.Add(twin);
            hero.Controls.Add(viz);
            hero.Resize += delegate
            {
                int inner = hero.Width - 2 * Pad, top = GlassCard.HeaderH - Theme.S(6);
                int tw = (int)(inner * 0.56);
                modeTitle.SetBounds(Pad, top, tw, Theme.S(26));
                modeSub.SetBounds(Pad, top + Theme.S(26), tw, Theme.S(18));
                twin.SetBounds(Pad - Theme.S(6), top + Theme.S(46), tw + Theme.S(12), hero.Height - top - Theme.S(46) - Theme.S(10));
                viz.SetBounds(Pad + tw + Theme.S(14), GlassCard.HeaderH, inner - tw - Theme.S(14), hero.Height - GlassCard.HeaderH - Pad);
            };
        }

        void BuildVibes()
        {
            vibesCard.Caption = L.T("Atmosferler");
            foreach (var v in Vibes.All)
            {
                var card = new VibeCard(v);
                var vibe = v;
                card.Click += delegate { ctl.ToggleVibe(vibe); };
                vibeCards.Add(card);
                vibesCard.Controls.Add(card);
            }
            vibesCard.Resize += delegate
            {
                int gap = Theme.S(10), n = vibeCards.Count;
                int w = (vibesCard.Width - 2 * Pad - gap * (n - 1)) / n;
                int h = vibesCard.Height - GlassCard.HeaderH - Pad + Theme.S(4);
                for (int i = 0; i < n; i++) vibeCards[i].SetBounds(Pad + i * (w + gap), GlassCard.HeaderH, w, h);
            };
        }

        void BuildModes()
        {
            modesCard.Caption = L.F("Mod · {0}", StudioModes.All.Count);
            for (int i = 0; i < StudioModes.All.Count; i++)
            {
                var tile = new ModeTile(StudioModes.All[i], i);
                var id = tile.ModeId;
                tile.Click += delegate
                {
                    var p = ctl.Params;
                    p.ModeId = id;
                    ctl.Set(p);
                    var m = StudioModes.Find(id);
                    status(L.F("Işık: {0}.", L.T(m.Name)), Theme.Good);
                };
                tiles.Add(tile);
                modesCard.Controls.Add(tile);
            }
            modesCard.Resize += delegate
            {
                const int cols = 4;
                int gap = Theme.S(6);
                int w = (modesCard.Width - 2 * Pad - gap * (cols - 1)) / cols, h = Theme.S(40);
                for (int i = 0; i < tiles.Count; i++)
                    tiles[i].SetBounds(Pad + (i % cols) * (w + gap), GlassCard.HeaderH + (i / cols) * (h + gap), w, h);
            };
        }

        void BuildMotion()
        {
            motionCard.Caption = L.T("Renk ve hareket");
            primarySwatch.Click += delegate { PickColor(true); };
            secondarySwatch.Click += delegate { PickColor(false); };
            primarySwatch.Font = secondarySwatch.Font = Theme.Small;

            speed.Label = L.T("Hız");
            speed.Min = 0.25; speed.Max = 3;
            speed.Format = delegate (double v) { return v.ToString("0.00", Theme.Turkish) + "×"; };
            speed.ValueChanged += delegate (double v) { var p = ctl.Params; p.Speed = v; ctl.Set(p); };

            bright.Label = L.T("Parlaklık");
            bright.Min = 0; bright.Max = 1;
            bright.Format = delegate (double v) { return (int)Math.Round(v * 100) + "%"; };
            bright.ValueChanged += delegate (double v) { var p = ctl.Params; p.Brightness = v; ctl.Set(p); };

            gain.Label = L.T("Ses kazancı");
            gain.Min = 0.2; gain.Max = 4;
            gain.Format = delegate (double v) { return v.ToString("0.0", Theme.Turkish) + "×"; };
            gain.ValueChanged += delegate (double v) { var p = ctl.Params; p.AudioGain = v; ctl.Set(p); };

            foreach (var c in new Control[] { primarySwatch, secondarySwatch, speed, bright, gain }) motionCard.Controls.Add(c);
            motionCard.Resize += delegate
            {
                int inner = motionCard.Width - 2 * Pad, y = GlassCard.HeaderH, gap = Theme.S(8);
                int sw = (inner - gap) / 2;
                primarySwatch.SetBounds(Pad, y, sw, Theme.S(34));
                secondarySwatch.SetBounds(Pad + sw + gap, y, inner - sw - gap, Theme.S(34));
                y += Theme.S(34) + Theme.S(14);
                foreach (var s in new[] { speed, bright, gain }) { s.SetBounds(Pad, y, inner, Theme.S(44)); y += Theme.S(52); }
            };
        }

        void BuildReaction()
        {
            reactCard.Caption = L.T("Tuş tepkisi · iki katman");
            adsr.EnvelopeChanged += delegate (Adsr e) { var p = ctl.Params; p.Envelope = e; ctl.Set(p); };
            MakeLabel(layerLabel, Theme.Small, Theme.Muted).Text = L.T("Tepki katmanı");
            layerLabel.TextAlign = ContentAlignment.MiddleLeft;
            layerButton.Font = Theme.Small;
            layerMenu.Renderer = new ToolStripProfessionalRenderer(new DarkMenuColors());
            layerMenu.ShowImageMargin = false;
            layerMenu.Font = Theme.Body;
            layerButton.Click += delegate { ShowLayerMenu(); };
            blend.Label = L.T("Karışım (katman ağırlığı)");
            blend.Min = 0; blend.Max = 1;
            blend.Format = delegate (double v) { return (int)Math.Round(v * 100) + "%"; };
            blend.ValueChanged += delegate (double v) { var p = ctl.Params; p.Blend = v; ctl.Set(p); };
            MakeLabel(hookNote, Theme.Small, Theme.Dim);
            foreach (var c in new Control[] { adsr, layerLabel, layerButton, blend, hookNote }) reactCard.Controls.Add(c);
            reactCard.Resize += delegate
            {
                int inner = reactCard.Width - 2 * Pad, y = GlassCard.HeaderH;
                adsr.SetBounds(Pad - Theme.S(4), y, inner + Theme.S(8), Theme.S(156));
                y += Theme.S(164);
                layerLabel.SetBounds(Pad, y, Theme.S(130), Theme.S(32));
                layerButton.SetBounds(Pad + Theme.S(130), y, inner - Theme.S(130), Theme.S(32));
                y += Theme.S(42);
                blend.SetBounds(Pad, y, inner, Theme.S(44));
                y += Theme.S(50);
                hookNote.SetBounds(Pad, y, inner, reactCard.Height - y - Theme.S(8));
            };
        }

        void BuildHardware()
        {
            hwCard.Caption = L.T("Donanım ve kısayollar");
            MakeLabel(writeLabel, Theme.Small, Theme.Muted).Text = L.T("Yazma kipi");
            MakeLabel(writeNote, Theme.Small, Theme.Dim).Text = L.T("Hızlı: yalnızca anlık renk. Kalıcı: BIOS'a da kaydeder.");
            writeFast.Font = writePersist.Font = Theme.Small;
            writeFast.Click += delegate { ctl.SetWriteMode(TufWrite.Fast); status(L.T("Yazma kipi: Hızlı (0xB3)."), Theme.Good); };
            writePersist.Click += delegate { ctl.SetWriteMode(TufWrite.Persist); status(L.T("Yazma kipi: Kalıcı (0xB4)."), Theme.Good); };

            MakeLabel(levelLabel, Theme.Small, Theme.Muted).Text = L.T("Arka ışık (BIOS)");
            var names = new[] { L.T("Kapalı"), L.T("Düşük"), L.T("Orta"), L.T("Yüksek") };
            bool kbOk = acpi.Supports(AsusAcpi.KeyboardLight);
            for (int i = 0; i < 4; i++)
            {
                int level = i;
                var b = new FlatButton(names[i]) { Font = Theme.Small, Enabled = kbOk };
                b.Click += delegate
                {
                    if (!acpi.SetKeyboardLevel(level)) { status(L.T("BIOS parlaklık ayarını kabul etmedi."), Theme.Bad); return; }
                    foreach (var o in levelButtons) o.Selected = o == b;
                    status(L.F("Klavye parlaklığı: {0}.", names[level]), Theme.Good);
                };
                levelButtons.Add(b);
                hwCard.Controls.Add(b);
            }

            MakeLabel(fnLabel, Theme.Small, Theme.Muted);
            altToggle.Toggled += delegate (bool on) { ctl.SetAltKeys(on); };
            miniToggle.Toggled += delegate (bool on) { ctl.SetMiniBar(on); };
            glowToggle.Toggled += delegate (bool on) { ctl.SetBorderGlow(on); };
            glowToggle.Enabled = BorderGlow.Supported(Environment.OSVersion.Version.Build);

            foreach (var c in new Control[] { writeLabel, writeFast, writePersist, writeNote, levelLabel, fnLabel, altToggle, miniToggle, glowToggle }) hwCard.Controls.Add(c);
            hwCard.Resize += delegate
            {
                int inner = hwCard.Width - 2 * Pad, y = GlassCard.HeaderH - Theme.S(4), gap = Theme.S(8);
                writeLabel.SetBounds(Pad, y, inner, Theme.S(18)); y += Theme.S(20);
                int bw = (inner - gap) / 2;
                writeFast.SetBounds(Pad, y, bw, Theme.S(30));
                writePersist.SetBounds(Pad + bw + gap, y, inner - bw - gap, Theme.S(30));
                y += Theme.S(34);
                writeNote.SetBounds(Pad, y, inner, Theme.S(32)); y += Theme.S(36);
                levelLabel.SetBounds(Pad, y, inner, Theme.S(18)); y += Theme.S(20);
                int lw = (inner - 3 * Theme.S(6)) / 4;
                for (int i = 0; i < levelButtons.Count; i++) levelButtons[i].SetBounds(Pad + i * (lw + Theme.S(6)), y, lw, Theme.S(28));
                y += Theme.S(38);
                fnLabel.SetBounds(Pad, y, inner, Theme.S(36)); y += Theme.S(40);
                foreach (var t in new[] { altToggle, miniToggle, glowToggle }) { t.SetBounds(Pad, y, inner, Theme.S(30)); y += Theme.S(32); }
            };
        }

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        static extern IntPtr SendMessage(IntPtr hwnd, int msg, IntPtr wParam, string lParam);

        void BuildProfiles()
        {
            profilesCard.Caption = L.T("Uygulama profilleri");
            profileList.DrawMode = DrawMode.OwnerDrawFixed;
            profileList.ItemHeight = Theme.S(34);
            profileList.BorderStyle = BorderStyle.None;
            profileList.BackColor = Color.FromArgb(0x0F, 0x0F, 0x11);
            profileList.ForeColor = Theme.Text;
            profileList.IntegralHeight = false;
            profileList.DrawItem += DrawProfile;
            Theme.DarkScroll(profileList);
            MakeLabel(profilesEmpty, Theme.Small, Theme.Dim).Text = L.T("Henüz profil yok. Sağdan bir exe adı yazıp geçerli ayarlarla ekleyin; o uygulama öne gelince ışık kendiliğinden değişir.");
            profilesEmpty.BackColor = profileList.BackColor;
            profilesEmpty.Padding = new Padding(Theme.S(14), Theme.S(12), Theme.S(14), Theme.S(12));

            MakeLabel(exeLabel, Theme.Small, Theme.Muted).Text = L.T("Uygulama (exe adı)");
            exeFrame.BackColor = Theme.Panel2;
            exeFrame.Padding = new Padding(Theme.S(10), Theme.S(7), Theme.S(10), Theme.S(4));
            exeBox.BorderStyle = BorderStyle.None;
            exeBox.BackColor = Theme.Panel2;
            exeBox.ForeColor = Theme.Text;
            exeBox.Font = Theme.Mono;
            exeBox.Dock = DockStyle.Fill;
            exeBox.HandleCreated += delegate { SendMessage(exeBox.Handle, 0x1501, (IntPtr)1, L.T("ör. eldenring.exe")); };   // EM_SETCUEBANNER
            exeBox.KeyDown += delegate (object s, KeyEventArgs e) { if (e.KeyCode == Keys.Enter) { e.SuppressKeyPress = true; AddProfile(); } };
            exeFrame.Controls.Add(exeBox);
            addProfile.Font = removeProfile.Font = defaultProfile.Font = Theme.Small;
            addProfile.Click += delegate { AddProfile(); };
            removeProfile.Click += delegate
            {
                var p = profileList.SelectedItem as AppProfile;
                if (p == null) { status(L.T("Listeden bir profil seçin."), Theme.Muted); return; }
                ctl.RemoveProfile(p.Exe);
                status(L.F("Profil kaldırıldı: {0}", p.Exe), Theme.Good);
            };
            defaultProfile.Click += delegate
            {
                ctl.SetDefaultProfile();
                status(L.T("Varsayılan profil geçerli ayarlarla kaydedildi."), Theme.Good);
            };
            MakeLabel(defaultNote, Theme.Small, Theme.Dim);
            autoToggle.Toggled += delegate (bool on) { ctl.SetAutoProfiles(on); };

            foreach (var c in new Control[] { profilesEmpty, profileList, exeLabel, exeFrame, addProfile, removeProfile, defaultProfile, defaultNote, autoToggle })
                profilesCard.Controls.Add(c);
            profilesEmpty.BringToFront();
            profilesCard.Resize += delegate
            {
                int inner = profilesCard.Width - 2 * Pad, top = GlassCard.HeaderH, gap = Theme.S(18);
                int lw = (int)(inner * 0.54), h = profilesCard.Height - top - Pad;
                profileList.SetBounds(Pad, top, lw, h);
                profilesEmpty.SetBounds(Pad, top, lw, h);
                int x = Pad + lw + gap, w = inner - lw - gap, y = top - Theme.S(4);
                exeLabel.SetBounds(x, y, w, Theme.S(18)); y += Theme.S(20);
                exeFrame.SetBounds(x, y, w, Theme.S(32)); y += Theme.S(38);
                addProfile.SetBounds(x, y, w, Theme.S(32)); y += Theme.S(38);
                int bw = (w - Theme.S(8)) / 2;
                removeProfile.SetBounds(x, y, bw, Theme.S(32));
                defaultProfile.SetBounds(x + bw + Theme.S(8), y, w - bw - Theme.S(8), Theme.S(32));
                y += Theme.S(38);
                defaultNote.SetBounds(x, y, w, Theme.S(34)); y += Theme.S(36);
                autoToggle.SetBounds(x, y, w, Theme.S(30));
            };
        }

        void AddProfile()
        {
            string exe = (exeBox.Text ?? "").Trim().Trim('"');
            try { exe = Path.GetFileName(exe); } catch (ArgumentException) { exe = ""; }
            if (exe == "" || exe.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0)
            {
                status(L.T("Önce geçerli bir exe adı yazın (ör. eldenring.exe)."), Theme.Muted);
                return;
            }
            ctl.AddProfile(exe);
            exeBox.Clear();
            status(L.F("Profil eklendi: {0}", exe), Theme.Good);
        }

        void DrawProfile(object sender, DrawItemEventArgs e)
        {
            var g = e.Graphics;
            bool sel = (e.State & DrawItemState.Selected) != 0;
            using (var b = new SolidBrush(sel ? Theme.Mix(profileList.BackColor, Theme.Signal, 0.14f) : profileList.BackColor)) g.FillRectangle(b, e.Bounds);
            if (e.Index < 0 || e.Index >= profileList.Items.Count) return;
            var p = profileList.Items[e.Index] as AppProfile;
            if (p == null) return;
            Theme.Prepare(g);
            var r = e.Bounds;
            int d = Theme.S(10);
            var dot = new Rectangle(r.X + Theme.S(12), r.Y + (r.Height - d) / 2, d, d);
            using (var b = new SolidBrush(Color.FromArgb(255, Color.FromArgb(p.Primary == 0 ? -1 : p.Primary)))) g.FillEllipse(b, dot);
            if (sel) using (var b = new SolidBrush(Theme.Signal)) g.FillRectangle(b, r.X, r.Y + Theme.S(6), Theme.S(3), r.Height - Theme.S(12));
            var mode = StudioModes.Find(p.ModeId);
            TextRenderer.DrawText(g, p.Exe, Theme.Mono, new Rectangle(dot.Right + Theme.S(10), r.Y, r.Width / 2, r.Height), Theme.Text,
                TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
            string detail = (mode == null ? "—" : L.T(mode.Name)) + " · " + (int)Math.Round(p.Brightness * 100) + "% · " + p.Speed.ToString("0.00", Theme.Turkish) + "×";
            TextRenderer.DrawText(g, detail, Theme.Small, new Rectangle(r.X + r.Width / 2, r.Y, r.Width / 2 - Theme.S(10), r.Height), Theme.Muted,
                TextFormatFlags.VerticalCenter | TextFormatFlags.Right | TextFormatFlags.EndEllipsis);
        }

        void ShowLayerMenu()
        {
            layerMenu.Items.Clear();
            var p = ctl.Params;
            AddLayerItem(null, L.T("Yok"), p.ReactiveLayerId == null);
            foreach (var m in StudioNav.Layers()) AddLayerItem(m.Id, L.T(m.Name), p.ReactiveLayerId == m.Id);
            layerMenu.Show(layerButton, new Point(0, layerButton.Height));
        }

        void AddLayerItem(string id, string text, bool current)
        {
            var item = new ToolStripMenuItem((current ? "●  " : "     ") + text) { ForeColor = Theme.Text };
            item.Click += delegate
            {
                var q = ctl.Params;
                q.ReactiveLayerId = id;
                if (id != null && q.Blend <= 0) q.Blend = 0.6;
                ctl.Set(q);
            };
            layerMenu.Items.Add(item);
        }

        void PickColor(bool isPrimary)
        {
            var p = ctl.Params;
            using (var dlg = new ColorDialog { FullOpen = true, AnyColor = true, Color = isPrimary ? p.Primary : p.Secondary })
            {
                if (dlg.ShowDialog(FindForm()) != DialogResult.OK) return;
                p = ctl.Params;
                if (isPrimary) p.Primary = Color.FromArgb(255, dlg.Color); else p.Secondary = Color.FromArgb(255, dlg.Color);
                ctl.Set(p);
            }
        }

        // --- denetleyiciden arayüze ---
        void Sync()
        {
            var p = ctl.Params;
            var m = StudioModes.Find(p.ModeId) ?? StudioModes.All[0];
            kind = StudioVisual.Kind(m.Id);
            speedNow = p.Speed;
            foreach (var t in tiles) t.Selected = t.ModeId == m.Id;
            modeTitle.Text = L.T(m.Name);
            modeSub.Text = m.NeedsAudio ? L.T("Ses: bas parlaklığı, orta ve tiz tonu sürer")
                : m.NeedsScreen ? L.T("Ekranın ortasındaki baskın renk")
                : m.Reactive ? L.T("Tuşa basınca tepki verir · basılan tuş kaydedilmez")
                : L.T("Fanatic modu · klavyeye saniyede 25 kare");

            primarySwatch.Text = L.F("Ana  #{0}", (p.Primary.ToArgb() & 0xFFFFFF).ToString("X6"));
            secondarySwatch.Text = L.F("İkinci  #{0}", (p.Secondary.ToArgb() & 0xFFFFFF).ToString("X6"));
            primarySwatch.AccentColor = p.Primary;
            secondarySwatch.AccentColor = p.Secondary;
            primarySwatch.Selected = secondarySwatch.Selected = true;
            primarySwatch.Invalidate(); secondarySwatch.Invalidate();
            speed.SetValue(p.Speed);
            bright.SetValue(p.Brightness);
            gain.SetValue(p.AudioGain);
            gain.Visible = m.NeedsAudio;

            adsr.Envelope = p.Envelope;
            var layer = StudioModes.Find(p.ReactiveLayerId);
            layerButton.Text = (layer == null ? L.T("Yok") : L.T(layer.Name)) + "  ▾";
            layerButton.Invalidate();
            blend.SetValue(p.Blend);
            blend.Enabled = layer != null;
            adsr.Enabled = true;

            foreach (var v in vibeCards) v.Selected = v.Vibe.Id == ctl.VibeId;

            writeFast.Selected = ctl.WriteMode == TufWrite.Fast;
            writePersist.Selected = ctl.WriteMode == TufWrite.Persist;
            bool tuf = ctl.Studio.BackendName == "TUF (ACPI)";
            writeFast.Enabled = writePersist.Enabled = tuf;
            writeNote.Text = tuf ? L.T("Hızlı: yalnızca anlık renk. Kalıcı: BIOS'a da kaydeder.") : L.T("Yazma kipi yalnızca TUF (ACPI) klavyelerde geçerlidir.");

            altToggle.Checked = settings.StudioAltKeys;
            miniToggle.Checked = settings.StudioMiniBar;
            glowToggle.Checked = settings.StudioBorderGlow && glowToggle.Enabled;
            autoToggle.Checked = settings.StudioAutoProfiles;

            if (!ReferenceEquals(shownProfiles, ctl.Profiles.Profiles))
            {
                shownProfiles = ctl.Profiles.Profiles;
                profileList.BeginUpdate();
                profileList.Items.Clear();
                foreach (var pr in shownProfiles) profileList.Items.Add(pr);
                profileList.EndUpdate();
            }
            profilesEmpty.Visible = profileList.Items.Count == 0;
            profileList.Visible = !profilesEmpty.Visible;   // boşken liste yerine açıklama
            var def = ctl.ExplicitDefault;
            var defMode = def == null ? null : StudioModes.Find(def.ModeId);
            defaultNote.Text = def == null
                ? L.T("Varsayılan: profilli uygulamadan çıkınca kendi ayarınıza dönülür.")
                : L.F("Varsayılan: {0} · %{1}", defMode == null ? "—" : L.T(defMode.Name), (int)Math.Round(def.Brightness * 100));
            RefreshStatus();
        }

        void RefreshStatus()
        {
            var s = ctl.Studio.Status;
            string msg = null;
            bool dl = false;
            switch (s)
            {
                case StudioStatus.NotAdmin: msg = L.T("Klavye ışığına erişilemedi; Fanatic'i yönetici olarak çalıştırmak gerekebilir."); break;
                case StudioStatus.DynamicLightingLock:
                    msg = L.T("Windows Dinamik Aydınlatma klavyeyi yönetiyor: Ayarlar > Kişiselleştirme > Dinamik Aydınlatma > \"Cihazlarımda Dinamik Aydınlatmayı kullan\" seçeneğini kapatın.");
                    dl = true;
                    break;
                case StudioStatus.Reconnecting: msg = L.T("Klavye ışığı yanıt vermiyor, yeniden bağlanılıyor…"); break;
                case StudioStatus.NoDevice: msg = L.T("Bu laptopta desteklenen bir klavye ışığı bulunamadı."); break;
            }
            bool show = msg != null;
            if (bannerButton.Visible != dl)
            {
                bannerButton.Visible = dl;
                banner.TextRight = dl ? bannerButton.Width + Theme.S(12) : 0;
            }
            if (show && banner.Message != msg) { banner.Message = msg; banner.Invalidate(); }
            if (banner.Visible != show) { banner.Visible = show; DoLayout(); }

            // arka uç · kare hızı · yazma sayısı · klavyedeki renk
            double now = ReactiveLight.Now();
            int frames = ctl.Studio.FramesSent;
            if (!double.IsNaN(lastFramesAt) && now - lastFramesAt > 0.2) fps = (frames - lastFrames) / (now - lastFramesAt);
            if (double.IsNaN(lastFramesAt) || now - lastFramesAt > 0.2) { lastFrames = frames; lastFramesAt = now; }
            string backend = ctl.Studio.BackendName;
            hero.SetNote((backend == "" ? L.T("aygıt yok") : backend) + " · " + L.F("{0} fps · {1} yazma", (int)Math.Round(fps), ctl.Studio.Writes)
                + " · #" + (ctl.CurrentColor.ToArgb() & 0xFFFFFF).ToString("X6"));

            string fn = L.T("Fn + → : sonraki mod") + "   ·   ";
            if (!ctl.Started) fn += L.T("kapalı");
            else if (ctl.AtkListening) fn += L.T("dinleniyor");
            else if (ctl.AtkError != null) fn += ctl.AtkError;
            else fn += L.T("başlatılıyor…");
            if (ctl.AltKeysError != null) fn += "\n" + ctl.AltKeysError;
            if (fnLabel.Text != fn) fnLabel.Text = fn;

            string hook = KeyHook.IsActive ? L.T("açık") : L.T("kapalı");
            string note = L.F("klavye kancası: {0}", hook) + " · " + L.T("yalnızca tepki modu ya da katmanı açıkken kurulur; basış zamanı kullanılır, basılan tuş kaydedilmez.");
            string audioErr = ctl.AudioError;
            if (audioErr != null) note += "\n" + L.F("Ses: {0}", audioErr);
            if (hookNote.Text != note) hookNote.Text = note;
        }

        // --- önizleme döngüsü (yalnızca görünürken) ---
        void HookForm()
        {
            var f = FindForm();
            if (f == null || f == hostForm) return;
            if (hostForm != null) { hostForm.Resize -= OnHostChanged; hostForm.VisibleChanged -= OnHostChanged; }
            hostForm = f;
            hostForm.Resize += OnHostChanged;
            hostForm.VisibleChanged += OnHostChanged;
        }

        void OnHostChanged(object sender, EventArgs e) { UpdateAnim(); }

        bool ShouldAnimate()
        {
            var f = FindForm();
            return !IsDisposed && Visible && Parent != null && f != null && f.Visible && f.WindowState != FormWindowState.Minimized;
        }

        void UpdateAnim()
        {
            bool on = ShouldAnimate();
            if (on && !anim.Enabled)
            {
                anim.Start();
                DoLayout();
                Sync();
            }
            else if (!on && anim.Enabled) anim.Stop();
        }

        void Tick()
        {
            if (!ShouldAnimate()) { anim.Stop(); return; }
            double now = ReactiveLight.Now();
            Color c = ctl.Studio.ComputeFrame(now);
            twin.KeyColor = c;
            var gp = ctl.Studio.Params;
            if (GridModes.IsGrid(gp.ModeId))
            {
                twin.KeyColorAt = delegate (int r, int k) { return GridModes.Key(gp.ModeId, r, k, now, ReactiveLight.State, gp); };
                twin.Invalidate();
            }
            else twin.KeyColorAt = null;
            viz.Step(now, c, kind, ctl.Bass, ctl.Mid, ctl.Treble, ReactiveLight.State.LastPress, speedNow);
            if (++tick % 15 == 0) RefreshStatus();
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                anim.Dispose();
                layerMenu.Dispose();
                if (hostForm != null) { hostForm.Resize -= OnHostChanged; hostForm.VisibleChanged -= OnHostChanged; }
            }
            base.Dispose(disposing);
        }
    }
}
