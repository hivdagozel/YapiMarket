# Stitch tasarımının uyarlanması

7 Aralık 2026. Kullanıcının verdiği ana sayfa masaüstü/mobil, ürün kataloğu ve ürün detay HTML tasarımları referans alındı.

- Yerleşim, yeşil/turuncu renkler, yerel yazı tipleri, ikonlu kategoriler, kartlar, filtre sütunu ve detay panelleri Razor görünümlerine uyarlandı.
- Statik örnek ürün/fiyat/yorum/adet yerine mevcut SQL/Redis servislerinin modelleri kullanılır. Stok, yetki, antiforgery ve sahiplik kontrolleri korunur.
- Masaüstü ve mobil ayrı uygulamalar değildir; aynı Razor çıktısı duyarlı CSS ile düzenlenir. Mobil menü ve filtre açılır, miktar adımları ve görsel seçimi JavaScript ile çalışır.
- Ürün kartından sepete ekleme mevcut POST /Cart/Add üzerinden yapılır; başarı/hata mesajı gösterilir. Kesirli stoğu 1'den az ürünlerde detaydan miktar seçilir.
- Tasarımdaki gömülü rulo görseli ana sayfada ve GNL-004 için kullanılır. Kullanıcının sonradan yüklediği ürün görselleri önceliklidir. Diğer ürünlerin mevcut temsili görselleri korunur. Google oturum sayfasına yönlenen dış görsel bağlantıları kullanılmadı.
- Google Fonts'taki Instrument Sans ve Wix Madefor Display dosyaları yereldir. Yazı tipi lisansları fonts/stitch içindedir. Çalışma sırasında Tailwind CDN veya harici ikon/yazı tipi servisi gerekmez.

Sonraki görsel düzenlemelerde ana dosya `src/YapiMarket.Web/wwwroot/css/stitch.css`; etkileşimler `wwwroot/js/storefront.js`. `_Layout.cshtml`, `_ProductCard.cshtml`, Home/Index ve Products/Index/Details görünümleri tasarımı taşır. Sepet, hesap ve yönetim ekranları ortak renk/form düzenini kullanmaya devam eder; onlar için ayrı Stitch tasarımı verilmemiştir.

Doğrulama: derleme 0 hata/uyarı, mevcut 26 test başarılı. Chrome'da 1440/768/390 px genişliklerde ana sayfa/katalog/detay/sepet/giriş/kayıt kontrol edildi. Mobil menü, Escape, filtre açma, sıralama, fiyat filtresi/kaldırma, karttan sepete ekleme ve kesirli miktar denendi. Giriş sonrası profil/adres/sipariş/favori ve yönetim ekranları masaüstü/mobilde açıldı. Kontrol edilen sayfalarda yatay taşma, kırık görsel ve JavaScript/yazı tipi yükleme hatası bulunmadı.
