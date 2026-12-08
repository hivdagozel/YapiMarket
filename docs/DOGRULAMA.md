# Yerel doğrulama notları

Tarih: 6 Aralık 2026. Ortam: Windows, .NET 10.0.401 SDK, Chrome, Docker'da SQL Server/Redis/RabbitMQ. Bu notlar yerel işlev kontrolüdür; yük testi veya güvenlik sertifikasyonu değildir.

## Otomatik birim testleri

`dotnet test YapiMarket.slnx`: 26 vaka başarılı.

- Ödeme tutarı: sıfır/negatif, 49.999,99, 50.000, 50.000,01 TL sınırları.
- Tüm sipariş durumlarında iptal izni.
- Geçerli durum ilerlemeleri ve atlama/geri gitmenin reddi.
- Kuponsuz sorgu yapılmaması; normalize kod ve indirim yuvarlaması.
- Bulunamayan, süresi dolmuş, pasif, limiti dolmuş/geçersiz oranlı kupon.

Kaynak: `tests/YapiMarket.Tests/OrderRulesTests.cs` ve `CouponTests.cs`. Moq, ICouponLookup bağımlılığını taklit eder. Kapsama yüzdesi ölçülmedi.

## Gerçek servis ve tarayıcı kontrolleri

- Ana sayfa, katalog, yönetim ürün/kategori/sipariş ekranları HTTP 200.
- Misafir sepeti oluşturma, kayıt ve hesaba miktar aktarımı.
- Kişisel adres kaydı, favori ekleme/listesi, yorum ve puan kaydı.
- EV10 ile 200 TL'nin 180 TL olması.
- Başarılı Saga: stok 100'den 98'e, Order Approved, Saga Approved, sepet temiz.
- Aynı RequestId ile tekrar checkout: mevcut sipariş, ikinci kayıt yok.
- İptalde rezervasyonun geri gelmesi; kupon kullanımının bırakılması.
- 51.000 TL ödeme reddi: Order/Saga Failed, stok geri, sepet korunmuş.
- Yönetici durum sırası: Preparing, Shipped, Delivered. Teslimden sonra iptal reddi.
- Customer rolüyle yönetim erişim engeli; başka hesaptan sipariş detayına 404.
- Kategori güncellemesinden sonra cache menüsünün yenilenmesi.
- 123.45 form fiyatının SQL'de 123.45 kalması.
- Küçük PNG yükleme ve dosyanın HTTP ile okunması. PNG adlı metin reddi.
- RabbitMQ durdurulunca Created sipariş ve SQL Outbox mesajı; tekrar açınca devam.
- Mesaj beklerken stok sıfırlanınca stok reddi; ödeme hiç işlenmemiş, stok negatif değil.
- Chrome'da canlı yönetici sipariş listesi, canlı stok ve stok sıfırken düğmenin kapanması.
- Chrome'da doğru müşteriye kişisel iptal bildirimi.
- Temizlikten sonra 48 ürün/9 kategori ve test kaydı bulunmadığının SQL kontrolü.
- Son sürümde 390 px mobil ve masaüstünde temel sayfalarda yatay taşma/JavaScript hatası kontrolü.

Önceki aşamalardaki yerel kontrollerde kayıt/giriş/profil, kişisel adres sahipliği, il/ilçe eşleşmesi, katalog filtreleri ve Redis sepet işlemleri de denendi. Bu tamamlamada sipariş ve bonus akışları bunların üzerine doğrulandı.

Testler için geçici kategori, iki ürün ve ayrı müşteri hesabı oluşturuldu. Bitince sadece bu testlere ait siparişler, yorum/favoriler, adres, hesap, ürünler ve yüklenen test PNG'leri kaldırıldı. Başlangıçtaki 48 ürün/9 kategori ve mevcut kullanıcı verileri korundu. Test siparişleri sunum için gerçek müşteri kaydı gibi bırakılmadı.

## Yeniden elle denemek

1. Docker servislerini ve Web projesini açın. Müşteri ile yönetici için ayrı oturum kullanın.
2. Müşteriyle adres ve küçük sepet oluşturun; EV10 uygulayıp checkout yapın.
3. Yönetici listesinde yeni siparişi ve stok azalmasını izleyin. İptal ile stoku karşılaştırın.
4. Yeterli stoklu ürünle indirim sonrası toplamı 50.000 TL üzerinde tutun; Failed ve stok iadesini inceleyin.
5. Başka bir onaylı siparişi yöneticiyle sırayla kargoya/teslime ilerletin; iptal reddini deneyin.
6. Yerel RabbitMQ kesinti denemesinde `docker compose stop rabbitmq` sonrası sipariş Created'da bekler. `docker compose start rabbitmq` ile geri açın ve onay/ret sonucunu bekleyin. Ortak/üretim ortamında servisleri durdurmayın.

HTTP/SQL/Chrome kontrolleri bu çalışma sırasında yardımcı doğrulama araçlarıyla yapıldı. Bunlar depoda CI'a bağlanmış, her bilgisayarda tek komutla koşan bir entegrasyon test paketi olarak sunulmuyor. Depoda tekrar çalıştırılabilen otomatik test paketi 26 birim vakasıdır.

## Kapsanmayanlar

Gerçek ödeme/kargo, yüksek eşzamanlı trafik, çoklu Web sunucusu, uzun süreli kesinti, felaket kurtarma, tüm yarış durumları, kapsamlı dosya içeriği analizi, penetrasyon ve erişilebilirlik denetimi yapılmadı. Bunlar için ayrıca çalışma gerekir.
