using System;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;

namespace Fanatic
{
    public class DownloadResult
    {
        public string Path;       // başarılıysa indirilen dosya
        public string Error;      // başarısızsa Türkçe hata
        public bool Verified;     // SHA-256 eşleşti mi
        public string FinalHost;  // yönlendirmelerden sonra dosyanın geldiği sunucu
    }

    // ASUS dosyalarını kullanıcı onayından sonra indirir. Hiçbir dosyayı çalıştırmaz.
    // Kurallar: yalnızca https ve bilinen ASUS indirme sunucuları; her yönlendirme yeniden kontrol edilir;
    // boyut ASUS'un bildirdiğine göre sınırlanır; güvenli dosya adı + uzantı izin listesi; BIOS'ta SHA-256 zorunlu;
    // özet akış sırasında hesaplanır; dosyaya "internetten indirildi" (Mark-of-the-Web) işareti yazılır.
    public static class SafeDownload
    {
        public const long MaxBytes = 3L * 1024 * 1024 * 1024;

        static readonly string[] Hosts = { "dlcdnets.asus.com", "dlcdn.asus.com", "dlcdnet.asus.com", "dlcdnrog.asus.com" };
        static readonly string[] Extensions = { ".zip", ".exe", ".7z", ".cab", ".cap" };
        static readonly Regex DeviceName = new Regex(@"^(CON|PRN|AUX|NUL|COM\d|LPT\d)$", RegexOptions.IgnoreCase);

        public static bool IsAllowedUrl(string url)
        {
            Uri u;
            if (string.IsNullOrEmpty(url) || !Uri.TryCreate(url, UriKind.Absolute, out u)) return false;
            if (u.Scheme != Uri.UriSchemeHttps || !string.IsNullOrEmpty(u.UserInfo) || !u.IsDefaultPort) return false;
            return Hosts.Contains(u.IdnHost.ToLowerInvariant());
        }

        // Ekranda gösterilecek metinden yön değiştirme (bidi) ve kontrol karakterlerini atar.
        public static string CleanText(string s)
        {
            if (s == null) return "";
            var sb = new StringBuilder();
            foreach (var c in s)
            {
                var cat = char.GetUnicodeCategory(c);
                if (cat == UnicodeCategory.Format || cat == UnicodeCategory.Control) continue;
                sb.Append(c);
            }
            return Regex.Replace(sb.ToString(), @"\s+", " ").Trim();
        }

        public static string SafeFileName(string url)
        {
            string name = "";
            Uri u;
            if (Uri.TryCreate(url, UriKind.Absolute, out u))
                name = Uri.UnescapeDataString(u.AbsolutePath).Split('/', '\\').LastOrDefault() ?? "";
            var sb = new StringBuilder();
            foreach (var c in name)
                sb.Append((c < 128 && (char.IsLetterOrDigit(c) || "._ ()-".IndexOf(c) >= 0)) ? c : '_');
            name = sb.ToString().Trim(' ', '.');
            if (name.Length > 120) name = name.Substring(name.Length - 120).Trim(' ', '.');
            return name == "" ? "indirme.bin" : name;
        }

        public static bool IsAllowedExtension(string fileName)
        {
            var ext = System.IO.Path.GetExtension(fileName ?? "").ToLowerInvariant();
            var baseName = System.IO.Path.GetFileNameWithoutExtension(fileName ?? "");
            return Extensions.Contains(ext) && !DeviceName.IsMatch(baseName);
        }

        public static bool IsValidSha256(string s)
        {
            return s != null && Regex.IsMatch(s.Trim(), "^[0-9A-Fa-f]{64}$");
        }

        public static bool RequiresHash(UpdateItem item)
        {
            return (item.Category ?? "").IndexOf("BIOS", StringComparison.OrdinalIgnoreCase) >= 0
                || (item.Title ?? "").IndexOf("BIOS", StringComparison.OrdinalIgnoreCase) >= 0;
        }

        // "11.04 MB" -> bayt; bilinmiyorsa -1
        public static long ParseSize(string text)
        {
            var m = Regex.Match(text ?? "", @"([\d.,]+)\s*(KB|MB|GB)", RegexOptions.IgnoreCase);
            double v;
            if (!m.Success || !double.TryParse(m.Groups[1].Value.Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out v)) return -1;
            var unit = m.Groups[2].Value.ToUpperInvariant();
            double mult = unit == "KB" ? 1024 : unit == "MB" ? 1048576 : 1073741824;
            return (long)(v * mult);
        }

        // ASUS boyutu yuvarlar: %2 ya da en az 1 MB pay.
        public static long SizeLimit(string fileSizeText)
        {
            long expected = ParseSize(fileSizeText);
            if (expected <= 0) return MaxBytes;
            return Math.Min(MaxBytes, expected + Math.Max(expected / 50, 1048576));
        }

        public static bool Sha256Matches(string path, string expectedHex)
        {
            if (!IsValidSha256(expectedHex)) return false;
            using (var sha = SHA256.Create())
            using (var f = File.OpenRead(path))
                return string.Equals(BitConverter.ToString(sha.ComputeHash(f)).Replace("-", ""), expectedHex.Trim(), StringComparison.OrdinalIgnoreCase);
        }

        [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
        static extern int SHGetKnownFolderPath([MarshalAs(UnmanagedType.LPStruct)] Guid id, uint flags, IntPtr token, out IntPtr path);

        // Windows'un gerçek İndirilenler klasörü (OneDrive'a ya da başka sürücüye taşınmış olabilir) + \Fanatic
        public static string DownloadsFolder()
        {
            string root = null;
            IntPtr p;
            if (SHGetKnownFolderPath(new Guid("374DE290-123F-4565-9164-39C4925E467B"), 0, IntPtr.Zero, out p) == 0)
            {
                root = Marshal.PtrToStringUni(p);
                Marshal.FreeCoTaskMem(p);
            }
            if (string.IsNullOrEmpty(root))
                root = System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Downloads");
            return System.IO.Path.Combine(root, "Fanatic");
        }

        public static DownloadResult Download(UpdateItem item, string destDir, Action<long, long> progress, Func<bool> cancelled)
        {
            var result = new DownloadResult();
            string part = null;
            try
            {
                if (!IsAllowedUrl(item.Url)) { result.Error = L.T("Bu bağlantı ASUS'un indirme sunucusuna ait değil; indirilmedi."); return result; }
                var fileName = SafeFileName(item.Url);
                if (!IsAllowedExtension(fileName)) { result.Error = L.F("Bu dosya türü ({0}) güvenlik nedeniyle indirilmez.", System.IO.Path.GetExtension(fileName)); return result; }
                bool hasHash = IsValidSha256(item.Sha256);
                if (!hasHash && RequiresHash(item)) { result.Error = L.T("ASUS bu BIOS için geçerli bir SHA-256 özeti vermedi; doğrulanamayan BIOS indirilmez."); return result; }
                long limit = SizeLimit(item.FileSize);

                Directory.CreateDirectory(destDir);
                var drive = new DriveInfo(System.IO.Path.GetPathRoot(System.IO.Path.GetFullPath(destDir)));
                if (drive.AvailableFreeSpace < limit + 50L * 1048576) { result.Error = L.T("Diskte yeterli boş alan yok."); return result; }

                var current = new Uri(item.Url);
                for (int hop = 0; ; hop++)
                {
                    var req = (HttpWebRequest)WebRequest.Create(current);
                    req.AllowAutoRedirect = false;
                    req.Timeout = 30000;
                    req.ReadWriteTimeout = 60000;
                    req.UserAgent = "Fanatic";
                    using (var resp = (HttpWebResponse)req.GetResponse())
                    {
                        int code = (int)resp.StatusCode;
                        if (code >= 300 && code < 400)
                        {
                            var location = resp.Headers["Location"];
                            if (string.IsNullOrEmpty(location) || hop >= 5) { result.Error = L.T("Geçersiz yönlendirme; durduruldu."); return result; }
                            var next = new Uri(current, location);
                            if (!IsAllowedUrl(next.AbsoluteUri)) { result.Error = L.F("İndirme ASUS dışı bir adrese ({0}) yönlendirildi; durduruldu.", next.Host); return result; }
                            current = next;
                            continue;
                        }
                        if (code != 200) { result.Error = L.F("Sunucu {0} döndürdü.", code); return result; }
                        result.FinalHost = current.Host;
                        long total = resp.ContentLength;
                        if (total > limit) { result.Error = L.T("Dosya ASUS'un bildirdiğinden büyük; indirilmedi."); return result; }

                        var target = UniqueTarget(destDir, fileName, out part);
                        long done = 0;
                        var buffer = new byte[81920];
                        var clock = Stopwatch.StartNew();
                        long lastReport = -1;
                        using (var sha = SHA256.Create())
                        using (var input = resp.GetResponseStream())
                        using (var output = new FileStream(part, FileMode.CreateNew, FileAccess.Write, FileShare.None))
                        {
                            int n;
                            while ((n = input.Read(buffer, 0, buffer.Length)) > 0)
                            {
                                if (cancelled != null && cancelled()) { result.Error = L.T("İndirme iptal edildi."); return result; }
                                done += n;
                                if (done > limit) { result.Error = L.T("Dosya ASUS'un bildirdiğinden büyük; durduruldu."); return result; }
                                output.Write(buffer, 0, n);
                                sha.TransformBlock(buffer, 0, n, null, 0);
                                long ms = clock.ElapsedMilliseconds;
                                if (progress != null && ms - lastReport >= 250) { lastReport = ms; progress(done, total); }
                            }
                            sha.TransformFinalBlock(new byte[0], 0, 0);
                            if (total >= 0 && done != total) { result.Error = L.T("İndirme yarım kaldı; dosya silindi."); return result; }
                            if (progress != null) progress(done, total);
                            if (hasHash)
                            {
                                var hex = BitConverter.ToString(sha.Hash).Replace("-", "");
                                if (!string.Equals(hex, item.Sha256.Trim(), StringComparison.OrdinalIgnoreCase))
                                { result.Error = L.T("Dosyanın SHA-256 özeti ASUS'un bildirdiğiyle eşleşmedi; dosya silindi."); return result; }
                                result.Verified = true;
                            }
                        }
                        File.Move(part, target);
                        part = null;
                        MarkOfTheWeb(target, current.AbsoluteUri);
                        result.Path = target;
                        return result;
                    }
                }
            }
            catch (Exception e)
            {
                result.Error = L.F("İndirilemedi: {0}", e.Message);
                return result;
            }
            finally
            {
                if (part != null && result.Path == null) try { File.Delete(part); } catch (Exception) { }
            }
        }

        static string UniqueTarget(string dir, string fileName, out string part)
        {
            var name = System.IO.Path.GetFileNameWithoutExtension(fileName);
            var ext = System.IO.Path.GetExtension(fileName);
            for (int i = 0; ; i++)
            {
                var p = System.IO.Path.Combine(dir, i == 0 ? fileName : name + " (" + i + ")" + ext);
                if (!File.Exists(p) && !File.Exists(p + ".part")) { part = p + ".part"; return p; }
            }
        }

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        static extern IntPtr CreateFileW(string name, uint access, uint share, IntPtr sec, uint creation, uint flags, IntPtr template);
        [DllImport("kernel32.dll", SetLastError = true)]
        static extern bool WriteFile(IntPtr h, byte[] buf, int len, out int written, IntPtr overlapped);
        [DllImport("kernel32.dll")]
        static extern bool CloseHandle(IntPtr h);

        // Tarayıcıların yaptığı gibi "internetten geldi" işareti: SmartScreen ve Windows uyarıları devrede kalır.
        static void MarkOfTheWeb(string path, string hostUrl)
        {
            var h = CreateFileW(path + ":Zone.Identifier", 0x40000000, 0, IntPtr.Zero, 2 /*CREATE_ALWAYS*/, 0, IntPtr.Zero);
            if (h == new IntPtr(-1)) return;
            try
            {
                var data = Encoding.ASCII.GetBytes("[ZoneTransfer]\r\nZoneId=3\r\nHostUrl=" + hostUrl + "\r\n");
                int written;
                WriteFile(h, data, data.Length, out written, IntPtr.Zero);
            }
            finally { CloseHandle(h); }
        }
    }
}
