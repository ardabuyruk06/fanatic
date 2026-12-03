using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Threading;
using System.Windows.Forms;
using Fanatic.Studio;

namespace Fanatic.UI
{
    // Işık Stüdyosu'nun çalışma zamanı. Klavyeye yazan TEK bileşen LightStudio'dur (kendi iş parçacığında, 25 kare/sn);
    // arayüz önizlemesi, mini çubuk ve tepsi yalnızca Params'ı değiştirir.
    // Girdi kaynakları yalnızca gerektiğinde açıktır: klavye kancası (tepki modu / katmanı), ekran örnekleyici, ses.
    // Changed olayı her zaman UI iş parçacığında yükselir.
    class StudioController : IDisposable
    {
        public readonly LightStudio Studio;
        public readonly ProfileStore Profiles;
        readonly Settings settings;
        readonly Control invoker;
        readonly Action<string, Color> status;
        readonly System.Windows.Forms.Timer saveTimer = new System.Windows.Forms.Timer { Interval = 800 };
        readonly string profilePath = ProfileStore.DefaultPath();
        readonly AppProfile fallbackDefault = new AppProfile();   // açık varsayılan yoksa: kullanıcının kendi ayarına dön

        StudioParams live;   // klavyede olan
        StudioParams user;   // kullanıcının seçimi; kaydedilen budur (profil uygulaması değiştirmez)
        AppProfile explicitDefault;
        volatile ScreenSampler sampler;
        volatile AudioLoopback audio;
        ProfileWatcher watcher;
        AtkEvents atk;
        MiniBar miniBar;
        bool started;
        volatile bool disposed;

        public event Action Changed;
        public Func<bool, bool> AltKeysHandler;   // MainForm: Ctrl+Alt+←/→ kaydet (true) / kaldır (false); başarıyı döner

        public string AltKeysError { get; private set; }
        public string AtkError { get; private set; }
        public bool AtkListening { get; private set; }

        public StudioController(AsusAcpi acpi, Settings settings, Control invoker, Action<string, Color> status)
        {
            this.settings = settings;
            this.invoker = invoker;
            this.status = status;
            Studio = new LightStudio(acpi, ReadInputs);
            var w = StudioPersist.ParseWrite(settings.StudioWrite);
            if (w.HasValue)
            {
                TufAcpiLight.DefaultWrite = w.Value;
                Studio.WriteMode = w.Value;
            }
            user = StudioPersist.ToParams(settings);
            live = user.Clone();
            Studio.Params = live;
            Theme.Signal = settings.StudioVibe == null ? Theme.SignalDefault : Vibes.AccentFor(settings.StudioVibe);

            Profiles = ProfileStore.Load(profilePath);
            explicitDefault = Profiles.Default;
            Profiles.Default = explicitDefault ?? fallbackDefault;
            saveTimer.Tick += delegate { saveTimer.Stop(); SaveNow(); };
        }

        public StudioParams Params { get { return live.Clone(); } }
        public bool Started { get { return started; } }
        public string VibeId { get { return settings.StudioVibe; } }
        public bool MiniBarOn { get { return settings.StudioMiniBar; } }
        public AppProfile ExplicitDefault { get { return explicitDefault; } }

        public double Bass { get { var a = audio; return a == null ? 0 : a.Bass; } }
        public double Mid { get { var a = audio; return a == null ? 0 : a.Mid; } }
        public double Treble { get { var a = audio; return a == null ? 0 : a.Treble; } }
        public string AudioError { get { var a = audio; return a == null ? null : a.Error; } }

        // Klavyenin o anki rengi: donanım çalışıyorsa son gönderilen, değilse önizleme karesi.
        public Color CurrentColor
        {
            get
            {
                if (started && Studio.Status == StudioStatus.Ok && Studio.Writes > 0) return Studio.LastSent;
                return Studio.ComputeFrame(ReactiveLight.Now());
            }
        }

        // Donanım iş parçacığı (25 fps) ve önizleme (60 fps) çağırır: yalnızca okur.
        StudioInputs ReadInputs()
        {
            var i = new StudioInputs();
            var s = sampler;
            if (s != null) i.Screen = s.Current;
            var a = audio;
            if (a != null) { i.Bass = a.Bass; i.Mid = a.Mid; i.Treble = a.Treble; }
            var st = ReactiveLight.State;
            i.Keys = st;
            i.LastPress = st.LastPress;
            i.LastRelease = st.LastRelease;
            i.KeyHeld = st.Held;
            i.TypingRate = st.TypingRate(ReactiveLight.Now());
            return i;
        }

        // Normal açılışta (ve --tray) bir kez: donanım döngüsü, girdiler, ATK olayları, profil izleyici, mini çubuk.
        // Ekran görüntüsü modunda çağrılmaz: o modda donanıma hiçbir şey yazılmaz.
        public void Start()
        {
            if (started || disposed) return;
            started = true;
            Studio.Start();
            UpdateInputs();
            WhenHandle(delegate
            {
                if (disposed) return;
                StartWatcher();
                StartAtk();
                if (settings.StudioMiniBar) ShowMiniBar(true);
                RaiseChanged();
            });
        }

        void WhenHandle(Action a)
        {
            if (invoker.IsHandleCreated) { a(); return; }
            EventHandler h = null;
            h = delegate { invoker.HandleCreated -= h; a(); };
            invoker.HandleCreated += h;
        }

        // Arka plan iş parçacığından UI'ya. Pencere tutamağı yoksa ya da kapanıyorsa olay düşer.
        void Post(Action a)
        {
            try
            {
                if (!disposed && invoker.IsHandleCreated && !invoker.IsDisposed) invoker.BeginInvoke(a);
            }
            catch (InvalidOperationException) { }
        }

        void RaiseChanged()
        {
            var h = Changed;
            if (h != null) h();
        }

        // Kullanıcı değişikliği: klavyeye hemen gider, profil izleyicisi elle değişikliğe saygı duyar, ayar 800 ms sonra kaydedilir.
        public void Set(StudioParams p)
        {
            Apply(p, true);
        }

        void Apply(StudioParams p, bool byUser)
        {
            if (disposed || p == null) return;
            live = p.Clone();
            Studio.Params = live;
            if (byUser)
            {
                user = live.Clone();
                if (watcher != null) watcher.ManualOverride();
                RequestSave();
            }
            UpdateInputs();
            RaiseChanged();
        }

        // Klavye kancası, ekran ve ses yalnızca seçili mod gerektirdiğinde açık; mod değişince kapanır.
        void UpdateInputs()
        {
            if (!started || disposed) return;
            bool hook, screen, aud;
            StudioLifecycle.Needs(live, out hook, out screen, out aud);
            if (hook) KeyHook.Start(); else KeyHook.Stop();

            if (screen && sampler == null)
            {
                var s = new ScreenSampler();
                s.Start();
                sampler = s;
            }
            else if (!screen && sampler != null)
            {
                var s = sampler;
                sampler = null;
                s.Dispose();
            }

            if (aud && audio == null)
            {
                var a = new AudioLoopback();
                a.Gain = live.AudioGain;
                a.Start();
                audio = a;
            }
            else if (!aud && audio != null)
            {
                var a = audio;
                audio = null;
                a.Dispose();
            }
            var cur = audio;
            if (cur != null) cur.Gain = live.AudioGain;
        }

        // dir > 0 sonraki, aksi halde önceki mod. osdCaption verilirse ekranda kısa bildirim gösterilir.
        public void Step(int dir, string osdCaption)
        {
            var p = Params;
            var m = dir > 0 ? StudioModes.Next(p.ModeId) : StudioNav.Prev(p.ModeId);
            p.ModeId = m.Id;
            Set(p);
            if (osdCaption != null) Osd.ShowMessage(L.T(m.Name), osdCaption);
            status(L.F("Işık: {0}.", L.T(m.Name)), Theme.Good);
        }

        public void SetBrightness(double b)
        {
            var p = Params;
            p.Brightness = double.IsNaN(b) ? 1 : Math.Max(0, Math.Min(1, b));
            Set(p);
        }

        // Atmosfer: seçili olana yeniden basınca vurgu varsayılana döner (ışık ayarı olduğu gibi kalır).
        public void ToggleVibe(Vibe v)
        {
            if (settings.StudioVibe == v.Id)
            {
                settings.StudioVibe = null;
                Theme.Signal = Theme.SignalDefault;
                RequestSave();
                RaiseChanged();
            }
            else
            {
                settings.StudioVibe = v.Id;
                Theme.Signal = v.Accent;
                Set(v.ApplyTo(live));
                status(L.F("Atmosfer: {0}.", L.T(v.Name)), Theme.Good);
            }
            invoker.Invalidate(true);
            if (miniBar != null) miniBar.Invalidate();
        }

        public TufWrite WriteMode { get { return Studio.WriteMode; } }

        public void SetWriteMode(TufWrite w)
        {
            TufAcpiLight.DefaultWrite = w;
            Studio.WriteMode = w;
            settings.StudioWrite = StudioPersist.WriteName(w);
            RequestSave();
            RaiseChanged();
        }

        public void SetAltKeys(bool on)
        {
            bool ok = AltKeysHandler == null || AltKeysHandler(on);
            settings.StudioAltKeys = on && ok;
            AltKeysError = ok ? null : L.T("Ctrl+Alt+← / → başka bir program tarafından kullanılıyor (ör. ekran döndürme).");
            RequestSave();
            RaiseChanged();
        }

        // MainForm açılışta kaydı denediğinde sonucu bildirir.
        public void ReportAltKeys(bool ok)
        {
            AltKeysError = ok ? null : L.T("Ctrl+Alt+← / → başka bir program tarafından kullanılıyor (ör. ekran döndürme).");
            RaiseChanged();
        }

        public void SetBorderGlow(bool on)
        {
            settings.StudioBorderGlow = on;
            RequestSave();
            RaiseChanged();
        }

        // --- mini çubuk ---
        public void SetMiniBar(bool on)
        {
            settings.StudioMiniBar = on;
            RequestSave();
            if (started) ShowMiniBar(on);
            RaiseChanged();
        }

        void ShowMiniBar(bool on)
        {
            if (on)
            {
                if (miniBar == null || miniBar.IsDisposed) miniBar = new MiniBar(this, settings);
                miniBar.Start();
            }
            else if (miniBar != null)
            {
                var b = miniBar;
                miniBar = null;
                b.Close();
                b.Dispose();
            }
        }

        // --- uygulama profilleri ---
        void StartWatcher()
        {
            string own = "";
            try { using (var p = Process.GetCurrentProcess()) own = p.ProcessName; } catch (Exception) { }
            watcher = new ProfileWatcher(Profiles, new Func<string>(delegate { return ProfileOps.OwnFilter(GameDetector.ForegroundProcessName(), own); }));
            // Arka plan iş parçacığında yükselir: yalnızca UI'ya aktar (burada Stop çağrılmaz).
            watcher.Apply += delegate (AppProfile prof) { Post(delegate { ApplyProfile(prof); }); };
            if (settings.StudioAutoProfiles) watcher.Start();
        }

        void ApplyProfile(AppProfile prof)
        {
            if (disposed || prof == null || !settings.StudioAutoProfiles) return;
            if (ReferenceEquals(prof, fallbackDefault)) Apply(user, false);
            else Apply(ProfileOps.Apply(live, prof), false);
        }

        public void SetAutoProfiles(bool on)
        {
            settings.StudioAutoProfiles = on;
            RequestSave();
            if (watcher != null)
            {
                if (on) watcher.Start();
                else
                {
                    watcher.Stop();
                    Apply(user, false);   // profil etkinse kullanıcının kendi ayarına dön
                }
            }
            RaiseChanged();
        }

        // İzleyici listeyi kendi iş parçacığında okur: liste yerinde değiştirilmez, yenisi atanır.
        public void AddProfile(string exe)
        {
            Profiles.Profiles = ProfileOps.Upsert(Profiles.Profiles, ProfileOps.FromParams(exe, live));
            SaveProfiles();
            RaiseChanged();
        }

        public void RemoveProfile(string exe)
        {
            Profiles.Profiles = ProfileOps.Remove(Profiles.Profiles, exe);
            SaveProfiles();
            RaiseChanged();
        }

        public void SetDefaultProfile()
        {
            explicitDefault = ProfileOps.FromParams("", live);
            Profiles.Default = explicitDefault;
            SaveProfiles();
            RaiseChanged();
        }

        void SaveProfiles()
        {
            try { new ProfileStore { Profiles = Profiles.Profiles, Default = explicitDefault }.Save(profilePath); }
            catch (Exception) { status(L.T("Profiller kaydedilemedi."), Theme.Bad); }
        }

        // --- ASUS Fn olayları ---
        void StartAtk()
        {
            var a = new AtkEvents();
            atk = a;
            // WMI iş parçacığında yükselir: yalnızca UI'ya aktar.
            a.AuraNext += delegate { Post(delegate { FnStep(1); }); };
            a.AuraPrev += delegate { Post(delegate { FnStep(-1); }); };
            ThreadPool.QueueUserWorkItem(delegate
            {
                bool ok = a.Start();
                if (disposed) { a.Dispose(); return; }
                string error = ok ? null : (a.Error ?? L.T("ASUS olay servisi bulunamadı (AsusAtkWmiEvent)."));
                Post(delegate
                {
                    AtkListening = ok;
                    AtkError = error;
                    RaiseChanged();
                });
            });
        }

        void FnStep(int dir)
        {
            if (disposed) return;
            Step(dir, dir > 0 ? L.T("Işık modu · Fn + →") : L.T("Işık modu · önceki"));
            // Aygıt yazılımı da Fn + → ile rengi değiştirmiş olabilir: ilk kare mutlaka yeniden gönderilsin.
            if (started) Studio.Start();
        }

        // --- kayıt ---
        void RequestSave()
        {
            saveTimer.Stop();
            saveTimer.Start();
        }

        void SaveNow()
        {
            StudioPersist.Store(settings, user);
            try { settings.Save(Settings.DefaultPath()); } catch (Exception) { }
        }

        public void Dispose()
        {
            if (disposed) return;
            disposed = true;
            if (saveTimer.Enabled) { saveTimer.Stop(); SaveNow(); }
            saveTimer.Dispose();
            if (watcher != null) watcher.Dispose();
            if (atk != null) atk.Dispose();
            ShowMiniBar(false);
            KeyHook.Stop();
            var s = sampler; sampler = null;
            if (s != null) s.Dispose();
            var a = audio; audio = null;
            if (a != null) a.Dispose();
            // Donanım yalnızca çalıştıysa son kez yazılır (ekran görüntüsü modunda klavyeye dokunulmaz).
            if (started) Studio.Shutdown(RgbMath.Scale(user.Primary, user.Brightness));
            else Studio.Dispose();
        }
    }
}
