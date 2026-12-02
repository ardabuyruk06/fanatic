using System.Collections.Generic;

namespace Fanatic
{
    // Arayüz dili. Türkçe metinler kodda anahtar olarak kalır; İngilizce karşılıkları aşağıdaki sözlükte.
    // Lang == "en" ise T() İngilizcesini, "tr" ise Türkçeyi aynen döndürür. Sözlükte olmayan anahtar Türkçe kalır
    // (LangTests tüm L.T/L.F değişmezlerinin sözlükte olduğunu denetler).
    public static class L
    {
        public static string Lang = "en";

        public static string T(string turkish)
        {
            if (turkish == null || Lang == "tr") return turkish;
            string en;
            return En.TryGetValue(turkish, out en) ? en : turkish;
        }

        public static string F(string turkishFormat, params object[] args)
        {
            return string.Format(T(turkishFormat), args);
        }

        internal static bool Has(string turkish)
        {
            return turkish != null && En.ContainsKey(turkish);
        }

        static readonly Dictionary<string, string> En = Build();

        static Dictionary<string, string> Build()
        {
            var d = new Dictionary<string, string>();
            System.Action<string, string> a = delegate (string tr, string en) { d[tr] = en; };

            // Program
            a("Beklenmeyen bir hata oluştu:\r\n\r\n{0}", "An unexpected error occurred:\r\n\r\n{0}");

            // Ana pencere, menü, tepsi
            a("Fan", "Fan");
            a("Güncellemeler", "Updates");
            a("Işık", "Lighting");
            a("Sistem", "System");
            a("Performans modu, fan eğrisi, canlı devir ve sıcaklık", "Performance mode, fan curve, live RPM and temperature");
            a("Performans modu, canlı devir ve sıcaklık", "Performance mode, live RPM and temperature");
            a("{0} klavye efekti · bu laptopta ışık bulunamadı", "{0} keyboard effects · no keyboard light found");
            a("{0} klavye efekti · {1}", "{0} keyboard effects · {1}");
            a("Ekran, batarya, fan testi ve başlangıç", "Display, battery, fan test and startup");
            a("hazır · özel fan eğrisi destekleniyor", "ready · custom fan curves supported");
            a("hazır · bu modelde fanı performans modu yönetir", "ready · on this model the performance mode controls the fans");
            a("ASUS donanım sürücüsü bulunamadı · fan kontrolü kapalı", "ASUS hardware driver not found · fan control is off");
            a(" ve ", " and ");
            a("{0} çalışıyor. Fanatic ile aynı anda kullanmayın; fan modunu ve ayarları değiştirebilir.", "Running: {0}. Don't use it alongside Fanatic; it can change the fan mode and settings.");
            a("Kapat ✕", "Close ✕");
            a("G-Helper", "G-Helper");               // SystemInfo.ConflictTable adları, ekranda L.T ile
            a("Armoury Crate", "Armoury Crate");
            a("Armoury Crate servisi", "Armoury Crate service");
            a("ASUS'un resmi sunucusundan · {0} · BIOS {1}", "From the official ASUS server · {0} · BIOS {1}");
            a("model okunamadı", "model unknown");
            a("Fanatic artık Windows açılınca tepside başlayacak · Sistem sekmesinden kapatabilirsiniz", "Fanatic will now start in the tray with Windows · you can turn this off in the System tab");
            a("{0} yeni güncelleme: {1} ve diğerleri", "{0} new updates: {1} and more");
            a("yeni güncelleme · {0}", "new update · {0}");
            a("Fanatic · yeni güncelleme", "Fanatic · new update");
            a("{0}\nGörmek ve indirmek için tıklayın.", "{0}\nClick to view and download.");
            a("CANLI", "LIVE");
            a("Fanatic'i aç", "Open Fanatic");
            a("Çıkış", "Exit");

            // Fan sekmesi
            a("Sessiz", "Silent");
            a("Dengeli", "Balanced");
            a("Turbo", "Turbo");
            a("Düşük ses", "Low noise");
            a("Günlük kullanım", "Everyday use");
            a("Oyun · en yüksek soğutma", "Gaming · maximum cooling");
            a("Fan devri · son 2 dakika", "Fan speed · last 2 minutes");
            a("Sıcaklık · son 2 dakika", "Temperature · last 2 minutes");
            a("PERFORMANS MODU", "PERFORMANCE MODE");
            a("CPU fan eğrisi", "CPU fan curve");
            a("GPU fan eğrisi", "GPU fan curve");
            a("Uygula", "Apply");
            a("BIOS varsayılanı", "BIOS default");
            a("Tam hız", "Full speed");
            a("Tam hız eğrisi hazır. Göndermek için Uygula'ya basın.", "Full-speed curve ready. Press Apply to send it.");
            a("Bu laptopun BIOS'u özel fan eğrisine izin vermiyor", "This laptop's BIOS does not allow custom fan curves");
            a("ASUS donanım sürücüsü (ATKACPI) bulunamadı", "ASUS hardware driver (ATKACPI) not found");
            a("BIOS fan eğrisi komutunu reddediyor; G-Helper'daki eğri ayarları da bu yüzden hiç uygulanmıyordu. Fan hızını BIOS, seçtiğiniz performans moduna göre kendisi belirler.",
              "The BIOS rejects the fan curve command, which is also why G-Helper's curve settings never took effect. The BIOS sets the fan speed itself, based on the performance mode you choose.");
            a("•  Oyunda en yüksek soğutma için Turbo modunu seçin (Fn+F5 ile de değişir).", "•  For maximum cooling in games, choose Turbo (Fn+F5 also switches modes).");
            a("•  Yukarıdaki grafik oyun sırasında fanın gerçekte kaç devre çıktığını gösterir; kutucuklardaki \"zirve\" en yüksek değeri tutar.",
              "•  The chart above shows the real fan RPM while you play; \"peak\" on the gauges keeps the highest value.");
            a("•  Sert ve düz bir yüzey, temiz hava girişleri ve soğutucu altlık, hiçbir yazılımın yapamadığı kadar fark yaratır.",
              "•  A hard, flat surface, clean air intakes and a cooling pad help more than any software can.");
            a("Fanatic yalnızca ASUS laptoplarda çalışır. ASUS System Control Interface sürücüsünün kurulu olduğundan emin olun. Güncellemeler sekmesi yine de kullanılabilir.",
              "Fanatic works only on ASUS laptops. Make sure the ASUS System Control Interface driver is installed. The Updates tab still works.");
            a("BIOS {0} modunu kabul etmedi.", "The BIOS rejected {0} mode.");
            a("{0} modu uygulandı.", "{0} mode applied.");
            a(" Kendi eğrinizi geri yüklemek için Uygula'ya basın.", " Press Apply to restore your own curve.");
            a("Fan eğrileri uygulandı.", "Fan curves applied.");
            a("BIOS eğrilerden en az birini kabul etmedi.", "The BIOS rejected at least one of the curves.");
            a("BIOS varsayılan eğrisi okunamadı.", "Could not read the BIOS default curve.");
            a("BIOS varsayılanı yüklendi. Göndermek için Uygula'ya basın.", "BIOS default loaded. Press Apply to send it.");
            a("Ayarlar kaydedilemedi: {0}", "Could not save settings: {0}");
            a("Veri bekleniyor…", "Waiting for data…");
            a("zirve", "peak");

            // Işık sekmesi
            a("Ana renk", "Primary color");
            a("İkinci renk", "Second color");
            a("Yavaş", "Slow");
            a("Normal", "Normal");
            a("Hızlı", "Fast");
            a("RENKLER", "COLORS");
            a("HIZ", "SPEED");
            a("PARLAKLIK", "BRIGHTNESS");
            a("Kapalı", "Off");
            a("Açık", "On");
            a("Düşük", "Low");
            a("Orta", "Medium");
            a("Yüksek", "High");
            a("BIOS parlaklık ayarını kabul etmedi.", "The BIOS rejected the brightness setting.");
            a("Klavye parlaklığı: {0}.", "Keyboard brightness: {0}.");
            a("Bu laptopta desteklenen bir klavye ışığı bulunamadı.", "No supported keyboard light found on this laptop.");
            a("{0} · bu modelde test edildi", "{0} · tested on this model");
            a("{0} · bu yol henüz gerçek cihazda test edilmedi", "{0} · not yet tested on real hardware");
            a("Işık: {0}.", "Lighting: {0}.");
            a("{0}  ·  klavyenin kendi efekti", "{0}  ·  built-in keyboard effect");
            a("{0}  ·  Fanatic efekti", "{0}  ·  Fanatic effect");
            a("Ana  #{0}", "Primary  #{0}");
            a("İkinci  #{0}", "Second  #{0}");

            // Efekt grupları ve adları (KeyboardRgb.cs; ekranda L.T(effect.Name) ile gösterilir)
            a("Donanım", "Hardware");
            a("Ritim", "Rhythm");
            a("Doğa", "Nature");
            a("Tema", "Themes");
            a("Sabit", "Static");
            a("Nefes", "Breathe");
            a("Renk döngüsü", "Color cycle");
            a("Gökkuşağı", "Rainbow");
            a("Flaş", "Strobe");
            a("Yumuşak nefes", "Soft breathe");
            a("Gökkuşağı akışı", "Rainbow flow");
            a("Kalp atışı", "Heartbeat");
            a("İki renk geçişi", "Two-color fade");
            a("Polis", "Police");
            a("Neon", "Neon");
            a("Ateş", "Fire");
            a("Mum", "Candle");
            a("Lav", "Lava");
            a("Okyanus", "Ocean");
            a("Buz", "Ice");
            a("Orman", "Forest");
            a("Aurora", "Aurora");
            a("Gün batımı", "Sunset");
            a("Şimşek", "Lightning");
            a("Synthwave", "Synthwave");
            a("Matrix", "Matrix");
            a("Pastel", "Pastel");
            a("Yıldız tozu", "Stardust");
            a("Sıcaklık haritası", "Heat map");
            a("Gece lambası", "Night light");

            // Sistem sekmesi
            a("Testi başlat", "Start test");
            a("Laptop bilgisi", "Laptop info");
            a("Algılanan model:  {0}", "Detected model:  {0}");
            a("okunamadı", "unknown");
            a("Kullanılan model:  {0}  (otomatik)", "Model in use:  {0}  (automatic)");
            a("Kullanılan model:  {0}  (elle girildi)", "Model in use:  {0}  (manual)");
            a("yok", "none");
            a("İşlemci:  {0}", "CPU:  {0}");
            a("Ekran kartı:  {0}", "GPU:  {0}");
            a("Bellek:  {0}", "Memory:  {0}");
            a("MODELİ ELLE GİR", "SET MODEL MANUALLY");
            a("Yanlışsa doğrusunu yazın; güncellemeler bununla aranır.", "If it's wrong, enter the correct one.\nUpdates are looked up with this model.");
            a("Kaydet", "Save");
            a("Otomatik", "Auto");
            a("Geçersiz model. Yalnızca harf ve rakam, 2–20 karakter (ör. FX506HC).", "Invalid model. Use 2–20 letters and digits only (e.g. FX506HC).");
            a("Model: {0}. Güncellemeler sekmesi bu modelle yenilenecek.", "Model: {0}. The Updates tab will reload for this model.");
            a("Ekran yenileme hızı", "Display refresh rate");
            a("Oyunda yüksek hız akıcılık verir; pilde düşük hız pil süresini uzatır.", "A high rate makes games smoother. A low rate saves battery.");
            a("Ekran overdrive açıldı.", "Display overdrive on.");
            a("Ekran overdrive kapatıldı.", "Display overdrive off.");
            a("BIOS overdrive ayarını kabul etmedi.", "The BIOS rejected the overdrive setting.");
            a("Bu ekran overdrive desteklemiyor.", "This display does not support overdrive.");
            a("Overdrive hızlı hareketlerdeki gölgelenmeyi azaltır.", "Overdrive reduces ghosting in fast motion.");
            a("Ekran modları okunamadı.", "Could not read display modes.");
            a("Şu an: {0} Hz", "Current: {0} Hz");
            a("Ekran {0} Hz'e ayarlandı.", "Display set to {0} Hz.");
            a("Overdrive: {0}", "Overdrive: {0}");
            a("Batarya şarj sınırı", "Battery charge limit");
            a("Laptop çoğunlukla prizdeyse %80 sınırı batarya ömrünü uzatır. Yolda tam şarj için %100 seçin.",
              "If the laptop is mostly plugged in, an 80% limit extends battery life. Pick 100% before a trip.");
            a("Bu modelin BIOS'u şarj sınırını desteklemiyor.", "This model's BIOS does not support a charge limit.");
            a("%{0}", "{0}%");
            a("BIOS şarj sınırını kabul etmedi.", "The BIOS rejected the charge limit.");
            a("Şarj sınırı %{0} olarak ayarlandı.", "Charge limit set to {0}%.");
            a("Şu an: {0}", "Now: {0}");
            a("%{0} dolu", "{0}% charged");
            a("   ·   Sınır: %{0}", "   ·   Limit: {0}%");
            a("Bazı modeller sınırı yeniden başlatınca sıfırlar. \"Windows ile başlat\" açıksa Fanatic her açılışta yeniden uygular.",
              "Some models reset the limit on restart. If \"Start with Windows\" is on, Fanatic applies it again at every startup.");
            a("Klavye ışığı", "Keyboard light");
            a("Klavye arka ışığının parlaklığı.", "Keyboard backlight brightness.");
            a("Bu model klavye ışığı kontrolünü desteklemiyor.", "This model does not support keyboard light control.");
            a("BIOS klavye ışığı ayarını kabul etmedi.", "The BIOS rejected the keyboard light setting.");
            a("Klavye ışığı: {0}.", "Keyboard light: {0}.");
            a("Fan testi", "Fan test");
            a("{0} saniye boyunca iki fanın devrini okur ve dönüp dönmediklerini söyler. Fan ayarlarını değiştirmez.",
              "Reads both fan speeds for {0} seconds and tells you whether they spin. Fan settings stay as they are.");
            a("ASUS donanım sürücüsü yok; test yapılamaz.", "No ASUS hardware driver, so the test can't run.");
            a("Ölçülüyor… {0} sn   ·   CPU {1}   ·   GPU {2}", "Measuring… {0} s   ·   CPU {1}   ·   GPU {2}");
            a("CPU fanı", "CPU fan");
            a("GPU fanı", "GPU fan");
            a("Fan testi: en az bir fan dönmüyor ya da okunamadı.", "Fan test: at least one fan is not spinning or could not be read.");
            a("Fan testi: iki fan da çalışıyor.", "Fan test: both fans are working.");
            a("   ·   en düşük {0}, en yüksek {1} RPM", "   ·   min {0}, max {1} RPM");
            a("MyASUS ve başlangıç", "MyASUS and startup");
            a("MyASUS kurulu. Garanti, donanım tanılama ve ASUS hesabınız için açabilirsiniz.", "MyASUS is installed. Open it for warranty, hardware diagnostics and your ASUS account.");
            a("MyASUS kurulu değil. Garanti sorgusu ve donanım tanılama için Microsoft Store'dan kurabilirsiniz.", "MyASUS is not installed. Get it from the Microsoft Store for warranty checks and hardware diagnostics.");
            a("MyASUS'u aç", "Open MyASUS");
            a("MyASUS'u kur", "Install MyASUS");
            a("ASUS destek merkezi", "ASUS support center");
            a("MyASUS açılıyor.", "Opening MyASUS.");
            a("Microsoft Store'da MyASUS sayfası açıldı.", "Opened the MyASUS page in the Microsoft Store.");
            a("ASUS destek merkezi tarayıcıda açıldı.", "Opened the ASUS support center in your browser.");
            a("Fanatic Windows açılınca sistem tepsisinde başlayacak.", "Fanatic will start in the system tray when Windows starts.");
            a("Windows ile başlatma kapatıldı.", "Start with Windows is off.");
            a("Windows ile başlat: {0}", "Start with Windows: {0}");
            a("Açılamadı: {0}", "Could not open: {0}");

            // Güncellemeler sekmesi
            a("BIOS'u indir", "Download BIOS");
            a("Yenile", "Refresh");
            a("İndir…", "Download…");
            a("Kurulu sürüm: {0}", "Installed version: {0}");
            a("Model: {0}", "Model: {0}");
            a("Başlık", "Title");
            a("Sürüm", "Version");
            a("Tarih", "Date");
            a("Boyut", "Size");
            a("Laptop modeli okunamadı; ASUS'tan liste alınamıyor.", "Laptop model unknown, so the list can't be fetched from ASUS.");
            a("ASUS'tan {0} için güncellemeler alınıyor…", "Getting updates for {0} from ASUS…");
            a("Güncellemeler alınamadı. İnternet bağlantınızı kontrol edip Yenile'ye basın.", "Could not get updates. Check your internet connection and press Refresh.");
            a("{0} · {1} sürücü, {2} BIOS dosyası · {3} itibarıyla", "{0} · {1} drivers, {2} BIOS files · as of {3}");
            a("Güncelleme listesi ASUS'tan alındı.", "Update list received from ASUS.");
            a("BIOS bilgisi alınamadı", "Could not get BIOS info");
            a("ASUS bu model için BIOS listesi döndürmedi.", "ASUS returned no BIOS list for this model.");
            a("Kurulu BIOS sürümü okunamadı", "Could not read the installed BIOS version");
            a("En yeni: {0} ({1}). BIOS ekranından elle karşılaştırın.", "Latest: {0} ({1}). Compare it with the version in BIOS setup.");
            a("✓  BIOS güncel", "✓  BIOS is up to date");
            a("BIOS güncellemesi var", "BIOS update available");
            a("Kurulu: {0}   ·   En yeni: {1} ({2}, {3})", "Installed: {0}   ·   Latest: {1} ({2}, {3})");
            a("Bu dosyanın bağlantısı ASUS'un güvenli sunucusuna ait değil; indirilemez.", "This file's link is not on a trusted ASUS server, so it can't be downloaded.");

            // Yeni güncelleme paneli (UpdateAlertPanel.cs)
            a("ASUS'tan yeni sürümler geldi.", "New versions are available from ASUS.");
            a("Tümünü gördüm", "Mark all as seen");
            a("1 yeni güncelleme", "1 new update");
            a("{0} yeni güncelleme", "{0} new updates");
            a("Gizle", "Hide");
            a("İşlemci {0} sn'dir {1} °C üstünde. Turbo moda geçmek ve laptopu düz, sert bir yüzeye koymak yardımcı olur.", "The CPU has been above {1} °C for {0} s. Turbo mode and a hard, flat surface help.");
            a("Ekran kartı {0} sn'dir {1} °C üstünde. Turbo moda geçmek ve laptopu düz, sert bir yüzeye koymak yardımcı olur.", "The GPU has been above {1} °C for {0} s. Turbo mode and a hard, flat surface help.");
            a("PİLDE GPU ECO", "GPU ECO ON BATTERY");
            a("EKRAN KARTI", "GPU");
            a("Eco modu ekran kartını kapatır ve pili uzatır. Açık oyunlar ve ekran kartını kullanan uygulamalar kapanabilir. Devam edilsin mi?", "Eco mode turns off the GPU and extends battery life. Open games and apps that use the GPU may close. Continue?");
            a("GPU Eco açıldı: ekran kartı kapalı.", "GPU Eco on: the GPU is off.");
            a("GPU Eco kapatıldı: ekran kartı açık.", "GPU Eco off: the GPU is on.");
            a("BIOS GPU Eco ayarını kabul etmedi.", "The BIOS did not accept the GPU Eco setting.");
            a("Oyun algılama: Açık", "Game detection: On");
            a("Oyun algılama: Kapalı", "Game detection: Off");
            a("GPU Eco desteklenmiyor", "GPU Eco not supported");
            a("GPU Eco: Açık", "GPU Eco: On");
            a("GPU Eco: Kapalı", "GPU Eco: Off");
            a("Kısayol: Ctrl+Alt+F performans modunu değiştirir.", "Shortcut: Ctrl+Alt+F changes the performance mode.");
            a("Ctrl+Alt+F kısayolu başka bir program tarafından kullanılıyor.", "Another program is using the Ctrl+Alt+F shortcut.");
            a("Performans modu · Ctrl+Alt+F", "Performance mode · Ctrl+Alt+F");
            a("Oyun algılandı: {0} · Turbo", "Game detected: {0} · Turbo");
            a("Oyun kapandı, önceki ayarlara dönüldü.", "Game closed, previous settings restored.");
            a("Güç", "Power");
            a("Prizde ve pilde ayrı performans; pilde kasmaya karşı", "Separate settings on AC and battery, against stutter on battery");
            a("Şimdi uygula", "Apply now");
            a("Prizdeyken", "Plugged in");
            a("Pildeyken", "On battery");
            a("PERFORMANS MODU", "PERFORMANCE MODE");
            a("İŞLEMCİ TURBOSU", "CPU BOOST");
            a("İŞLEMCİ ÜST SINIRI", "CPU LIMIT");
            a("EKRAN", "DISPLAY");
            a("Agresif", "Aggressive");
            a("Dokunma", "Don't change");
            a("En yüksek", "Highest");
            a("Pilde oyun", "Battery gaming");
            a("Tasarruf", "Saver");
            a("HAZIR AYAR", "PRESET");
            a("Pilde kasma neden olur?", "Why does it stutter on battery?");
            a("•  Batarya prizin verdiği gücü veremez; ekran kartı ve işlemci pilde daha düşük güçte çalışır. Ağır oyunlar için prize takın.", "•  A battery can't supply as much power as the charger, so the GPU and CPU run at lower power on battery. Plug in for heavy games.");
            a("•  NVIDIA uygulamasındaki \"Battery Boost\" pilde FPS'i 30'a sabitler. Oyunda kasma varsa NVIDIA uygulamasından kapatın.", "•  \"Battery Boost\" in the NVIDIA app caps games at 30 FPS on battery. If games stutter, turn it off in the NVIDIA app.");
            a("•  \"Pilde oyun\" ayarı Turbo modunu ve işlemci turbosunu açık tutar; \"Tasarruf\" pili uzatır.", "•  \"Battery gaming\" keeps Turbo mode and CPU boost on; \"Saver\" makes the battery last longer.");
            a("Şu an: prizde", "Now: plugged in");
            a("Şu an: pilde", "Now: on battery");
            a("Otomatik geçiş: Açık", "Auto switch: On");
            a("Otomatik geçiş: Kapalı", "Auto switch: Off");
            a("Prizde profili uygulandı.", "Plugged-in profile applied.");
            a("Pilde profili uygulandı.", "Battery profile applied.");
            a("Uygulanamadı: {0}", "Could not apply: {0}");
            a("performans modu", "performance mode");
            a("işlemci ayarı", "CPU setting");
            a("ekran yenileme hızı", "refresh rate");
            a("ASUS'tan yeni sürümler geldi.", "New versions from ASUS.");
            a("Tümünü gördüm", "Mark all as seen");
            a("1 yeni güncelleme", "1 new update");
            a("{0} yeni güncelleme", "{0} new updates");
            a("yeni güncelleme yok", "no new updates");
            a("Tepki", "Reactive");
            a("Tuşa basınca parla", "Key press flash");
            a("Tek tuş", "Single key");
            a("Satır", "Row");
            a("Yazma ısısı", "Typing heat");
            a("{0}  ·  tuşa basınca", "{0}  ·  reacts to key presses");
            a("Bu klavye tek bölgeli: tuşa basınca bütün klavye parlar. Önizleme tek tuşu ya da satırı gösterir. Basılan tuş kaydedilmez.", "This keyboard has one lighting zone, so a key press lights the whole keyboard. The preview shows the single key or row. Keys you press are not recorded.");

            // İndirme penceresi
            a("İndir", "Download");
            a("Vazgeç", "Cancel");
            a("İndirme izni", "Confirm download");
            a("Sürüm        {0}   ·   {1}", "Version      {0}   ·   {1}");
            a("Boyut        {0}", "Size         {0}");
            a("Kaynak       {0}", "Source       {0}");
            a("Hedef        {0}", "Save to      {0}");
            a("Doğrulama    {0}", "Check        {0}");
            a("SHA-256 ile doğrulanacak", "Will be verified with SHA-256");
            a("Özet yok — BIOS doğrulanamadan indirilmez", "No hash — an unverified BIOS is not downloaded");
            a("ASUS özet vermedi; DOĞRULANMADAN indirilecek", "ASUS gave no hash; will download UNVERIFIED");
            a("Dosya bilgisayarınızda çalıştırılmaz. İndirme sonrası klasörde gösterilir.", "The file is not run. After the download, it is shown in its folder.");
            a("Bu bağlantı ya da dosya türü güvenli değil; indirilemez.", "This link or file type is not safe, so it can't be downloaded.");
            a("ASUS bu BIOS için SHA-256 özeti vermedi; doğrulanamayan BIOS indirilmez.", "ASUS gave no SHA-256 hash for this BIOS. An unverified BIOS is not downloaded.");
            a("Yine de indir", "Download anyway");
            a("Bu dosya doğrulanamayacak. Yalnızca güveniyorsanız indirin.", "This file can't be verified. Download it only if you trust it.");
            a("İptal", "Cancel");
            a("Kapat", "Close");
            a("Tekrar dene", "Try again");
            a("İndirildi ve SHA-256 doğrulandı.", "Downloaded and verified with SHA-256.");
            a("İndirildi (ASUS özet vermediği için doğrulanamadı).", "Downloaded, not verified (ASUS gave no hash).");
            a("Klasörde göster", "Show in folder");

            // SafeDownload hataları
            a("Bu bağlantı ASUS'un indirme sunucusuna ait değil; indirilmedi.", "This link is not on an ASUS download server. Not downloaded.");
            a("Bu dosya türü ({0}) güvenlik nedeniyle indirilmez.", "This file type ({0}) is blocked for security.");
            a("ASUS bu BIOS için geçerli bir SHA-256 özeti vermedi; doğrulanamayan BIOS indirilmez.", "ASUS gave no valid SHA-256 hash for this BIOS. An unverified BIOS is not downloaded.");
            a("Diskte yeterli boş alan yok.", "Not enough free disk space.");
            a("Geçersiz yönlendirme; durduruldu.", "Invalid redirect. Stopped.");
            a("İndirme ASUS dışı bir adrese ({0}) yönlendirildi; durduruldu.", "The download was redirected to a non-ASUS address ({0}). Stopped.");
            a("Sunucu {0} döndürdü.", "The server returned {0}.");
            a("Dosya ASUS'un bildirdiğinden büyük; indirilmedi.", "The file is larger than ASUS reported. Not downloaded.");
            a("İndirme iptal edildi.", "Download canceled.");
            a("Dosya ASUS'un bildirdiğinden büyük; durduruldu.", "The file is larger than ASUS reported. Stopped.");
            a("İndirme yarım kaldı; dosya silindi.", "The download did not finish. The file was deleted.");
            a("Dosyanın SHA-256 özeti ASUS'un bildirdiğiyle eşleşmedi; dosya silindi.", "The file's SHA-256 hash does not match the one from ASUS. The file was deleted.");
            a("İndirilemedi: {0}", "Download failed: {0}");

            // AsusUpdates hataları
            a("ASUS sunucusu {0} döndürdü.", "The ASUS server returned {0}.");
            a("ASUS yanıtı beklenenden büyük; okunmadı.", "The ASUS response is larger than expected. Not read.");
            a("ASUS sunucusu çok yavaş yanıt verdi.", "The ASUS server responded too slowly.");
            a("ASUS sunucusuna ulaşılamadı: {0}", "Could not reach the ASUS server: {0}");
            a("ASUS yanıtı okunamadı: {0}", "Could not read the ASUS response: {0}");

            // AutoStart, Display, FanTest
            a("Başlangıç ayarı değiştirilemedi: {0}", "Could not change the startup setting: {0}");
            a("Ekran ayarları okunamadı.", "Could not read display settings.");
            a("Ekran {0} Hz'i desteklemiyor.", "The display does not support {0} Hz.");
            a("Değişiklik yeniden başlatmadan sonra geçerli olacak.", "The change takes effect after a restart.");
            a("Yenileme hızı değiştirilemedi (kod {0}).", "Could not change the refresh rate (code {0}).");
            a("Çalışıyor", "Working");
            a("Dönmüyor (0 RPM)", "Not spinning (0 RPM)");
            a("Okunamadı", "No reading");

            // Işık stüdyosu mod adları (Studio/StudioModes.cs). "Sabit", "Nefes", "Kalp atışı" yukarıda (efekt adları).
            a("Spektrum döngüsü", "Spectrum cycle");
            a("Akan gökkuşağı", "Flowing rainbow");
            a("Sinüs dalgası", "Sine wave");
            a("Girdap", "Vortex");
            a("Açılan çiçek", "Bloom");
            a("Tuşa tepki", "Key reaction");
            a("Yazma izi", "Typing trail");
            a("Yankı", "Ripple");
            a("Lazer", "Laser");
            a("Kontrast", "Contrast");
            a("Kayan yazı", "Marquee");
            a("Meteor", "Meteor");
            a("Kar tanesi", "Snowflake");
            a("Akış", "Stream");
            a("Oyun odağı", "Gaming focus");
            a("Ekran rengi", "Screen color");
            a("Ses", "Audio");

            // Işık Stüdyosu girdileri (ses, ASUS olayları)
            a("Ses aygıtı açılamadı.", "Could not open the audio device.");
            a("ASUS olay servisi bulunamadı (AsusAtkWmiEvent).", "ASUS event service not found (AsusAtkWmiEvent).");
            a("ASUS olay servisine erişim reddedildi.", "Access to the ASUS event service was denied.");
            a("ASUS olay servisi başlatılamadı: {0}", "Could not start the ASUS event service: {0}");
            a("Fn + Sağ ok: Aura modu ileri (TUF)", "Fn + Right arrow: next Aura mode (TUF)");
            a("Aura modu geri (görülürse)", "Previous Aura mode (if seen)");
            a("Klavye ışığı artır (doğrulanmadı)", "Keyboard light up (unverified)");
            a("Klavye ışığı azalt (doğrulanmadı)", "Keyboard light down (unverified)");
            a("Fn + F5: performans modu (doğrulanmadı)", "Fn + F5: performance mode (unverified)");
            a("Mikrofonu kapat/aç (doğrulanmadı)", "Microphone mute toggle (unverified)");
            a("Armoury Crate / ROG tuşu (doğrulanmadı)", "Armoury Crate / ROG key (unverified)");
            a("Dokunmatik yüzeyi kapat/aç (doğrulanmadı)", "Touchpad toggle (unverified)");

            return d;
        }
    }
}
