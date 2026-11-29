<p align="center">
  <img src="assets/logo.svg" width="120" alt="Fanatic logosu">
</p>

<h1 align="center">Fanatic</h1>

<p align="center">
  <b>ASUS laptoplar için fan ve güncelleme aracı. Armoury Crate gerektirmez.</b><br>
  Tek bir <code>.exe</code> · kurulum yok · arka planda servis yok · Türkçe
</p>

<p align="center">
  <a href="../../releases/latest"><b>⬇ Fanatic.exe'yi indir</b></a>
</p>

---

![Fanatic fan sekmesi](assets/screenshot.png)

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
- Sürücüler kategoriye göre gruplu ve tarihe göre sıralı listelenir. "İndir" bağlantıyı tarayıcıda açar.

![Fanatic güncellemeler sekmesi](assets/screenshot-updates.png)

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

**Sistem tepsisi:** Pencereyi küçültünce Fanatic tepsiye iner ve sensör okumayı durdurur. Sağ tık menüsünden Sessiz / Dengeli / Turbo arasında geçiş yapabilirsiniz.

**Işık**
- 26 klavye efekti: klavyenin kendi modları (Sabit, Nefes, Renk döngüsü, Gökkuşağı, Flaş) ve Fanatic'in ürettiği efektler (Gökkuşağı akışı, Ateş, Okyanus, Aurora, Synthwave, Matrix, Sıcaklık haritası ve dahası).
- Canlı klavye önizlemesi, ana/ikinci renk, hız ve parlaklık. Seçim kaydedilir ve açılışta geri gelir.
- TUF modeller ACPI ile (FX506HC'de test edildi), ROG/Strix/Zephyrus modeller USB Aura ile (henüz gerçek cihazda test edilmedi).

![Fanatic ışık sekmesi](assets/screenshot-light.png)

**Güncelleme bildirimi ve güvenli indirme**
- Liste açılışta ve tepsideyken 6 saatte bir ASUS'tan yeniden çekilir; yeni bir sürüm çıkınca bildirim gelir.
- İndirme her zaman izin penceresinden geçer: dosya adı, boyut, kaynak sunucu ve hedef gösterilir.
- Yalnızca ASUS'un indirme sunucularından, https ile; SHA-256 özeti doğrulanır (BIOS'ta zorunlu). Dosya İndirilenler\Fanatic klasörüne iner, hiçbir zaman çalıştırılmaz.

**Başlangıç:** İlk açılışta Fanatic Windows ile birlikte tepside başlayacak şekilde ayarlanır (Sistem sekmesinden kapatılabilir). Aynı anda tek kopya çalışır.

Kısayollar: `Ctrl+1` Fan, `Ctrl+2` Güncellemeler, `Ctrl+3` Işık, `Ctrl+4` Sistem.

![Fanatic sistem sekmesi](assets/screenshot-system.png)

## Kullanım

1. [Releases](../../releases/latest) sayfasından `Fanatic.exe`'yi indirin ve çalıştırın. Kurulum gerekmez.
2. **G-Helper'ı ve Armoury Crate'i kapatın.** Fanatic bunlar açıkken sarı bir uyarı gösterir. İki program aynı anda fan modunu değiştirmemeli.
3. Oyunda en yüksek soğutma için **Turbo**'yu seçin.

Ayarlar `%AppData%\Fanatic\ayarlar.json` dosyasında tutulur. Yönetici izni gerekmez.

## G-Helper ve Armoury Crate ile farkı

|                                  | Armoury Crate | G-Helper            | Fanatic                |
|----------------------------------|---------------|---------------------|------------------------|
| Kurulum / arka plan servisleri   | Ağır          | Yok                 | Yok                    |
| Modele özel güncelleme listesi   | Var           | Bazı modellerde boş | Var                    |
| Fan eğrisi desteğini test eder   | —             | Hayır               | Evet                   |
| Canlı RPM geçmişi ve zirve       | —             | Anlık değer         | 2 dakikalık grafik     |
| Klavye RGB efektleri             | Var           | Var                 | 26 efekt, canlı önizleme |
| Batarya şarj sınırı              | Var           | Var                 | Var                    |
| Güncelleme bildirimi + doğrulamalı indirme | Var | Yok         | Var (SHA-256)          |

Fanatic bir G-Helper klonu değil. Daha az şey yapar, ama yaptığını doğru yapar ve donanımın sınırını gizlemez.

## Bilmeniz gerekenler

- **Hiçbir program BIOS'un sınırını aşamaz.** Fan donanımla iki yoldan konuşur: performans modu ve (destekleyen modellerde) fan eğrisi. Fanatic de G-Helper ile aynı ASUS arayüzünü (`ATKACPI`) kullanır.
- **BIOS ve sürücüleri Fanatic kurmaz.** İndirme bağlantısını açar, kurulumu siz yaparsınız. Dosyalar doğrudan ASUS'un sunucusundan (`dlcdnets.asus.com`) gelir.
- **Gizlilik:** ASUS'a yalnızca model adı gönderilir. Seri numarası okunmaz.
- **Test edilen model:** ASUS TUF Gaming F15 FX506HC (BIOS 316). Diğer ASUS modellerinde çalışması beklenir ama test edilmedi. Sonuçlarınızı bir issue ile paylaşabilirsiniz.
- **Sorumluluk:** Yazılım "olduğu gibi" sunulur. Donanım ayarlarını değiştirmek sizin sorumluluğunuzdadır.

## Kaynaktan derleme

Windows'un içindeki C# derleyicisi yeterlidir. .NET SDK, Visual Studio veya NuGet gerekmez.

```powershell
./build.ps1 -Run          # bin/Fanatic.exe ve bin/Tests.exe; testleri çalıştırır
./bin/Tests.exe -Live     # gerçek donanım ve ASUS sunucusuyla salt-okunur kontrol
./tools/make-icon.ps1     # assets/fanatic.ico ve logo.png'yi src/UI/Logo.cs'den üretir
./tools/capture.ps1       # README ekran görüntülerini yeniler
```

| Dosya                 | Görevi                                                  |
|-----------------------|---------------------------------------------------------|
| `src/AsusAcpi.cs`     | ATKACPI üzerinden performans modu, fan devri, fan eğrisi |
| `src/AsusUpdates.cs`  | ASUS destek API'sinden BIOS ve sürücü listesi            |
| `src/Sensors.cs`      | CPU (Windows termal bölgesi) ve GPU (nvidia-smi) sıcaklığı |
| `src/FanCurve.cs`     | Fan eğrisi doğrulama                                     |
| `src/SafeDownload.cs` | İzinli, doğrulamalı ASUS indirmesi                       |
| `src/UpdateTracker.cs`| Yeni güncellemeleri ayırt etme (bildirim için)           |
| `src/KeyboardRgb.cs`  | RGB efektleri, motor ve TUF ACPI arka ucu                |
| `src/AuraHid.cs`      | ROG Aura USB arka ucu (test edilmedi)                    |
| `src/UI/`             | Arayüz (sol menü, kadranlar, Işık sekmesi, indirme izni) |
| `site/`               | Tanıtım sitesi                                           |

## Lisans

[MIT](LICENSE). ASUS, TUF, ROG ve Armoury Crate, ASUSTeK Computer Inc.'in ticari markalarıdır. Fanatic bağımsız bir projedir, ASUS ile bağlantılı değildir ve ASUS tarafından desteklenmez.
