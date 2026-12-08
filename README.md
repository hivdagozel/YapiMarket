# YapıMarket

Yapı malzemeleri, boya, yalıtım ve günlük hırdavat ürünleri için ASP.NET Core MVC eğitim uygulaması. İlk ürünler korunarak katalog 9 kategoride 162 ayrı ürün/aileye genişletildi; renkler dahil 225 stok kaydı bulunur. Boya, el aletleri, elektrik, tesisat, yalıtım ve günlük hırdavat seçenekleri artırıldı. Filli Boya, DYO ve Polisan için markaya bağlı renk kartelaları ve ürün fotoğrafları vardır. Fiyatlar/stoklar eğitim amaçlı örnektir. Dalmaçyalı ürünleri için metrekareye göre malzeme/maliyet hesabı ve hareketi azaltma tercihine duyarlı animasyonlar eklendi. Ayrıntılar: [Yalıtım hesaplayıcı](docs/YALITIM_HESAPLAYICI.md), [150 ürünlük katalog](docs/KATALOG_150_URUN.md), [marka ve renk yapısı](docs/MARKALAR_VE_RENKLER.md).

## Çalışan özellikler

- Katalog arama, filtre, sıralama, sayfalama, detay ve ilgili ürünler.
- Dalmaçyalı EPS/taşyünü, sıva, file ve mineral kaplama; m² maliyet hesabı ve hesaplanan miktarı sepete ekleme.
- Identity üyelik, Customer/Admin rolleri, profil ve kişisel adresler.
- Türkiye için yerel 81 il / 973 ilçe listesi ve eşleşme doğrulaması.
- Redis sepeti: atomik miktar işlemleri, stok sınırı, yedi günlük hareketsizlik süresi.
- Misafir sepeti ve girişte stok sınırında birleştirme.
- Checkout, sipariş snapshot'ları, geçmiş ve kargodan önce iptal.
- RabbitMQ + MassTransit orchestration Saga, SQL durum kaydı, stok rezervasyonu ve ödeme reddinde telafi.
- Transactional Outbox, consumer inbox, retry ve bekleyen sipariş kurtarma işçisi.
- Admin kategori/ürün işlemleri, görsel yükleme, dashboard, sipariş durumları.
- Ana sayfa/kategori Redis cache'i ve SQL sürümlü invalidation.
- SignalR kişisel bildirim, yönetici listesi, canlı stok, giriş yapmış aktif bağlantı sayısı.
- Favoriler, yorum/1-5 puan, süre ve kullanım sınırı olan kupon.
- xUnit + Moq ile 42 test vakası.

## Yapı ve teknolojiler

.NET 10, EF Core 10.0.13, SQL Server 2022, Redis 8, RabbitMQ 4.3.6, MassTransit 8.5.8, SignalR 10.

`Domain`: varlıklar; `Application`: arayüzler/kurallar; `Infrastructure`: EF, Identity, Redis ve mesajlaşma; `Web`: MVC/SignalR; `Tests`: birim testleri.

Tüketiciler bu eğitim projesinde aynı Web sürecindedir. Ayrı dağıtılan mikroservisler değildir. Ödeme/iade simülasyondur; kart bilgisi alınmaz. İndirim sonrası toplam 50.000 TL'yi aşarsa ödeme reddedilir. Kargoyu yönetici durum değiştirerek simüle eder.

## İlk kurulum

.NET 10 SDK ve Linux container'ları çalıştıran Docker Desktop gerekir. Komutları bu dosyanın bulunduğu klasörde çalıştırın.

1. `.env.example` dosyasını `.env` olarak kopyalayın. SQL için güçlü geliştirme parolası, RabbitMQ için ayrı parola belirleyin.
2. `docker compose up -d` çalıştırın; `docker compose ps` ile sağlıklı servisleri bekleyin.
3. Aşağıdaki yer tutucuları kendi değerlerinizle değiştirin. Uygulama `.env` dosyasını okumaz; User Secrets ayarları da gerekir.

```powershell
dotnet restore
dotnet tool restore
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Server=tcp:127.0.0.1,14330;Database=YapiMarketDb;User Id=sa;Password=SQL_PAROLANIZ;Encrypt=True;TrustServerCertificate=True" --project src/YapiMarket.Web
dotnet user-secrets set "Rabbit:Password" "RABBIT_PAROLANIZ" --project src/YapiMarket.Web
dotnet user-secrets set "Rabbit:User" "yapimarket" --project src/YapiMarket.Web
dotnet user-secrets set "DevelopmentAdmin:Email" "yonetici@example.test" --project src/YapiMarket.Web
dotnet user-secrets set "DevelopmentAdmin:Password" "YONETICI_PAROLANIZ" --project src/YapiMarket.Web
$env:ASPNETCORE_ENVIRONMENT = "Development"
dotnet build
dotnet ef database update --project src/YapiMarket.Infrastructure --startup-project src/YapiMarket.Web --no-build
dotnet run --project src/YapiMarket.Web --launch-profile http
```

Rabbit kullanıcı adını `.env` içinde değiştirdiyseniz User Secrets'ta da aynı değeri kullanın. Yönetici şifresi en az 8 karakter, büyük/küçük harf ve rakam içermelidir. User Secrets şifreli kasa değildir. Üretimde güvenli yapılandırma ve geçerli TLS sertifikaları gerekir. Bu bilgisayarda ayarlar/migration'lar hazırdır; günlük açılışta Compose ve Web projesini çalıştırmak yeterlidir.

## Yerel adresler

- Mağaza: http://localhost:5191 (HTTPS profili: https://localhost:7019)
- Yönetim: /Admin; katalog: /Products; sepet: /Cart
- Sipariş: /Orders; adres: /Addresses; favori: /Community/Favorites
- RabbitMQ yönetimi: http://localhost:15673 (kendi `.env` hesabınız)
- SQL: 127.0.0.1,14330; Redis: 127.0.0.1:6380; RabbitMQ: localhost:5673

## Deneme

Kayıt olun, adres oluşturun, sepete ürün ekleyip sipariş verin. `EV10` örnek kuponu %10 indirim verir; başlangıç limiti 100, son tarihi 01.01.2030 UTC'dir. Yönetici siparişi Onaylandı → Hazırlanıyor → Kargoda → Teslim edildi şeklinde ilerletir. Created/Approved/Preparing iptal edilebilir. 50.000 TL üzerindeki indirimli toplamla ödeme reddini deneyebilirsiniz.

Silme işlemleri geçmişi korumak için pasifleştirmedir; aktif ürünü olan kategori silinemez. Görsel formu kaydedilmiş ürünün düzenleme ekranındadır. PNG/JPEG/WebP, en fazla 5 MB kabul edilir; dosyalar yerel `wwwroot/uploads/products` dizinindedir ve Git'e eklenmez. Adet/torba/kutu tam sayıdır; metre/metrekare/litre/kg kesirli olabilir.

## Kontrol ve öğrenme

`dotnet test YapiMarket.slnx` ile testleri çalıştırabilirsiniz. Ayrıntılı açıklama: [Öğrenme rehberi](docs/OGRENME_REHBERI.md). Gerçek servis kontrolleri: [Doğrulama notları](docs/DOGRULAMA.md).

## Sınırlar

Eğitim prototipidir: gerçek ödeme/iade/kargo, e-posta doğrulama/şifre sıfırlama, merkezi görsel deposu ve kapsamlı yük/güvenlik testi yoktur. Canlı sayaç kişi sayısı değil, bu sunucuya bağlı giriş yapmış sekme sayısıdır. SignalR kaçırılsa da sipariş SQL'de kalır. Redis sepetin asıl deposudur; veri kaybında SQL sepet yedeği yoktur. Redis yokken katalog SQL'den devam eder, sepet 503 döner. RabbitMQ kesintisinde Outbox teslimi bekler. Bütün sistemleri kapsayan tek atomik transaction bulunmaz.
