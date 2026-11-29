# Google Search Console kurulumu

1. https://search.google.com/search-console adresine git ve **Özellik ekle** de.
2. **URL öneki** seçeneğine `https://KULLANICI.github.io/fanatic/` yaz (KULLANICI yerine GitHub kullanıcı adın).
3. Doğrulama yöntemi olarak **HTML etiketi**ni seç. Google sana şuna benzer bir etiket verir:
   `<meta name="google-site-verification" content="abc123...">`
4. Yalnızca `content` değerini kopyala ve `index.html` içindeki `GSC-DOGRULAMA-KODU` yerine yapıştır. Değişikliği GitHub'a gönder ve Pages'in yayınlamasını bekle (birkaç dakika).
5. Search Console'a dönüp **Doğrula**'ya bas.
6. Sol menüden **Site haritaları**'na git, `sitemap.xml` yaz ve **Gönder**'e bas.

Notlar:
- Önce projedeki `KULLANICI` ifadesini her yerde kendi kullanıcı adınla değiştir (HTML dosyaları, `tr/` altındakiler dahil, `main.js`, `sitemap.xml`, `robots.txt`). Aksi halde sitemap yanlış adresleri gösterir.
- GitHub Pages proje sitelerinde `robots.txt` alan adının kökünde değil `/fanatic/` altında durur, Google bunu okumaz. `thanks.html`, `tr/tesekkurler.html` ve `404.html` bu yüzden ayrıca sayfa içindeki `noindex` etiketiyle korunur. Sitemap'i Search Console'dan göndermek yeterlidir. Site iki dillidir (İngilizce kökte, Türkçe `tr/` altında); sitemap her sayfa için hreflang karşılıklarını içerir.
