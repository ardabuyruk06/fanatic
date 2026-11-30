using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Threading;
using System.Windows.Forms;

namespace Fanatic.UI
{
    // İndirme izni: kullanıcı ne indirileceğini, nereden ve nereye gideceğini görür, onaylarsa indirilir.
    // İndirilen dosya çalıştırılmaz; yalnızca klasörde gösterilir.
    class DownloadDialog : Form
    {
        readonly UpdateItem item;
        readonly Label info = new Label();
        readonly Label progressText = new Label();
        readonly ProgressStrip strip = new ProgressStrip();
        readonly FlatButton primary = new FlatButton(L.T("İndir")) { Primary = true, Width = Theme.S(130) };
        readonly FlatButton secondary = new FlatButton(L.T("Vazgeç")) { Width = Theme.S(110) };
        volatile bool cancel;
        bool running;
        string downloadedPath;

        public DownloadDialog(UpdateItem item)
        {
            this.item = item;
            Text = L.T("İndirme izni");
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = MinimizeBox = false;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.CenterParent;
            BackColor = Theme.Bg;
            ForeColor = Theme.Text;
            Font = Theme.Body;
            ClientSize = new Size(Theme.S(560), Theme.S(330));
            Padding = new Padding(Theme.S(28));

            var title = new Label { Text = SafeDownload.CleanText(item.Title), Font = Theme.H2, AutoSize = true, MaximumSize = new Size(Theme.S(500), 0), Location = new Point(Theme.S(28), Theme.S(24)) };
            Uri u;
            string host = Uri.TryCreate(item.Url, UriKind.Absolute, out u) ? u.Host : "?";
            bool hasHash = SafeDownload.IsValidSha256(item.Sha256);
            info.Text =
                L.F("Sürüm        {0}   ·   {1}", SafeDownload.CleanText(item.Version), item.ReleaseDate) + "\r\n" +
                L.F("Boyut        {0}", item.FileSize) + "\r\n" +
                L.F("Kaynak       {0}", host) + "\r\n" +
                L.F("Hedef        {0}", Path.Combine(SafeDownload.DownloadsFolder(), SafeDownload.SafeFileName(item.Url))) + "\r\n" +
                L.F("Doğrulama    {0}", hasHash ? L.T("SHA-256 ile doğrulanacak") : SafeDownload.RequiresHash(item) ? L.T("Özet yok — BIOS doğrulanamadan indirilmez") : L.T("ASUS özet vermedi; DOĞRULANMADAN indirilecek"));
            info.Font = Theme.Mono;
            info.ForeColor = Theme.Muted;
            info.AutoSize = true;
            info.MaximumSize = new Size(Theme.S(504), 0);
            info.Location = new Point(Theme.S(28), Theme.S(70));

            strip.Location = new Point(Theme.S(28), Theme.S(196));
            strip.Size = new Size(Theme.S(504), Theme.S(6));
            progressText.AutoSize = true;
            progressText.Font = Theme.Small;
            progressText.ForeColor = Theme.Muted;
            progressText.Location = new Point(Theme.S(28), Theme.S(210));
            progressText.Text = L.T("Dosya bilgisayarınızda çalıştırılmaz. İndirme sonrası klasörde gösterilir.");

            primary.Location = new Point(ClientSize.Width - Theme.S(28) - primary.Width, ClientSize.Height - Theme.S(28) - primary.Height);
            secondary.Location = new Point(primary.Left - Theme.S(10) - secondary.Width, primary.Top);
            primary.Click += delegate { OnPrimary(); };
            secondary.Click += delegate { OnSecondary(); };
            if (!SafeDownload.IsAllowedUrl(item.Url) || !SafeDownload.IsAllowedExtension(SafeDownload.SafeFileName(item.Url)))
            {
                primary.Enabled = false;
                progressText.Text = L.T("Bu bağlantı ya da dosya türü güvenli değil; indirilemez.");
            }
            else if (!hasHash && SafeDownload.RequiresHash(item))
            {
                primary.Enabled = false;
                progressText.Text = L.T("ASUS bu BIOS için SHA-256 özeti vermedi; doğrulanamayan BIOS indirilmez.");
            }
            else if (!hasHash)
            {
                primary.Text = L.T("Yine de indir");
                progressText.Text = L.T("Bu dosya doğrulanamayacak. Yalnızca güveniyorsanız indirin.");
            }

            Controls.AddRange(new Control[] { title, info, strip, progressText, primary, secondary });
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            Theme.DarkTitleBar(Handle);
        }

        void OnPrimary()
        {
            if (downloadedPath != null)
            {
                // Dosyayı klasörde seç; çalıştırma.
                var explorer = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "explorer.exe");
                try { Process.Start(explorer, "/select,\"" + downloadedPath + "\""); } catch (Exception) { }
                Close();
                return;
            }
            if (running) return;
            running = true;
            primary.Enabled = false;
            secondary.Text = L.T("İptal");
            var t = new Thread(delegate ()
            {
                var r = SafeDownload.Download(item, SafeDownload.DownloadsFolder(),
                    delegate (long done, long total) { Post(delegate { ShowProgress(done, total); }); },
                    delegate { return cancel; });
                Post(delegate { Finish(r); });
            }) { IsBackground = true, Name = "Fanatic indirme" };
            t.Start();
        }

        void OnSecondary()
        {
            if (running) { cancel = true; return; }
            Close();
        }

        void ShowProgress(long done, long total)
        {
            strip.Value = total > 0 ? (float)done / total : 0;
            progressText.Text = (done / 1048576.0).ToString("0.0") + " MB" + (total > 0 ? " / " + (total / 1048576.0).ToString("0.0") + " MB" : "");
        }

        void Finish(DownloadResult r)
        {
            running = false;
            secondary.Text = L.T("Kapat");
            if (r.Error != null)
            {
                strip.Value = 0;
                progressText.ForeColor = Theme.Text;
                progressText.Text = r.Error;
                primary.Enabled = SafeDownload.IsAllowedUrl(item.Url);
                primary.Text = L.T("Tekrar dene");
                cancel = false;
                return;
            }
            downloadedPath = r.Path;
            strip.Value = 1;
            progressText.ForeColor = Theme.Text;
            progressText.Text = (r.Verified ? L.T("İndirildi ve SHA-256 doğrulandı.") : L.T("İndirildi (ASUS özet vermediği için doğrulanamadı).")) + "  " + Path.GetFileName(r.Path) + "  ·  " + r.FinalHost;
            primary.Text = L.T("Klasörde göster");
            primary.Enabled = true;
        }

        void Post(Action a)
        {
            try { if (!IsDisposed) BeginInvoke(a); } catch (InvalidOperationException) { }
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            cancel = true;
            base.OnFormClosing(e);
        }
    }

    class ProgressStrip : Control
    {
        float value;
        public float Value { get { return value; } set { this.value = Math.Max(0, Math.Min(1, value)); Invalidate(); } }

        public ProgressStrip()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.Clear(Theme.Panel2);
            using (var b = new SolidBrush(Theme.Accent))
                e.Graphics.FillRectangle(b, 0, 0, Width * value, Height);
        }
    }
}
