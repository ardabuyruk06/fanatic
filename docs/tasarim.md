# Pervane — Tasarım (2026-11-27)

> Program adı "TUF Kontrol" yerine **Pervane** oldu. Sebep: ASUS/TUF ticari markalarını GitHub'da ürün adı olarak kullanmamak (benim kararım).

## Amaç ve neden
ASUS TUF F15 (FX506HC) için G-Helper'ın yerine geçecek tek bir Windows programı.
İki sorun var:
1. G-Helper bu laptop için yayımlanan güncellemeleri göstermiyor. ASUS sitesi FX506HC için
   BIOS 316 (2025-12-03) ve 56 sürücü döndürüyor, yani veri mevcut.
2. Kullanıcı oyun sırasında fanların tam hızda dönmediğini düşünüyor.

## Hedefler
- **Fan sekmesi**
  - CPU ve GPU fan eğrisi düzenleme: 8 nokta (sıcaklık → %).
  - Performans modu seçimi: Sessiz / Dengeli / Turbo.
  - Hazır "Tam hız" düğmesi: her noktayı %100 yapar.
  - Canlı gösterge (saniyede bir): CPU ve GPU sıcaklığı ile fan RPM değerleri.
    Fanın gerçekten sonuna kadar dönüp dönmediğini görmeye yarar.
- **Güncellemeler sekmesi**
  - Kurulu BIOS sürümünü ASUS'taki en yenisiyle karşılaştırır.
  - Sürücüleri kategori kategori listeler: başlık, sürüm, tarih ve "İndir" düğmesi.
    Düğme bağlantıyı tarayıcıda açar.
- Kurulum gerektirmeyen tek bir `.exe`.
- **Görünüş ve tanıtım (kullanıcı onayıyla eklendi, 2026-11-27):**
  - Bakımlı, koyu temalı bir arayüz.
  - Programın kendi logosu: SVG, `.ico` ve exe simgesi.
  - GitHub için tanıtım README'si: ne yaptığı, ekran görüntüsü, nasıl indirilip kullanılacağı,
    G-Helper'dan farkı ve uyarılar.
  - Kaynak koddan tek komutla derleme betiği (`build.ps1`).
  - GitHub'a yükleme: repo hazırlanır. Hangi hesap, repo adı ve herkese açık/özel olacağı
    yüklemeden önce kullanıcıya sorulur.

## Hedef olmayanlar
- BIOS'u ya da sürücüleri programın kendisinin kurması. İndirme bağlantısı açılır, kurulumu kullanıcı yapar.
- RGB, batarya limiti, ekran yenileme hızı gibi G-Helper'ın diğer özellikleri.
- Başka ASUS modelleri. Model adı otomatik okunur ama yalnızca FX506HC'de test edilir.

## Asla olmaması gerekenler
- Laptopu aşırı ısıtacak bir ayarın sessizce kalıcı olması. Program kapanınca BIOS
  kendi varsayılanına döner, program da kaydettiği eğriyi yalnızca kullanıcı "Uygula"ya basınca gönderir.
- Seri numarasının internete gönderilmesi. ASUS'a yalnızca model adı gider.

## Kısıtlar
- Fana ulaşmanın tek yolu ASUS'un ACPI arayüzü (`\\.\ATKACPI`, DEVS/DSTS çağrıları). G-Helper da bunu kullanır.
  BIOS bir üst sınır koyuyorsa program onu aşamaz; canlı RPM göstergesi bunu ortaya çıkarır.
- G-Helper ve Armoury Crate ile aynı anda çalışmamalı. Program açılışta bunlar çalışıyorsa uyarır.
- Bilgisayarda .NET SDK yok, ama Windows'un kendi C# derleyicisi (`csc.exe`, .NET Framework 4) var.

## Yaklaşımlar
- **A — Tek program, iki sekme (seçildi).** Her iki soruna da tek araçla cevap verir.
- B — Yalnızca güncelleme kontrolü. Daha küçük, ama fan sorusunu cevaplamaz. Reddedildi.

## Benim kararlarım (düzeltilebilir)
- **Dil ve kurulum:** C# + WinForms, Windows'taki hazır `csc.exe` ile derlenecek. Hiçbir şey kurulmayacak.
- **Kaynak:** Güncellemeler ASUS'un kendi destek API'sinden çekilecek:
  - `rog.asus.com/support/webapi/product/GetPDBIOS`
  - `rog.asus.com/support/webapi/product/GetPDDrivers` (Windows 11 64-bit)
- **Sürücülerde:** Yalnızca BIOS sürümü kesin olarak karşılaştırılır. Sürücüler için en yeni sürüm ve tarih listelenir,
  "kurulu mu" eşleştirmesi yapılmaz. Sürücü adları ASUS'ta ve Windows'ta farklı yazıldığı için bu eşleştirme güvenilir olmaz.
- **Eğri kaydı:** Fan eğrileri `%AppData%\Pervane\ayarlar.json` dosyasına kaydedilir.
- **Arayüz dili:** Türkçe.
