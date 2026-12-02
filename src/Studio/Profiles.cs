using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Web.Script.Serialization;

namespace Fanatic.Studio
{
    // Bir uygulamaya özel ışık ayarı. Exe ".exe" uzantılı ya da uzantısız yazılabilir.
    public class AppProfile
    {
        public string Exe;
        public string ModeId;
        public int Primary, Secondary;   // ARGB
        public double Speed = 1, Brightness = 1;
    }

    // Uygulama profilleri: %AppData%\Fanatic\profiles.json
    public class ProfileStore
    {
        public List<AppProfile> Profiles = new List<AppProfile>();
        public AppProfile Default;

        public static string DefaultPath()
        {
            return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Fanatic", "profiles.json");
        }

        // Dosya yoksa ya da bozuksa boş depo döner.
        public static ProfileStore Load(string path)
        {
            ProfileStore s;
            try { s = new JavaScriptSerializer().Deserialize<ProfileStore>(File.ReadAllText(path)) ?? new ProfileStore(); }
            catch (Exception) { return new ProfileStore(); }
            s.Profiles = (s.Profiles ?? new List<AppProfile>()).Where(p => p != null && Clean(p.Exe) != "").ToList();
            foreach (var p in s.Profiles) Normalize(p);
            if (s.Default != null) Normalize(s.Default);
            return s;
        }

        static void Normalize(AppProfile p)
        {
            if (double.IsNaN(p.Speed) || p.Speed < 0.25 || p.Speed > 3) p.Speed = 1;
            if (double.IsNaN(p.Brightness)) p.Brightness = 1;
            p.Brightness = Math.Max(0, Math.Min(1, p.Brightness));
        }

        static readonly object SaveLock = new object();

        // Önce geçici dosyaya yazar, sonra yerine koyar (Settings.Save ile aynı).
        public void Save(string path)
        {
            lock (SaveLock)
            {
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                var tmp = path + ".tmp";
                File.WriteAllText(tmp, new JavaScriptSerializer().Serialize(this));
                if (File.Exists(path)) File.Replace(tmp, path, null);
                else File.Move(tmp, path);
            }
        }

        // Büyük/küçük harf duyarsız, ".exe" yok sayılır. Eşleşme yoksa null.
        public AppProfile Match(string exe)
        {
            var name = Clean(exe);
            if (name == "" || Profiles == null) return null;
            return Profiles.FirstOrDefault(p => p != null && string.Equals(Clean(p.Exe), name, StringComparison.OrdinalIgnoreCase));
        }

        internal static string Clean(string name)
        {
            name = (name ?? "").Trim();
            return name.EndsWith(".exe", StringComparison.OrdinalIgnoreCase) ? name.Substring(0, name.Length - 4) : name;
        }
    }

    // Ön plandaki uygulama değişince profili uygular.
    // Start() kendi zamanlayıcısını (1,5 sn) kullanır ve Apply'ı ARKA PLAN iş parçacığında yükseltir:
    // arayüz dinleyicisi Control.BeginInvoke ile UI iş parçacığına geçmelidir.
    public class ProfileWatcher : IDisposable
    {
        public const int IntervalMs = 1500;

        readonly ProfileStore store;
        readonly Func<string> foregroundExe;
        readonly object gate = new object();
        string last;          // son görülen ön plan exe'si (temiz ad); null = henüz yok
        bool manual;          // kullanıcı elle değiştirdi: exe değişene kadar Apply yok
        Timer timer;
        int ticking;

        public event Action<AppProfile> Apply;

        public ProfileWatcher(ProfileStore store, Func<string> foregroundExe = null)
        {
            this.store = store ?? new ProfileStore();
            this.foregroundExe = foregroundExe ?? new Func<string>(GameDetector.ForegroundProcessName);
        }

        // Ön plan exe'si DEĞİŞTİYSE: eşleşen profil varsa onu, yoksa profilli bir uygulamadan çıkılıyorsa Default'u uygular.
        // Okunamayan ("") ön plan değişiklik sayılmaz.
        public void Tick()
        {
            AppProfile apply = null;
            lock (gate)
            {
                string exe;
                try { exe = ProfileStore.Clean(foregroundExe()); }
                catch (Exception) { return; }
                if (exe == "") return;
                if (last != null && string.Equals(exe, last, StringComparison.OrdinalIgnoreCase)) return;

                bool leavingProfiled = last != null && store.Match(last) != null;
                last = exe;
                manual = false;
                var p = store.Match(exe);
                if (p != null) apply = p;
                else if (leavingProfiled) apply = store.Default;
            }
            if (apply != null)
            {
                var h = Apply;
                if (h != null) h(apply);
            }
        }

        // Kullanıcı modu elle değiştirdi: ön plan exe'si değişene kadar profil uygulanmaz.
        public void ManualOverride()
        {
            lock (gate) manual = true;
        }

        public bool Overridden
        {
            get { lock (gate) return manual; }
        }

        public void Start()
        {
            lock (gate)
            {
                if (timer != null) return;
                timer = new Timer(OnTimer, null, 0, IntervalMs);
            }
        }

        // Zamanlayıcıyı durdurur ve süren bir Tick'in bitmesini bekler (Apply içinden çağrılırsa beklemez).
        public void Stop()
        {
            Timer t;
            lock (gate) { t = timer; timer = null; }
            if (t == null) return;
            var done = new ManualResetEvent(false);
            // Bekleme zaman aşımına uğrarsa tutamak kapatılmaz: zamanlayıcı onu sonra işaretleyecek (kapalıysa süreç çöker).
            if (t.Dispose(done) && done.WaitOne(Thread.CurrentThread.IsThreadPoolThread ? 0 : 5000)) done.Close();
        }

        public void Dispose() { Stop(); }

        void OnTimer(object state)
        {
            if (Interlocked.Exchange(ref ticking, 1) == 1) return;   // önceki Tick sürüyor
            try { Tick(); }
            catch (Exception) { }
            finally { Interlocked.Exchange(ref ticking, 0); }
        }
    }
}
