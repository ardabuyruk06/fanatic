using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace Fanatic.UI
{
    class UpdatesTab : UserControl
    {
        string model;
        readonly int installedBios;
        readonly Action<string, Color> status;

        readonly Card biosCard = new Card();
        readonly Label biosTitle = new Label();
        readonly Label biosDetail = new Label();
        readonly FlatButton biosDownload = new FlatButton(L.T("BIOS'u indir")) { Primary = true, Width = Theme.S(140), Visible = false };
        readonly FlatButton refresh = new FlatButton(L.T("Yenile"));
        readonly FlatButton download = new FlatButton(L.T("İndir…")) { Width = Theme.S(150), Enabled = false };
        readonly Label info = new Label();
        readonly ListView list = new ListView();
        UpdateItem latestBios;
        bool busy;
        DateTime lastLoaded = DateTime.MinValue;
        public Action<FetchResult[]> Loaded;   // MainForm: yeni güncelleme takibi ve bildirim

        public UpdatesTab(string model, int installedBios, Action<string, Color> status)
        {
            this.model = model;
            this.installedBios = installedBios;
            this.status = status;
            BackColor = Theme.Bg;
            Dock = DockStyle.Fill;

            // BIOS kartı
            biosCard.Dock = DockStyle.Top;
            biosCard.Height = Theme.S(92);
            biosTitle.Font = Theme.H2;
            biosTitle.AutoSize = true;
            biosTitle.BackColor = Color.Transparent;
            biosTitle.ForeColor = Theme.Text;
            biosTitle.Location = new Point(Theme.S(18), Theme.S(18));
            biosTitle.Text = "BIOS";
            biosDetail.Font = Theme.Body;
            biosDetail.AutoSize = true;
            biosDetail.BackColor = Color.Transparent;
            biosDetail.ForeColor = Theme.Muted;
            biosDetail.Location = new Point(Theme.S(18), Theme.S(50));
            biosDetail.Text = L.F("Kurulu sürüm: {0}", installedBios < 0 ? L.T("okunamadı") : installedBios.ToString());
            biosDownload.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            biosDownload.Location = new Point(biosCard.Width - biosDownload.Width - Theme.S(18), Theme.S(28));
            biosDownload.Click += delegate { if (latestBios != null) Download(latestBios); };
            biosCard.Controls.Add(biosTitle);
            biosCard.Controls.Add(biosDetail);
            biosCard.Controls.Add(biosDownload);

            // Araç çubuğu
            var bar = new Panel { Dock = DockStyle.Top, Height = Theme.S(56), BackColor = Theme.Bg, Padding = new Padding(0, Theme.S(12), 0, Theme.S(8)) };
            refresh.Dock = DockStyle.Right;
            download.Dock = DockStyle.Right;
            info.Dock = DockStyle.Fill;
            info.ForeColor = Theme.Muted;
            info.TextAlign = ContentAlignment.MiddleLeft;
            info.Text = L.F("Model: {0}", model == "" ? L.T("okunamadı") : model);
            refresh.Click += delegate { LoadUpdates(); };
            download.Click += delegate { OpenSelected(); };
            bar.Controls.Add(info);
            bar.Controls.Add(new Panel { Dock = DockStyle.Right, Width = Theme.S(8), BackColor = Theme.Bg });
            bar.Controls.Add(refresh);
            bar.Controls.Add(new Panel { Dock = DockStyle.Right, Width = Theme.S(8), BackColor = Theme.Bg });
            bar.Controls.Add(download);

            // Liste
            list.Dock = DockStyle.Fill;
            list.View = View.Details;
            list.FullRowSelect = true;
            list.MultiSelect = false;
            list.HeaderStyle = ColumnHeaderStyle.Nonclickable;
            list.BorderStyle = BorderStyle.None;
            list.BackColor = Theme.Panel;
            list.ForeColor = Theme.Text;
            list.Font = Theme.Body;
            list.OwnerDraw = true;
            list.Columns.Add(L.T("Başlık"), Theme.S(420));
            list.Columns.Add(L.T("Sürüm"), Theme.S(170));
            list.Columns.Add(L.T("Tarih"), Theme.S(110));
            list.Columns.Add(L.T("Boyut"), Theme.S(100));
            list.DrawColumnHeader += DrawHeader;
            list.DrawItem += delegate (object s, DrawListViewItemEventArgs e) { e.DrawDefault = false; };
            list.DrawSubItem += DrawCell;
            list.SelectedIndexChanged += delegate { download.Enabled = list.SelectedItems.Count > 0; };
            list.DoubleClick += delegate { OpenSelected(); };
            list.Resize += delegate { FitColumns(); };
            Theme.DoubleBuffer(list);
            Theme.DarkScroll(list);

            var listHost = new Card { Dock = DockStyle.Fill, Padding = new Padding(Theme.S(6)) };
            listHost.Controls.Add(list);

            Controls.Add(listHost);
            Controls.Add(bar);
            Controls.Add(biosCard);
        }

        void FitColumns()
        {
            // Sütunlar liste genişliğine oranla: uyarı paneli açılıp liste daralınca yatay kaydırma çıkmasın.
            int w = list.ClientSize.Width - Theme.S(24);
            list.Columns[2].Width = Math.Max(Theme.S(106), w * 13 / 100);
            list.Columns[3].Width = Math.Max(Theme.S(88), w * 11 / 100);
            list.Columns[1].Width = Math.Max(Theme.S(110), w * 22 / 100);
            list.Columns[0].Width = w - list.Columns[1].Width - list.Columns[2].Width - list.Columns[3].Width;
        }

        // Elle girilen model değişince: liste yeni modelle yeniden alınır.
        public void SetModel(string newModel)
        {
            if (newModel == model) return;
            model = newModel;
            lastLoaded = DateTime.MinValue;
            info.ForeColor = Theme.Muted;
            info.Text = L.F("Model: {0}", model == "" ? L.T("okunamadı") : model);
            if (Parent != null) LoadUpdates();
        }

        // Sekme her açıldığında liste 5 dakikadan eskiyse ASUS'tan yeniden çekilir.
        public void EnsureLoaded()
        {
            if ((DateTime.Now - lastLoaded).TotalMinutes > 5) LoadUpdates();
        }

        public void LoadUpdates()
        {
            if (busy) return;
            if (model == "")
            {
                info.Text = L.T("Laptop modeli okunamadı; ASUS'tan liste alınamıyor.");
                info.ForeColor = Theme.Bad;
                return;
            }
            busy = true;
            refresh.Enabled = false;
            info.ForeColor = Theme.Muted;
            info.Text = L.F("ASUS'tan {0} için güncellemeler alınıyor…", model);
            string requested = model;   // sonuç gelene kadar model değişirse eski sonuç gösterilmez
            var worker = new BackgroundWorker();
            worker.DoWork += delegate (object s, DoWorkEventArgs e)
            {
                e.Result = new[]
                {
                    AsusUpdates.Fetch(AsusUpdates.BiosUrl(requested), 20000),
                    AsusUpdates.Fetch(AsusUpdates.DriversUrl(requested), 60000),
                };
            };
            worker.RunWorkerCompleted += delegate (object s, RunWorkerCompletedEventArgs e)
            {
                busy = false;
                refresh.Enabled = true;
                if (IsDisposed) return;
                if (requested != model) { LoadUpdates(); return; }
                var results = (FetchResult[])e.Result;
                if (results[0].Error == null && results[1].Error == null) lastLoaded = DateTime.Now;
                Show(results);
                if (Loaded != null) Loaded(results);
            };
            worker.RunWorkerAsync();
        }

        void Show(FetchResult[] results)
        {
            var bios = results[0];
            var drivers = results[1];
            latestBios = AsusUpdates.LatestBios(bios.Items);
            ShowBios(bios.Error);

            list.BeginUpdate();
            list.Items.Clear();
            list.Groups.Clear();
            var all = bios.Items.Concat(drivers.Items).ToList();
            foreach (var category in all.Select(i => i.Category).Distinct())
            {
                var group = new ListViewGroup(category);
                list.Groups.Add(group);
                foreach (var item in all.Where(i => i.Category == category).OrderByDescending(i => i.ReleaseDate))
                {
                    var row = new ListViewItem(new[] { item.Title, item.Version, item.ReleaseDate, item.FileSize }, group) { Tag = item };
                    list.Items.Add(row);
                }
            }
            list.EndUpdate();
            FitColumns();

            if (drivers.Error != null || bios.Error != null)
            {
                info.ForeColor = Theme.Bad;
                info.Text = drivers.Error ?? bios.Error;
                status(L.T("Güncellemeler alınamadı. İnternet bağlantınızı kontrol edip Yenile'ye basın."), Theme.Bad);
            }
            else
            {
                info.ForeColor = Theme.Muted;
                info.Text = L.F("{0} · {1} sürücü, {2} BIOS dosyası · {3} itibarıyla", model, drivers.Items.Count, bios.Items.Count, DateTime.Now.ToString("HH:mm"));
                status(L.T("Güncelleme listesi ASUS'tan alındı."), Theme.Good);
            }
        }

        void ShowBios(string error)
        {
            if (latestBios == null)
            {
                biosTitle.Text = L.T("BIOS bilgisi alınamadı");
                biosTitle.ForeColor = Theme.Bad;
                biosDetail.Text = error ?? L.T("ASUS bu model için BIOS listesi döndürmedi.");
                biosDownload.Visible = false;
                return;
            }
            int latest = latestBios.VersionNumber();
            if (installedBios < 0)
            {
                biosTitle.Text = L.T("Kurulu BIOS sürümü okunamadı");
                biosTitle.ForeColor = Theme.Text;
                biosDetail.Text = L.F("En yeni: {0} ({1}). BIOS ekranından elle karşılaştırın.", latest, latestBios.ReleaseDate);
                biosDownload.Visible = true;
                biosDownload.Location = new Point(biosCard.Width - biosDownload.Width - Theme.S(18), Theme.S(28));
                return;
            }
            bool upToDate = installedBios >= latest;
            biosTitle.Text = upToDate ? L.T("✓  BIOS güncel") : L.T("BIOS güncellemesi var");
            biosTitle.ForeColor = upToDate ? Theme.Good : Theme.Accent;
            biosDetail.Text = L.F("Kurulu: {0}   ·   En yeni: {1} ({2}, {3})", installedBios < 0 ? L.T("okunamadı") : installedBios.ToString(),
                              latest, latestBios.ReleaseDate, latestBios.FileSize);
            biosDownload.Visible = !upToDate;
            biosDownload.Location = new Point(biosCard.Width - biosDownload.Width - Theme.S(18), Theme.S(28));
        }

        void OpenSelected()
        {
            if (list.SelectedItems.Count == 0) return;
            var item = (UpdateItem)list.SelectedItems[0].Tag;
            Download(item);
        }

        // İndirme her zaman izin penceresinden geçer; yalnızca ASUS'un https sunucularından.
        void Download(UpdateItem item)
        {
            if (!SafeDownload.IsAllowedUrl(item.Url))
            {
                status(L.T("Bu dosyanın bağlantısı ASUS'un güvenli sunucusuna ait değil; indirilemez."), Theme.Bad);
                return;
            }
            using (var dlg = new DownloadDialog(item)) dlg.ShowDialog(FindForm());
        }

        void DrawHeader(object sender, DrawListViewColumnHeaderEventArgs e)
        {
            using (var b = new SolidBrush(Theme.Panel2)) e.Graphics.FillRectangle(b, e.Bounds);
            var r = new Rectangle(e.Bounds.X + Theme.S(8), e.Bounds.Y, e.Bounds.Width - Theme.S(8), e.Bounds.Height);
            TextRenderer.DrawText(e.Graphics, e.Header.Text, Theme.Small, r, Theme.Muted, TextFormatFlags.VerticalCenter | TextFormatFlags.Left);
        }

        void DrawCell(object sender, DrawListViewSubItemEventArgs e)
        {
            Color bg = e.Item.Selected ? Theme.Mix(Theme.Panel, Theme.Accent, 0.25f) : Theme.Panel;
            using (var b = new SolidBrush(bg)) e.Graphics.FillRectangle(b, e.Bounds);
            var color = e.ColumnIndex == 0 ? Theme.Text : Theme.Muted;
            var r = new Rectangle(e.Bounds.X + Theme.S(8), e.Bounds.Y, e.Bounds.Width - Theme.S(10), e.Bounds.Height);
            TextRenderer.DrawText(e.Graphics, e.SubItem.Text, Theme.Body, r, color,
                TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.EndEllipsis | TextFormatFlags.SingleLine);
        }
    }
}
