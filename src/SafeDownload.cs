using System;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net;
using System.Security.Cryptography;
using System.Text.RegularExpressions;

namespace Fanatic
{
    public class DownloadResult
    {
        public string Path;     // başarılıysa indirilen dosya
        public string Error;    // başarısızsa Türkçe hata
        public bool Verified;   // SHA-256 eşleşti mi
    }

    // ASUS dosyalarını kullanıcı onayından sonra indirir. Hiçbir dosyayı çalıştırmaz.
    // Kurallar: yalnızca https + *.asus.com, yönlendirmelerin her adımı kontrol edilir, boyut sınırı,
    // güvenli dosya adı, .part dosyasına yazıp SHA-256 doğrulanınca yeniden adlandırma.
    public static class SafeDownload
    {
        public const long MaxBytes = 3L * 1024 * 1024 * 1024;   // 3 GB üstü reddedilir

        public static bool IsAllowedUrl(string url)
        {
            Uri u;
            if (string.IsNullOrEmpty(url) || !Uri.TryCreate(url, UriKind.Absolute, out u)) return false;
            if (u.Scheme != Uri.UriSchemeHttps || !string.IsNullOrEmpty(u.UserInfo) || !u.IsDefaultPort) return false;
            var host = u.Host.ToLowerInvariant();
            return host == "asus.com" || host.EndsWith(".asus.com", StringComparison.Ordinal);
        }

        public static string SafeFileName(string url)
        {
            string name = "";
            Uri u;
            if (Uri.TryCreate(url, UriKind.Absolute, out u))
            {
                var path = Uri.UnescapeDataString(u.AbsolutePath);
                name = path.Split('/', '\\').LastOrDefault() ?? "";
            }
            foreach (var c in System.IO.Path.GetInvalidFileNameChars()) name = name.Replace(c, '_');
            name = name.Trim(' ', '.');
            if (name.Length > 120) name = name.Substring(name.Length - 120);
            return name == "" ? "indirme.bin" : name;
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

        public static bool Sha256Matches(string path, string expectedHex)
        {
            if (string.IsNullOrWhiteSpace(expectedHex)) return false;
            using (var sha = SHA256.Create())
            using (var f = File.OpenRead(path))
            {
                var hex = BitConverter.ToString(sha.ComputeHash(f)).Replace("-", "");
                return string.Equals(hex, expectedHex.Trim(), StringComparison.OrdinalIgnoreCase);
            }
        }

        public static string DownloadsFolder()
        {
            var profile = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
            return System.IO.Path.Combine(profile, "Downloads", "Fanatic");
        }

        public static DownloadResult Download(string url, string destDir, string expectedSha, Action<long, long> progress, Func<bool> cancelled)
        {
            var result = new DownloadResult();
            string part = null;
            try
            {
                if (!IsAllowedUrl(url)) { result.Error = "Bu bağlantı ASUS'un güvenli sunucusuna ait değil; indirilmedi."; return result; }
                Directory.CreateDirectory(destDir);
                var target = UniquePath(System.IO.Path.Combine(destDir, SafeFileName(url)));
                part = target + ".part";

                var current = new Uri(url);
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
                            var next = new Uri(current, resp.Headers["Location"] ?? "");
                            if (hop >= 5 || !IsAllowedUrl(next.AbsoluteUri)) { result.Error = "İndirme ASUS dışı bir adrese yönlendirildi; durduruldu."; return result; }
                            current = next;
                            continue;
                        }
                        if (code != 200) { result.Error = "Sunucu " + code + " döndürdü."; return result; }
                        long total = resp.ContentLength;
                        if (total > MaxBytes) { result.Error = "Dosya beklenenden büyük; indirilmedi."; return result; }

                        long done = 0;
                        var buffer = new byte[81920];
                        using (var input = resp.GetResponseStream())
                        using (var output = File.Create(part))
                        {
                            int n;
                            while ((n = input.Read(buffer, 0, buffer.Length)) > 0)
                            {
                                if (cancelled != null && cancelled()) { result.Error = "İndirme iptal edildi."; break; }
                                done += n;
                                if (done > MaxBytes) { result.Error = "Dosya beklenenden büyük; durduruldu."; break; }
                                output.Write(buffer, 0, n);
                                if (progress != null) progress(done, total);
                            }
                        }
                        if (result.Error != null) return result;
                        break;
                    }
                }

                if (!string.IsNullOrWhiteSpace(expectedSha))
                {
                    if (!Sha256Matches(part, expectedSha)) { result.Error = "Dosyanın SHA-256 özeti ASUS'un bildirdiğiyle eşleşmedi; dosya silindi."; return result; }
                    result.Verified = true;
                }
                File.Move(part, target);
                part = null;
                result.Path = target;
                return result;
            }
            catch (Exception e)
            {
                result.Error = "İndirilemedi: " + e.Message;
                return result;
            }
            finally
            {
                if (part != null && result.Path == null) try { File.Delete(part); } catch (Exception) { }
            }
        }

        static string UniquePath(string path)
        {
            if (!File.Exists(path) && !File.Exists(path + ".part")) return path;
            var dir = System.IO.Path.GetDirectoryName(path);
            var name = System.IO.Path.GetFileNameWithoutExtension(path);
            var ext = System.IO.Path.GetExtension(path);
            for (int i = 1; ; i++)
            {
                var p = System.IO.Path.Combine(dir, name + " (" + i + ")" + ext);
                if (!File.Exists(p) && !File.Exists(p + ".part")) return p;
            }
        }
    }
}
