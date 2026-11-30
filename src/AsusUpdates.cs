using System;
using System.Collections;
using System.Collections.Generic;
using System.Net;
using System.Text;
using System.Text.RegularExpressions;
using System.Web.Script.Serialization;

namespace Fanatic
{
    public class UpdateItem
    {
        public string Category, Title, Version, ReleaseDate, FileSize, Url, Sha256;

        public int VersionNumber()
        {
            var m = Regex.Match(Version ?? "", @"\d+");
            int v;
            return m.Success && int.TryParse(m.Value, out v) ? v : -1;
        }
    }

    public class FetchResult
    {
        public List<UpdateItem> Items = new List<UpdateItem>();
        public string Error;
    }

    // ASUS'un destek sitesindeki BIOS ve sürücü listesini okur. ASUS'a yalnızca model adı gider.
    public static class AsusUpdates
    {
        const string Base = "https://rog.asus.com/support/webapi/product/";

        public static string BiosUrl(string model)
        {
            var m = Uri.EscapeDataString(model);
            return Base + "GetPDBIOS?website=global&model=" + m + "&cpu=" + m;
        }

        public static string DriversUrl(string model)
        {
            var m = Uri.EscapeDataString(model);
            return Base + "GetPDDrivers?website=global&model=" + m + "&cpu=" + m + "&osid=52";
        }

        public static List<UpdateItem> Parse(string json)
        {
            var list = new List<UpdateItem>();
            // Sürücü listesi ~3,8 MB; varsayılan 2 MB sınırı yetmez.
            var js = new JavaScriptSerializer { MaxJsonLength = int.MaxValue, RecursionLimit = 256 };
            var root = js.DeserializeObject(json) as IDictionary<string, object>;
            if (root == null) return list;
            var result = Get(root, "Result") as IDictionary<string, object>;
            if (result == null) return list;
            var groups = Get(result, "Obj") as IEnumerable;
            if (groups == null) return list;

            foreach (var g in groups)
            {
                var group = g as IDictionary<string, object>;
                if (group == null) continue;
                var files = Get(group, "Files") as IEnumerable;
                if (files == null) continue;
                foreach (var f in files)
                {
                    var file = f as IDictionary<string, object>;
                    if (file == null) continue;
                    var dl = Get(file, "DownloadUrl") as IDictionary<string, object>;
                    list.Add(new UpdateItem
                    {
                        Category = Str(Get(group, "Name")),
                        Title = Str(Get(file, "Title")),
                        Version = Str(Get(file, "Version")),
                        ReleaseDate = Str(Get(file, "ReleaseDate")),
                        FileSize = Str(Get(file, "FileSize")),
                        Sha256 = Str(Get(file, "sha256")),
                        Url = dl == null ? "" : Str(Get(dl, "Global")),
                    });
                }
            }
            return list;
        }

        public static UpdateItem LatestBios(List<UpdateItem> items)
        {
            UpdateItem best = null;
            foreach (var i in items)
                if (best == null || i.VersionNumber() > best.VersionNumber()) best = i;
            return best;
        }

        const int MaxJsonBytes = 16 * 1024 * 1024;

        // ASUS listesini okur: yalnızca https://rog.asus.com, yönlendirme yok, en fazla 16 MB, toplam süre sınırlı.
        public static FetchResult Fetch(string url, int timeoutMs)
        {
            var r = new FetchResult();
            try
            {
                var req = (HttpWebRequest)WebRequest.Create(url);
                req.AllowAutoRedirect = false;
                req.Timeout = timeoutMs;
                req.ReadWriteTimeout = timeoutMs;
                req.UserAgent = "Fanatic";
                req.AutomaticDecompression = DecompressionMethods.GZip | DecompressionMethods.Deflate;
                using (var resp = (HttpWebResponse)req.GetResponse())
                {
                    if ((int)resp.StatusCode != 200) { r.Error = L.F("ASUS sunucusu {0} döndürdü.", (int)resp.StatusCode); return r; }
                    var clock = System.Diagnostics.Stopwatch.StartNew();
                    var ms = new System.IO.MemoryStream();
                    var buffer = new byte[65536];
                    using (var input = resp.GetResponseStream())
                    {
                        int n;
                        while ((n = input.Read(buffer, 0, buffer.Length)) > 0)
                        {
                            if (ms.Length + n > MaxJsonBytes) { r.Error = L.T("ASUS yanıtı beklenenden büyük; okunmadı."); return r; }
                            if (clock.ElapsedMilliseconds > timeoutMs * 2L) { r.Error = L.T("ASUS sunucusu çok yavaş yanıt verdi."); return r; }
                            ms.Write(buffer, 0, n);
                        }
                    }
                    r.Items = Parse(Encoding.UTF8.GetString(ms.ToArray()));
                }
            }
            catch (WebException e)
            {
                r.Error = L.F("ASUS sunucusuna ulaşılamadı: {0}", e.Message);
            }
            catch (Exception e)
            {
                r.Error = L.F("ASUS yanıtı okunamadı: {0}", e.Message);
            }
            return r;
        }

        static object Get(IDictionary<string, object> d, string key)
        {
            object v;
            return d.TryGetValue(key, out v) ? v : null;
        }

        static string Str(object o) { return o == null ? "" : o.ToString(); }

    }
}
