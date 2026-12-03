<p align="center">
  <img src="assets/logo.svg" width="120" alt="Fanatic logosu">
</p>

<h1 align="center">Fanatic</h1>

<p align="center">
  <b>ASUS laptoplar için fan ve güncelleme aracı. Armoury Crate gerektirmez.</b><br>
  Tek bir <code>.exe</code> (yaklaşık 180 KB) · kurulum yok · arka planda servis yok · İngilizce ve Türkçe
</p>

<p align="center">
  <a href="../../releases/latest"><b>Fanatic.exe'yi indir</b></a> · <a href="README.md">English</a>
</p>

---

![Fanatic fan sekmesi](assets/tr-screenshot.png)

## Neden?

G-Helper ve Armoury Crate kullanırken iki şey eksikti:

1. **Güncellemeler görünmüyordu.** ASUS, TUF F15 (FX506HC) için 2026'da yeni SSD firmware'i ve Wi-Fi sürücüsü yayımladı, ama hiçbir araç bunları göstermiyordu.
2. **Fan ayarlarının etkisi yoktu.** Sebebi ortaya çıktı: bu modelin BIOS'u özel fan eğrisi komutunu **reddediyor**. Yani hangi programla eğri çizerseniz çizin, BIOS onu uygulamıyor.

Fanatic bu ikisine dürüstçe cevap veriyor.

## Özellikler

**Fan**
- **Performans modu:** Sessiz / Dengeli / Turbo. Fn+F5 ile aynı şeyi yapar; Fanatic'te seçtiğiniz mod vurgulanır.
- **Canlı göstergeler:** CPU ve GPU sıcaklığı, iki fanın devri (RPM). Saniyede bir güncellenir.
- **2 dakikalık geçmiş grafiği ve "oturum zirvesi":** Oyun sırasında fanın gerçekte kaç devre çıktığını görürsünüz.
- **Fan eğrisi düzenleyici:** Sürükle-bırak, 8 nokta. **Yalnızca BIOS'u izin veren modellerde görünür.** Fanatic bunu açılışta kendisi test eder. İzin vermeyen modellerde kafa karıştırıcı, etkisiz bir düzenleyici göstermez; nedenini açıklar.

**Güncellemeler**
- Laptopun modelini kendisi okur ve ASUS'un resmi destek sunucusundan BIOS ve sürücü listesini çeker.
- Kurulu BIOS sürümünü en yenisiyle karşılaştırır.
- Sürücüler kategoriye göre gruplu ve tarihe göre sıralı listelenir. "İndir" bir onay penceresi açar (aşağıdaki Güvenli indirme bölümüne bakın).

![Fanatic güncellemeler sekmesi](assets/tr-screenshot-updates.png)

**Sistem**
- **Laptop bilgisi:** model, BIOS, işlemci, ekran kartı ve bellek.
- **Modeli elle girme:** model yanlış algılanırsa doğrusunu yazarsınız (ör. `FX506HC`); güncellemeler o modelle aranır.
- **Ekran yenileme hızı:** ekranın desteklediği hızlar (ör. 60 / 144 Hz) arasında tek tıkla geçiş.
- **Fan testi:** 15 saniye boyunca iki fanın devrini ölçer ve dönüp dönmediklerini söyler. Fan ayarlarını değiştirmez.
- **MyASUS:** kuruluysa açar, değilse Microsoft Store sayfasını açar. ASUS destek merkezine de bağlantı verir.
- **Batarya şarj sınırı:** %60 / %80 / %100. Laptop çoğunlukla prizdeyse %80 batarya ömrünü uzatır.
- **Klavye ışığı:** kapalı, düşük, orta, yüksek.
- **Ekran overdrive:** hızlı hareketlerdeki gölgelenmeyi azaltan panel ayarı, aç/kapat.
- **Windows ile başlat:** Fanatic açılışta sistem tepsisinde sessizce başlar ve kayıtlı şarj sınırını yeniden uygular.
- **Dil:** arayüz varsayılan olarak İngilizce açılır. Türkçe, Sistem → Dil bölümünden seçilir; uygulama yeniden başlar.

**Güç**
- **İki profil:** biri prizde, biri pilde için. Her profil ASUS performans modunu, işlemci turbosunu (Kapalı / Açık / Agresif), işlemci üst sınırını (%60 / %80 / %100) ve ekran yenileme hızını (değiştirme / 60 Hz / en yüksek) ayarlar.
- **İşlemci turbosu ve işlemci üst sınırı** etkin güç planında Windows `powercfg` ile ayarlanır. Yönetici izni gerekmez.
- **Pil ön ayarları:** "Pilde oyun" ve "Tasarruf".
- **Otomatik geçiş:** şarj cihazı takılınca ya da çıkarılınca doğru profili uygular.
- **Oyun algılama** (Güç sekmesinde bir anahtar, varsayılan olarak kapalı): tam ekran bir oyun öndeyken (tarayıcılar ve video oynatıcılar hariç) Fanatic Turbo'ya, pilde ise Pilde oyun profiline geçer. Oyun kapandıktan yaklaşık 10 saniye sonra önceki ayarları geri yükler. Geçiş olduğunda tepsiden bildirim gelir.
- **GPU Eco:** pil tasarrufu için ayrık ekran kartını (RTX 3050) kapatır. Elle kullanılan düğme önce onay ister, çünkü GPU kullanan açık oyunlar ve uygulamalar kapanabilir. Pil profilindeki "Pilde GPU Eco", pilde açar, prize takınca tekrar kapatır. Oyun algılanıyorken asla otomatik olarak değiştirilmez.
- **Oyun laptopu pilde neden kasar:** pil, şarj cihazı seviyesinde güç veremez, bu yüzden işlemci ve ekran kartı kısılır. Pilde oyun ön ayarını kullanın. NVIDIA uygulamasındaki "Battery Boost" da pilde oyunları 30 FPS ile sınırlar; daha fazlasını istiyorsanız kapatın.

![Fanatic güç sekmesi](assets/tr-screenshot-power.png)

**Kısayol ve uyarılar**
- **Ctrl+Alt+F**, Fanatic çalışırken Sessiz, Dengeli, Turbo arasında sırayla geçer (tepsiden de). Ekranın altında küçük bir ekran göstergesi yeni modu gösterir.
- **Sıcaklık uyarısı** (varsayılan olarak açık): işlemci 30 saniye boyunca 95 °C ve üzerinde ya da ekran kartı 90 °C ve üzerinde kalırsa, bir bildirim Turbo'yu ve sert, düz bir yüzeyi önerir. Ardından 10 dakika sessiz kalır.

**Sistem tepsisi:** Pencereyi küçültünce Fanatic tepsiye iner ve sensör okumayı durdurur. Sağ tık menüsünden Sessiz / Dengeli / Turbo arasında geçiş yapabilirsiniz.

**Işık**
- **Işık Stüdyosu:** 28 mod: 20 (Spektrum döngüsü, Nefes, Sabit, Kalp atışı, Akan gökkuşağı, Sinüs dalgası, Girdap, Açılan çiçek, Tuşa tepki, Yazma izi, Yankı, Lazer, Kontrast, Kayan yazı, Meteor, Kar tanesi, Akış, Oyun odağı, Ekran rengi, Ses) ve 8 tuş matrisi modu (Basılan tuş, Satır vuruşu, Sütun ışını, Çapraz dalga, X patlaması, Çapraz tarayıcı, Şok halkası, Isı haritası). Ekrandaki klavye ikizi bunları tuş tuş yakar; tek bölgeli klavye basılan tuşun konumundan ve dalga fazından üretilen tek bir renk alır.
- Fanatic klavyeyi doğrudan `ATKACPI` üzerinden sürer (OpenRGB, Armoury Crate ya da G-Helper gerekmez). Donanım döngüsü en fazla saniyede 25 kare çalışır ve yalnızca renk değişince yazar. Önizleme 60 FPS çalışır.
- Canlı klavye ikizi, klavyeyle eş görselleştirici (ses plazma halkası, alev, zıplayan top), tuş tepkileri için ADSR zarf düzenleyici ve temel efektle tuş tepki katmanını karıştıran bir kaydırıcı.
- **Ekran rengi** ekranın ortasını örnekler (~20 FPS). **Ses** bilgisayarın çaldığı sesi okur (WASAPI loopback): bas parlaklığı, orta/tiz renk tonunu belirler. İkisi de başka mod seçilince durur.
- **Atmosfer kartları:** Cyberpunk Yağmuru, Gece Kodlama, Lo-Fi Şömine, Kuzey Işıkları, Ambilight Sinema.
- **Kısayollar:** Fn + → / ← mod değiştirir (ASUS WMI olayı), isteğe bağlı Ctrl+Alt+→ / ←. **Uygulama profilleri:** exe başına mod, renk, hız ve parlaklık (`%AppData%\Fanatic\profiles.json`), varsayılan profil ile.
- **Mini Bar:** ekranın üstünde canlı rengi gösteren küçük bir hap; üzerine gelince mod ve parlaklık değişir. Odak almaz, tam ekran oyunda gizlenir.
- Yazma modu: Kalıcı (0xB4, varsayılan) ya da Hızlı (0xB3). Tek bölgeli klavyeler (TUF F15 FX506HC) tüm klavyede tek renk gösterir. ROG / tuş başına USB Aura denenmedi. Windows Dinamik Aydınlatma klavyeyi tutuyorsa Fanatic nasıl kapatılacağını gösterir.

![Fanatic ışık sekmesi](assets/tr-screenshot-light.png)

**Güncelleme uyarıları ve güvenli indirme**
- Liste açılışta ve tepsideyken 6 saatte bir ASUS'tan yeniden çekilir; yeni bir sürüm çıkınca bildirim gelir.
- Sol menüdeki sayı rozetli zil, uyarı panelini açar. Panel sağdan kayarak gelir ve İndir…, Gizle ve Tümünü görüldü say seçeneklerini sunar.
- İndirme her zaman izin penceresinden geçer: dosya adı, boyut, kaynak sunucu ve hedef gösterilir.
- Yalnızca ASUS'un indirme sunucularından, https ile; SHA-256 özeti doğrulanır (BIOS'ta zorunlu). Dosya İndirilenler\Fanatic klasörüne iner, hiçbir zaman çalıştırılmaz.

![Fanatic güncelleme uyarı paneli (arayüz İngilizce)](assets/screenshot-alert.png)

**Başlangıç:** İlk açılışta Fanatic Windows ile birlikte tepside başlayacak şekilde ayarlanır (Sistem sekmesinden kapatılabilir). Aynı anda tek kopya çalışır.

Kısayollar: `Ctrl+1` Fan, `Ctrl+2` Güncellemeler, `Ctrl+3` Işık, `Ctrl+4` Sistem, `Ctrl+5` Güç, `Ctrl+Alt+F` mod döngüsü. Kaydırma çubukları koyudur. Etkin ve seçili durumlar hafif bir sinyal kırmızısı vurgu kullanır; sekme değiştirince sayfa başlığının altında hareketli bir kırmızı çizgi görünür.

![Fanatic sistem sekmesi](assets/tr-screenshot-system.png)

## Kullanım

1. [Releases](../../releases/latest) sayfasından `Fanatic.exe`'yi indirin ve çalıştırın. Kurulum gerekmez.
2. **G-Helper'ı ve Armoury Crate'i kapatın.** Fanatic bunlar açıkken sarı bir uyarı gösterir. İki program aynı anda fan modunu değiştirmemeli.
3. Oyunda en yüksek soğutma için **Turbo**'yu seçin.

Ayarlar `%AppData%\Fanatic\ayarlar.json` dosyasında tutulur. Yönetici izni gerekmez.

## G-Helper ve Armoury Crate ile farkı

|                                  | Armoury Crate | G-Helper            | Fanatic                  |
|----------------------------------|---------------|---------------------|--------------------------|
| Kurulum / arka plan servisleri   | Ağır          | Yok                 | Yok                      |
| Modele özel güncelleme listesi   | Var           | Bazı modellerde boş | Var                      |
| Fan eğrisi desteğini test eder   | —             | Hayır               | Evet                     |
| Canlı RPM geçmişi ve zirve       | —             | Anlık değer         | 2 dakikalık grafik       |
| Klavye RGB efektleri             | Var           | Var                 | 28 modlu stüdyo, canlı önizleme |
| Batarya şarj sınırı              | Var           | Var                 | Var                      |
| Güncelleme uyarısı + doğrulamalı indirme | Var   | Yok                 | Var (SHA-256)            |

Fanatic bir G-Helper klonu değil. Daha az şey yapar, ama yaptığını doğru yapar ve donanımın sınırını gizlemez.

## Bilmeniz gerekenler

- **Hiçbir program BIOS'un sınırını aşamaz.** Fan donanımla iki yoldan konuşur: performans modu ve (destekleyen modellerde) fan eğrisi. Fanatic de G-Helper ile aynı ASUS arayüzünü (`ATKACPI`) kullanır.
- **BIOS ve sürücüleri Fanatic kurmaz.** İndirme penceresini açar, kurulumu siz yaparsınız. Dosyalar doğrudan ASUS'un sunucusundan (`dlcdnets.asus.com`) gelir ve Fanatic onları hiçbir zaman çalıştırmaz.
- **Gizlilik:** ASUS'a yalnızca model adı gönderilir. Seri numarası okunmaz. Telemetri yoktur.
- **Oyun algılama:** açıkken Fanatic yalnızca öndeki pencerenin işlem adını ve Windows tam ekran durumunu, yerel olarak, 5 saniyede bir okur. Hiçbir şey saklanmaz ya da gönderilmez. Varsayılan olarak kapalıdır.
- **Klavye kancası:** tepkisel bir mod ya da tuş tepki katmanı etkinken Fanatic bir Windows düşük seviyeli klavye kancası kurar ve tuş basışlarını sistem genelinde görür. Yalnızca tuşun fiziksel konumunu (tarama kodu) ve basma zamanını kullanır, tuşları yakmak için bunları birkaç saniye bellekte tutar ve hangi karakterlerin yazıldığını asla kaydetmez. Hiçbir şey saklanmaz ya da gönderilmez. Kanca diğer tüm efektlerde kapalıdır.
- **Test edilen model:** ASUS TUF Gaming F15 FX506HC (BIOS 316). Diğer ASUS modellerinde çalışması beklenir ama test edilmedi. Sonuçlarınızı bir issue ile paylaşabilirsiniz. ROG Aura (USB) yolu test edilmedi.
- **Windows SmartScreen ya da antivirüs uyarı verebilir.** `Fanatic.exe` kod imzalı değil ve (tepkisel ışık için) bir klavye kancası ile otomatik başlatma kullanıyor. İkisi de açık kaynak kodunda görülebilir.
- **Sorumluluk:** Yazılım "olduğu gibi" sunulur. Donanım ayarlarını değiştirmek sizin sorumluluğunuzdadır.

## Kaynaktan derleme

Windows'un içindeki C# derleyicisi yeterlidir. .NET SDK, Visual Studio veya NuGet gerekmez.

```powershell
./build.ps1 -Run          # bin/Fanatic.exe ve bin/Tests.exe; testleri çalıştırır
./bin/Tests.exe -Live     # gerçek donanım ve ASUS sunucusuyla salt-okunur kontrol
./tools/make-icon.ps1     # assets/fanatic.ico ve logo.png'yi src/UI/Logo.cs'den üretir
./tools/capture.ps1       # README ekran görüntülerini yeniler (FANATIC_LANG=en veya tr)
```

| Dosya                       | Görevi                                                        |
|-----------------------------|---------------------------------------------------------------|
| `src/AsusAcpi.cs`           | ATKACPI üzerinden performans modu, fan devri, fan eğrisi      |
| `src/AsusUpdates.cs`        | ASUS destek API'sinden BIOS ve sürücü listesi                 |
| `src/Sensors.cs`            | CPU (Windows termal bölgesi) ve GPU (nvidia-smi) sıcaklığı    |
| `src/FanCurve.cs`           | Fan eğrisi doğrulama                                          |
| `src/SafeDownload.cs`       | İzinli, doğrulamalı ASUS indirmesi                            |
| `src/UpdateTracker.cs`      | Yeni güncellemeleri ayırt etme (uyarılar için)                |
| `src/KeyboardRgb.cs`        | RGB efektleri, motor ve TUF ACPI arka ucu                     |
| `src/AuraHid.cs`            | ROG Aura USB arka ucu (test edilmedi)                         |
| `src/Lang.cs`               | İngilizce ve Türkçe arayüz metinleri                          |
| `src/ReactiveLight.cs`      | Tepkisel ışık efektleri (tuşa basınca parla, tek tuş, satır, yazma ısısı) |
| `src/KeyHook.cs`            | Düşük seviyeli klavye kancası, yalnızca tepkisel efektlerde etkin |
| `src/UI/`                   | Arayüz (sol menü, kadranlar, indirme izni)                    |
| `src/UI/UpdateAlertPanel.cs`| Sağdan kayan güncelleme uyarı paneli ve zil rozeti            |
| `src/UI/LightTab.cs`        | Işık sekmesi ve klavye önizlemesi                             |
| `src/UI/Instruments.cs`     | Kadranlar ve diğer özel çizilen denetimler                    |
| `site/`                     | Tanıtım sitesi                                                |

## Lisans

[MIT](LICENSE). ASUS, TUF, ROG ve Armoury Crate, ASUSTeK Computer Inc.'in ticari markalarıdır. Fanatic bağımsız bir projedir, ASUS ile bağlantılı değildir ve ASUS tarafından desteklenmez.
