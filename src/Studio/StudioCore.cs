using System;
using System.Diagnostics;
using System.Drawing;
using System.Security.Principal;
using System.Threading;
using Microsoft.Win32;

namespace Fanatic.Studio
{
    public enum StudioStatus { Ok, NoDevice, NotAdmin, DynamicLightingLock, Reconnecting }

    public static class StudioEnv
    {
        public static bool IsAdmin()
        {
            try
            {
                using (var id = WindowsIdentity.GetCurrent())
                    return new WindowsPrincipal(id).IsInRole(WindowsBuiltInRole.Administrator);
            }
            catch { return false; }
        }

        // Windows "Dinamik Aydınlatma": HKCU\Software\Microsoft\Lighting\AmbientLightingEnabled (DWORD 1 = açık). Yoksa kapalı.
        public static bool DynamicLightingOn()
        {
            try
            {
                using (var k = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Lighting"))
                {
                    if (k == null) return false;
                    object v = k.GetValue("AmbientLightingEnabled");
                    return v is int && (int)v == 1;
                }
            }
            catch { return false; }
        }
    }

    public static class StudioCore
    {
        // "Ekran" karışımı: 255 - (255-a)(255-b)/255, kanal başına.
        public static Color ScreenAdd(Color a, Color b)
        {
            return RgbMath.Rgb(255 - (255 - a.R) * (255 - b.R) / 255.0,
                               255 - (255 - a.G) * (255 - b.G) / 255.0,
                               255 - (255 - a.B) * (255 - b.B) / 255.0);
        }

        // Tek kare: temel mod + (varsa) tepki katmanı + parlaklık.
        // out = Lerp(base, ScreenAdd(base, katman), Blend) × Brightness; katman rengi zaten zarfla ölçeklenmiş.
        public static Color Compose(double now, StudioInputs inp, StudioParams p)
        {
            if (p == null) p = new StudioParams();
            if (inp == null) inp = new StudioInputs();
            var mode = StudioModes.Find(p.ModeId) ?? StudioModes.All[0];
            Color c = mode.Frame(now, inp, p);

            var layerMode = p.ReactiveLayerId == null ? null : StudioModes.Find(p.ReactiveLayerId);
            var layer = layerMode as IReactiveLayer;
            if (layer != null)
            {
                double blend = double.IsNaN(p.Blend) ? 0 : Math.Max(0, Math.Min(1, p.Blend));
                if (blend > 0) c = RgbMath.Lerp(c, ScreenAdd(c, layer.Layer(now, inp, p)), blend);
            }

            double br = double.IsNaN(p.Brightness) ? 1 : p.Brightness;
            return RgbMath.Scale(c, br);
        }

        // Durum kararı (saf; testlenebilir).
        public static StudioStatus Evaluate(bool haveLight, bool isAuraHid, bool acpiConnected, bool admin, bool dynamicLighting, bool reconnecting)
        {
            if (!haveLight) return (!acpiConnected && !admin) ? StudioStatus.NotAdmin : StudioStatus.NoDevice;
            if (reconnecting) return StudioStatus.Reconnecting;
            if (isAuraHid && dynamicLighting) return StudioStatus.DynamicLightingLock;
            return StudioStatus.Ok;
        }
    }

    // Işık stüdyosu: tek bölgeli klavyeye kare başına tek renk. Donanım iş parçacığı en çok 25 kare/sn yazar,
    // aynı renk tekrar gönderilmez; art arda hatalarda aygıtı 3 sn'de bir yeniden arar.
    public class LightStudio : IDisposable
    {
        const int FrameMs = 40;                // 25 kare/sn
        const int ErrorLimit = 5;
        const int AwakeMs = 60000;
        const int DynamicCheckMs = 5000;
        internal int RetryMs = 3000;           // testler kısaltabilir

        readonly AsusAcpi acpi;
        readonly Func<StudioInputs> inputs;
        readonly Func<IKeyboardLight> detect;
        readonly object sync = new object();

        volatile IKeyboardLight light;
        volatile StudioParams prm = new StudioParams();
        volatile TufWrite writeMode = TufAcpiLight.DefaultWrite;
        Thread thread;
        ManualResetEvent stopEvent;

        volatile StudioStatus status;
        volatile bool reconnecting, dynamicLighting;
        int framesSent, writes, lastSentArgb = Color.Black.ToArgb();

        public event Action<StudioStatus> StatusChanged;

        public LightStudio(AsusAcpi acpi, Func<StudioInputs> inputs)
            : this(acpi, inputs, delegate { return KeyboardLights.Detect(acpi); }) { }

        // detect: aygıt bulucu (testlerde sahte ışık). acpi null olabilir.
        public LightStudio(AsusAcpi acpi, Func<StudioInputs> inputs, Func<IKeyboardLight> detect)
        {
            this.acpi = acpi;
            this.inputs = inputs;
            this.detect = detect;
            IKeyboardLight l = null;
            try { if (detect != null) l = detect(); } catch { l = null; }
            light = l;
            ApplyWriteMode(l);
            dynamicLighting = l is AuraHidLight && StudioEnv.DynamicLightingOn();
            status = ComputeStatus();
        }

        // Okuma ve yazma kopya üzerinden: değiştirmek için Params'ı alın, düzenleyin, geri atayın.
        public StudioParams Params
        {
            get { return prm.Clone(); }
            set { prm = value == null ? new StudioParams() : value.Clone(); }
        }

        public Color LastSent { get { return Color.FromArgb(Thread.VolatileRead(ref lastSentArgb)); } }
        public int FramesSent { get { return Thread.VolatileRead(ref framesSent); } }
        public int Writes { get { return Thread.VolatileRead(ref writes); } }
        public StudioStatus Status { get { return status; } }

        public string BackendName
        {
            get { var l = light; return l == null ? "" : l.Name; }
        }

        public TufWrite WriteMode
        {
            get { return writeMode; }
            set { writeMode = value; ApplyWriteMode(light); }
        }

        void ApplyWriteMode(IKeyboardLight l)
        {
            var tuf = l as TufAcpiLight;
            if (tuf != null) tuf.Write = writeMode;
        }

        StudioInputs ReadInputs()
        {
            if (inputs == null) return new StudioInputs();
            try { return inputs() ?? new StudioInputs(); } catch { return new StudioInputs(); }
        }

        // Arayüz önizlemesi de bunu kullanır (60 fps). now: ReactiveLight.Now() saati.
        public Color ComputeFrame(double now)
        {
            try { return StudioCore.Compose(now, ReadInputs(), prm); }
            catch { return Color.Black; }
        }

        StudioStatus ComputeStatus()
        {
            var l = light;
            bool connected = acpi != null && acpi.IsConnected;
            bool admin = l == null && !connected ? StudioEnv.IsAdmin() : true;
            return StudioCore.Evaluate(l != null, l is AuraHidLight, connected, admin, dynamicLighting, reconnecting);
        }

        void UpdateStatus()
        {
            var s = ComputeStatus();
            if (s == status) return;
            status = s;
            var h = StatusChanged;
            if (h != null) { try { h(s); } catch { } }
        }

        public void Start()
        {
            Stop();
            if (light == null) { UpdateStatus(); return; }
            var ev = new ManualResetEvent(false);
            var th = new Thread(delegate () { Loop(ev); });
            th.IsBackground = true;
            th.Name = "Fanatic Light Studio";
            lock (sync) { stopEvent = ev; thread = th; }
            th.Start();
        }

        public void Stop()
        {
            Thread th;
            ManualResetEvent ev;
            lock (sync)
            {
                th = thread; ev = stopEvent;
                thread = null; stopEvent = null;
            }
            try { if (ev != null) ev.Set(); } catch { }
            try { if (th != null && th != Thread.CurrentThread) th.Join(500); } catch { }
            try { if (ev != null) ev.Close(); } catch { }
        }

        // Program kapanırken: döngüyü durdurur, klavyeyi verilen renkte sabit (donanım efekti) bırakır, aygıtı bırakır.
        // Böylece klavye bir nefes dibinde ya da tepki modunun karanlığında donup kalmaz.
        public void Shutdown(Color hold)
        {
            Stop();
            var l = light;
            if (l != null) { try { l.SetHardwareMode(AuraModes.Static, RgbMath.Opaque(hold), 1); } catch { } }
            Dispose();
        }

        public void Dispose()
        {
            Stop();
            var d = light as IDisposable;
            light = null;
            if (d != null) { try { d.Dispose(); } catch { } }
        }

        bool Write(IKeyboardLight l, Color c)
        {
            Interlocked.Increment(ref writes);
            try { return l.SetColor(c); } catch { return false; }
        }

        static void Awake(IKeyboardLight l)
        {
            var tuf = l as TufAcpiLight;
            if (tuf != null) { try { tuf.EnsureAwake(); } catch { } }
        }

        void Loop(ManualResetEvent ev)
        {
            try
            {
                var sw = Stopwatch.StartNew();
                long next = 0, nextAwake = 0, nextDynamic = DynamicCheckMs, nextRetry = 0;
                bool haveLast = false;   // her Start'ta ilk kare mutlaka gönderilir
                int last = 0, errors = 0;
                reconnecting = false;
                UpdateStatus();

                while (true)
                {
                    long ms = sw.ElapsedMilliseconds;
                    var l = light;

                    if (ms >= nextAwake)
                    {
                        Awake(l);
                        nextAwake = ms + AwakeMs;
                    }
                    if (ms >= nextDynamic)
                    {
                        dynamicLighting = l is AuraHidLight && StudioEnv.DynamicLightingOn();
                        nextDynamic = ms + DynamicCheckMs;
                        UpdateStatus();
                    }

                    Color c = ComputeFrame(ReactiveLight.Now());
                    Interlocked.Increment(ref framesSent);
                    int argb = c.ToArgb();

                    bool tryWrite = l != null && (!haveLast || argb != last);
                    if (reconnecting)
                    {
                        // Yeniden bağlanırken yalnızca 3 sn'de bir dene: aygıtı yeniden ara, bir kare gönder.
                        tryWrite = false;
                        if (ms >= nextRetry)
                        {
                            nextRetry = ms + RetryMs;
                            IKeyboardLight found = null;
                            try { if (detect != null) found = detect(); } catch { found = null; }
                            if (found != null && found != l)
                            {
                                var old = l as IDisposable;
                                light = found;
                                l = found;
                                ApplyWriteMode(found);
                                Awake(found);
                                nextAwake = ms + AwakeMs;
                                dynamicLighting = found is AuraHidLight && StudioEnv.DynamicLightingOn();
                                if (old != null) { try { old.Dispose(); } catch { } }
                            }
                            tryWrite = l != null;
                        }
                    }

                    if (tryWrite)
                    {
                        if (Write(l, c))
                        {
                            last = argb;
                            haveLast = true;
                            Thread.VolatileWrite(ref lastSentArgb, argb);
                            errors = 0;
                            if (reconnecting) { reconnecting = false; UpdateStatus(); }
                        }
                        else if (++errors >= ErrorLimit && !reconnecting)
                        {
                            reconnecting = true;
                            haveLast = false;
                            nextRetry = ms + RetryMs;
                            UpdateStatus();
                        }
                    }

                    // Sabit takvim; geride kalınca yetişmeye çalışmadan yeniden hizalanır (patlama yok).
                    next += FrameMs;
                    long now = sw.ElapsedMilliseconds;
                    if (next <= now) next = now + FrameMs;
                    if (ev.WaitOne((int)(next - now))) break;
                }
            }
            catch { }   // olay kapatıldıysa veya beklenmedik hata: sessizce çık
        }
    }
}
