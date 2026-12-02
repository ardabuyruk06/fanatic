using System;
using System.Management;

namespace Fanatic.Studio
{
    // ASUS ATK kısayol olayları (Fn tuş birleşimleri), ASUS yazılımı olmadan.
    // Fn tuşunu klavye denetleyicisi (EC) işler; klavye kancası göremez. Olay, ATK sürücüsünün WMI sınıfı
    // AsusAtkWmiEvent (root\wmi) üzerinden gelir. Olaylar WMI iş parçacığında yükselir: arayüz BeginInvoke etmeli.
    public class AtkEvents : IDisposable
    {
        public const int CodeAuraNext = 0xB3, CodeAuraPrev = 0xB2;

        readonly object gate = new object();
        ManagementEventWatcher watcher;

        public event Action<int> Event;
        public event Action AuraNext;
        public event Action AuraPrev;

        public string Error { get; private set; }

        public bool Running
        {
            get { lock (gate) return watcher != null; }
        }

        // Sınıf yoksa ya da erişim reddedilirse false döner ve Error'u doldurur; istisna fırlatmaz.
        public bool Start()
        {
            lock (gate)
            {
                if (watcher != null) return true;
                ManagementEventWatcher w = null;
                try
                {
                    w = new ManagementEventWatcher(new ManagementScope(@"root\wmi"), new WqlEventQuery("SELECT * FROM AsusAtkWmiEvent"));
                    w.EventArrived += OnArrived;
                    w.Start();
                    watcher = w;
                    Error = null;
                    return true;
                }
                catch (Exception e)
                {
                    Error = Describe(e);
                    if (w != null)
                    {
                        try { w.EventArrived -= OnArrived; w.Dispose(); } catch (Exception) { }
                    }
                    return false;
                }
            }
        }

        public void Stop()
        {
            ManagementEventWatcher w;
            lock (gate) { w = watcher; watcher = null; }
            if (w == null) return;
            try { w.EventArrived -= OnArrived; w.Stop(); } catch (Exception) { }
            try { w.Dispose(); } catch (Exception) { }
        }

        public void Dispose() { Stop(); }

        static string Describe(Exception e)
        {
            var me = e as ManagementException;
            if (me != null && (me.ErrorCode == ManagementStatus.InvalidClass || me.ErrorCode == ManagementStatus.NotFound
                || me.ErrorCode == ManagementStatus.InvalidNamespace))
                return L.T("ASUS olay servisi bulunamadı (AsusAtkWmiEvent).");
            if (e is UnauthorizedAccessException || (me != null && me.ErrorCode == ManagementStatus.AccessDenied))
                return L.T("ASUS olay servisine erişim reddedildi.");
            return L.F("ASUS olay servisi başlatılamadı: {0}", e.Message);
        }

        void OnArrived(object sender, EventArrivedEventArgs e)
        {
            try
            {
                var v = e.NewEvent["EventID"];
                if (v == null) return;
                Dispatch(Convert.ToInt32(v));
            }
            catch (Exception) { }   // dinleyicideki bir hata WMI iş parçacığını düşürmesin
        }

        // Bir olay kodunu dinleyicilere dağıtır (testlerde doğrudan çağrılır).
        public void Dispatch(int code)
        {
            var any = Event;
            if (any != null) any(code);
            if (code == CodeAuraNext) { var h = AuraNext; if (h != null) h(); }
            else if (code == CodeAuraPrev) { var h = AuraPrev; if (h != null) h(); }
        }

        // Belgeler için bilinen kodlar. B3/B2 dışındakiler topluluk kaynaklı, bu cihazda doğrulanmadı.
        public static string[] DescribeKnownCodes()
        {
            return new[]
            {
                "0xB3 · " + L.T("Fn + Sağ ok: Aura modu ileri (TUF)"),
                "0xB2 · " + L.T("Aura modu geri (görülürse)"),
                "0xC4 · " + L.T("Klavye ışığı artır (doğrulanmadı)"),
                "0xC5 · " + L.T("Klavye ışığı azalt (doğrulanmadı)"),
                "0xAE · " + L.T("Fn + F5: performans modu (doğrulanmadı)"),
                "0x7C · " + L.T("Mikrofonu kapat/aç (doğrulanmadı)"),
                "0x38 · " + L.T("Armoury Crate / ROG tuşu (doğrulanmadı)"),
                "0x6B · " + L.T("Dokunmatik yüzeyi kapat/aç (doğrulanmadı)"),
            };
        }
    }
}
