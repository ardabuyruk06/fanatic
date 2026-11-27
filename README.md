<p align="center">
  <img src="assets/logo.svg" width="120" alt="Pervane logosu">
</p>

<h1 align="center">Pervane</h1>

<p align="center">
  <b>ASUS laptoplar için fan ve güncelleme aracı. Armoury Crate gerektirmez.</b><br>
  Tek bir <code>.exe</code> · kurulum yok · arka planda servis yok · Türkçe
</p>

<p align="center">
  <a href="../../releases/latest"><b>⬇ Pervane.exe'yi indir</b></a>
</p>

---

![Pervane fan sekmesi](assets/screenshot.png)

## Neden?

G-Helper ve Armoury Crate kullanırken iki şey eksikti:

1. **Güncellemeler görünmüyordu.** ASUS, TUF F15 (FX506HC) için 2026'da yeni SSD firmware'i ve Wi-Fi sürücüsü yayımladı, ama hiçbir araç bunları göstermiyordu.
2. **Fan ayarlarının etkisi yoktu.** Sebebi ortaya çıktı: bu modelin BIOS'u özel fan eğrisi komutunu **reddediyor**. Yani hangi programla eğri çizerseniz çizin, BIOS onu uygulamıyor.

Pervane bu ikisine dürüstçe cevap veriyor.

## Özellikler

**Fan**
- **Performans modu:** Sessiz / Dengeli / Turbo. Fn+F5 ile aynı şeyi yapar, ama hangisinin seçildiğini görürsünüz.
- **Canlı göstergeler:** CPU ve GPU sıcaklığı, iki fanın devri (RPM). Saniyede bir güncellenir.
- **2 dakikalık geçmiş grafiği ve "oturum zirvesi":** Oyun sırasında fanın gerçekte kaç devre çıktığını görürsünüz.
- **Fan eğrisi düzenleyici:** Sürükle-bırak, 8 nokta. **Yalnızca BIOS'u izin veren modellerde görünür.** Pervane bunu açılışta kendisi test eder. İzin vermeyen modellerde kafa karıştırıcı, etkisiz bir düzenleyici göstermez; nedenini açıklar.

**Güncellemeler**
- Laptopun modelini kendisi okur ve ASUS'un resmi destek sunucusundan BIOS ve sürücü listesini çeker.
- Kurulu BIOS sürümünü en yenisiyle karşılaştırır.
- Sürücüler kategoriye göre gruplu ve tarihe göre sıralı listelenir. "İndir" bağlantıyı tarayıcıda açar.

![Pervane güncellemeler sekmesi](assets/screenshot-updates.png)

## Kullanım

1. [Releases](../../releases/latest) sayfasından `Pervane.exe`'yi indirin ve çalıştırın. Kurulum gerekmez.
2. **G-Helper'ı ve Armoury Crate'i kapatın.** Pervane bunlar açıkken sarı bir uyarı gösterir. İki program aynı anda fan modunu değiştirmemeli.
3. Oyunda en yüksek soğutma için **Turbo**'yu seçin.

Ayarlar `%AppData%\Pervane\ayarlar.json` dosyasında tutulur. Yönetici izni gerekmez.

## G-Helper ve Armoury Crate ile farkı

|                                  | Armoury Crate | G-Helper            | Pervane                |
|----------------------------------|---------------|---------------------|------------------------|
| Kurulum / arka plan servisleri   | Ağır          | Yok                 | Yok                    |
| Modele özel güncelleme listesi   | Var           | Bazı modellerde boş | Var                    |
| Fan eğrisi desteğini test eder   | —             | Hayır               | Evet                   |
| Canlı RPM geçmişi ve zirve       | —             | Anlık değer         | 2 dakikalık grafik     |
| RGB, batarya limiti, GPU modları | Var           | Var                 | Yok (bilinçli olarak)  |

Pervane bir G-Helper klonu değil. Daha az şey yapar, ama yaptığını doğru yapar ve donanımın sınırını gizlemez.

## Bilmeniz gerekenler

- **Hiçbir program BIOS'un sınırını aşamaz.** Fan donanımla iki yoldan konuşur: performans modu ve (destekleyen modellerde) fan eğrisi. Pervane de G-Helper ile aynı ASUS arayüzünü (`ATKACPI`) kullanır.
- **BIOS ve sürücüleri Pervane kurmaz.** İndirme bağlantısını açar, kurulumu siz yaparsınız. Dosyalar doğrudan ASUS'un sunucusundan (`dlcdnets.asus.com`) gelir.
- **Gizlilik:** ASUS'a yalnızca model adı gönderilir. Seri numarası okunmaz.
- **Test edilen model:** ASUS TUF Gaming F15 FX506HC (BIOS 316). Diğer ASUS modellerinde çalışması beklenir ama test edilmedi. Sonuçlarınızı bir issue ile paylaşabilirsiniz.
- **Sorumluluk:** Yazılım "olduğu gibi" sunulur. Donanım ayarlarını değiştirmek sizin sorumluluğunuzdadır.

## Kaynaktan derleme

Windows'un içindeki C# derleyicisi yeterlidir. .NET SDK, Visual Studio veya NuGet gerekmez.

```powershell
./build.ps1 -Run          # bin/Pervane.exe ve bin/Tests.exe; testleri çalıştırır
./bin/Tests.exe -Live     # gerçek donanım ve ASUS sunucusuyla salt-okunur kontrol
./tools/make-icon.ps1     # assets/pervane.ico ve logo.png'yi src/UI/Logo.cs'den üretir
./tools/capture.ps1       # README ekran görüntülerini yeniler
```

| Dosya                 | Görevi                                                  |
|-----------------------|---------------------------------------------------------|
| `src/AsusAcpi.cs`     | ATKACPI üzerinden performans modu, fan devri, fan eğrisi |
| `src/AsusUpdates.cs`  | ASUS destek API'sinden BIOS ve sürücü listesi            |
| `src/Sensors.cs`      | CPU (Windows termal bölgesi) ve GPU (nvidia-smi) sıcaklığı |
| `src/FanCurve.cs`     | Fan eğrisi doğrulama                                     |
| `src/UI/`             | Arayüz                                                   |
| `site/`               | Tanıtım sitesi                                           |

## Lisans

[MIT](LICENSE). ASUS, TUF, ROG ve Armoury Crate, ASUSTeK Computer Inc.'in ticari markalarıdır. Pervane bağımsız bir projedir, ASUS ile bağlantılı değildir ve ASUS tarafından desteklenmez.
