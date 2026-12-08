# YapıMarket Projesini Anlama Rehberi

6 Aralık 2026 - Uygulamanın mevcut sürümü üzerinden hazırlanmıştır.

Bu rehber kodu ilk defa inceleyen biri için yazıldı. Önce mağazada yapılan işlemleri, sonra bu işlemlerin kodda ve veritabanında nasıl gerçekleştiğini açıklıyor. Dosya yolları YapıMarket klasörüne göredir. En sonda çalışma sırası, deneme senaryoları ve sunumda karşılaşabileceğin sorular var.

## 1. Ortaya çıkan uygulama ne yapıyor?

YapıMarket, yapı malzemeleri ve evde günlük tamirat ürünleri satan örnek bir mağaza. Müşteri ürünleri araştırıyor, sepete ekliyor, adresini seçiyor ve sipariş veriyor. Yönetici ürünleri, kategorileri ve siparişlerin sonraki durumlarını yönetiyor. Ödeme, gerçek banka bağlantısı olmadan başarılı veya başarısız kabul ediliyor.

Başlangıçta bulunan 32 ürün korunarak 16 ürün daha eklendi. Toplam 48 örnek ürün, 9 kategori var. Çimento ve zemin ürünlerinin yanında boya rulosu, fırça, maskeleme bandı, kapı altı rüzgarlık, pencere yalıtım bandı, pense, vida-dübel seti, çoklu priz, pil ve duş hortumu bulunuyor. Fiyatlar ticari fiyat teklifi değildir. Görsellerin bir bölümü mağaza için hazırlanmış temsili çizimlerdir.

Üç kullanım şekli var. Misafir katalogdan ürün seçip sepet oluşturabilir. Giriş yapan müşteri adres, sipariş, favori ve yorum işlemlerini yapabilir. Admin rolündeki kullanıcı ayrıca yönetim paneline erişir. Bir butonun ekranda gizlenmesi tek başına güvenlik sağlamaz; rol ve sahiplik kontrolleri sunucuda da yapılır.

Bu projede MVC, veritabanı, cache, kimlik doğrulama, mesaj kuyruğu, Saga, Outbox, canlı bildirim ve test aynı örnekte bir araya geliyor. Hepsini tek seferde ezberlemek yerine önce bir ürünün listelenmesini, ardından bir siparişin yolculuğunu takip etmek daha anlaşılırdır.

## 2. Ekranlar ve hangi iş için kullanıldıkları

| Ekran | Adres | Ne yapılır? |
| --- | --- | --- |
| Ana sayfa | / | Kategoriler ve yeni ürünler görülür. |
| Katalog | /Products | İsim, kategori, fiyat filtresi ve sıralama kullanılır. |
| Ürün detayı | /Products/Details/{id} | Görsel, açıklama, stok, ilgili ürünler ve yorumlar görülür. |
| Üyelik | /Account/Register ve /Account/Login | Hesap açılır ve oturum başlatılır. |
| Profil | /Account/Profile | Kendi hesap bilgileri düzenlenir. |
| Adresler | /Addresses | Kişisel teslimat adresleri yönetilir. |
| Sepet | /Cart | Miktarlar, toplam ve kupon kontrol edilir. |
| Checkout | /Orders/Checkout | Adres seçilip sipariş gönderilir. |
| Siparişler | /Orders | Kendi sipariş geçmişi görüntülenir. |
| Favoriler | /Community/Favorites | Kaydedilen ürünler görülür. |
| Yönetim | /Admin | Günlük özet ve yönetim bağlantıları açılır. |
| Yönetim listeleri | /Admin/Products, /Admin/Categories, /Admin/Orders | Ürün, kategori ve siparişler yönetilir. |

Süslü parantezli {id} gerçek ürün veya sipariş kimliğinin yeridir. Tarayıcı adresine olduğu gibi yazılmaz. Bir ürün kartına veya sipariş bağlantısına tıklamak doğru adresi açar. Sunucunun çalışıyor olması gerekir; sadece Visual Studio'da derleme yapmak siteyi başlatmaz.

## 3. Teknolojiler: hangi ihtiyacı karşılıyorlar?

| Teknoloji | Projedeki görevi |
| --- | --- |
| C# ve .NET 10 | Uygulamanın çalıştığı dil ve platform. |
| ASP.NET Core MVC | HTTP isteğini Controller'a, sonucu Razor ekranına bağlar. |
| Razor / .cshtml | C# verisini HTML içine yerleştirir. |
| EF Core 10.0.13 | C# nesnelerini SQL tablolarına bağlar, sorguları SQL'e çevirir. |
| SQL Server 2022 | Ürün, kullanıcı, adres, sipariş ve Saga durumlarını kalıcı saklar. |
| ASP.NET Core Identity | Kullanıcı, parola hash'i, rol ve oturum işlemlerini yönetir. |
| Redis 8 | Sepetleri ve tekrar okunabilen katalog cache'ini tutar. |
| RabbitMQ 4.3.6 | Sipariş adımları arasında mesaj taşır. |
| MassTransit 8.5.8 | Mesaj tüketicileri, Saga, retry ve EF Outbox altyapısını sağlar. |
| SignalR 10 | Açık tarayıcıya stok ve sipariş değişikliği bildirir. |
| xUnit ve Moq | Kuralları test eder; test bağımlılıklarını taklit eder. |
| Docker Compose | SQL Server, Redis ve RabbitMQ'yu birlikte çalıştırır. |

Redis ile RabbitMQ farklıdır: Redis'te sepette hangi ürünün kaç adet olduğu bulunur; RabbitMQ'da hangi sipariş için stok ayrılması gerektiğini söyleyen mesaj bulunur. SignalR da mesaj kuyruğunun yerine geçmez. RabbitMQ sunucudaki iş akışını, SignalR açık tarayıcıyla iletişimi yürütür.

SQL Server sistemin kalıcı iş kayıtlarını tutar. Redis'teki katalog bilgisi SQL'den tekrar üretilebilir. Ancak Redis'teki sepetin SQL'de birebir yedeği yoktur. Bu nedenle sepet ile katalog cache'inin veri kaybı etkisi aynı değildir.

## 4. Bir sayfa açıldığında neler oluyor? MVC örneği

Tarayıcıda /Products açıldığını düşün. Tarayıcı sunucuya bir GET isteği gönderir. ASP.NET Core yönlendirme sistemi bunu ProductsController.Index metoduna bağlar. Controller filtre değerlerini alıp ICatalogService üzerinden ürünleri ister. Infrastructure içindeki CatalogService, EF Core ile SQL Server'a sorgu gönderir. Gelen sonuçlar ekran için hazırlanmış modellere çevrilir. Controller bu modeli Views/Products/Index.cshtml dosyasına verir. Razor HTML üretir ve tarayıcıya döndürür.

```text
Tarayıcı GET /Products
  -> ProductsController
  -> ICatalogService / CatalogService
  -> EF Core -> SQL Server
  -> ekran modeli -> Razor View -> HTML -> tarayıcı
```

Controller, isteğin giriş kapısıdır. View, kullanıcıya görünen HTML'dir. Model sözcüğü bağlama göre farklı nesneleri anlatabilir: Product veritabanına karşılık gelen varlıkken ProductSummary bir ekranın ihtiyaç duyduğu daha küçük veri modelidir. ViewModel ise form/ekranın birden fazla bilgisini birlikte taşıyabilir.

GET veri okuma ve sayfa açma içindir. POST ürün ekleme, adres değiştirme veya sipariş verme gibi veri değiştiren işlemler içindir. POST başarılı olduğunda genellikle başka adrese yönlendirilir. Böylece tarayıcı yenilemesi aynı formu kolayca tekrar göndermez. Siparişte buna ek olarak RequestId ile tekrar oluşturma kontrolü bulunur.

## 5. Dört katman neden var?

Domain, işin temel nesnelerini içerir: Product, Category, Order, Address, Coupon gibi. Bu katman MVC'nin Controller veya EF Core'un DbContext sınıflarını bilmez. Application, kullanım senaryolarının sözleşmelerini ve kuralları içerir: ICartService, IOrderService, OrderRules, CouponPricingService. Infrastructure bu sözleşmeleri SQL, Redis ve RabbitMQ ile gerçekleştirir. Web ise form, Controller, View ve SignalR bağlantılarını içerir.

```text
Web -> Application -> Domain
Infrastructure -> Application ve Domain
Web başlangıcı, Infrastructure uygulamalarını sisteme kaydeder.
```

Örneğin OrdersController SQL sorgusunu doğrudan yazmak yerine IOrderService çağırır. IOrderService bir interface'tir, hangi işlerin yapılabileceğini söyler. OrderService bu interface'in gerçek uygulamasıdır. Dependency Injection, Controller oluşturulurken gerekli nesneyi verir. Program.cs ve Infrastructure/DependencyInjection.cs bu bağlantıların kurulduğu yerlerdir.

AddScoped, aynı istek/iş kapsamı içinde aynı servis örneğini kullanır. DbContext ve sipariş servisi için uygundur. AddSingleton uygulama boyunca aynı örneği kullanır. Redis bağlantı yöneticisi ve aktif bağlantı sayacı buna örnektir. Singleton içine doğrudan Scoped DbContext koymak doğru değildir. OrderRecoveryWorker gerektiğinde yeni bir scope açarak veritabanı servisini alır.

Bu yapı Clean Architecture yaklaşımıyla sorumlulukları ayırır. Her nesne için ayrıca repository oluşturulmadı; Infrastructure servisleri EF Core DbContext'i kullanır. Interface bulunması otomatik olarak bütün kodun test edildiği anlamına da gelmez.

## 6. Temel dosyaları hangi sırayla okumalıyım?

| Dosya veya klasör | Okurken takip edeceğin konu |
| --- | --- |
| Web/Program.cs | Servis kayıtları, uygulamanın başlangıcı ve istek sırası. |
| Domain/Entities/Product.cs | Ürün hangi alanlardan oluşuyor? |
| Infrastructure/Persistence/YapiMarketDbContext.cs | Tablolar ve ilişkiler nasıl tanımlı? |
| Web/Controllers/ProductsController.cs | Katalog isteği nasıl karşılanıyor? |
| Infrastructure/Persistence/CatalogService.cs | Filtreler SQL sorgusuna nasıl ekleniyor? |
| Infrastructure/Cart/RedisCartService.cs | Sepet Redis'te nasıl tutuluyor? |
| Web/Models/CartIdentity.cs | Misafir ve giriş yapan sepeti nasıl ayrılıyor? |
| Infrastructure/Orders/OrderService.cs | Sipariş ilk kez nasıl kaydediliyor? |
| Infrastructure/Orders/OrderState.cs | Saga hangi adıma karar veriyor? |
| Infrastructure/Orders/OrderConsumers.cs | Stok, ödeme ve tamamlama ne yapıyor? |
| Web/Realtime/NotificationHub.cs | Bildirim kime gönderiliyor? |
| Web/wwwroot/js/notifications.js | Tarayıcı bildirime nasıl tepki veriyor? |
| tests/YapiMarket.Tests | Hangi kurallar otomatik doğrulanıyor? |

Tablodaki Web, Infrastructure ve benzeri adlar src altındaki YapiMarket.Web, YapiMarket.Infrastructure projelerinin kısaltmasıdır. Bir metotta await gördüğünde, dış işlemin bitmesi beklenirken iş parçacığının gereksiz yere tutulmaması hedeflenir. Bu işlem kendiliğinden yeni bir iş akışı veya RabbitMQ mesajı oluşturmaz.

## 7. Veritabanını anlamak

| Kayıt | Neden var? |
| --- | --- |
| Categories / Products / ProductImages | Katalog, satış birimi, stok ve birden çok görsel. |
| AspNetUsers / Roles ve Identity tabloları | Hesap, rol ve oturum altyapısı. |
| Addresses | Kullanıcıya ait teslimat adresleri. |
| Orders / OrderItems | Sipariş başlığı, tutarlar ve sipariş anındaki ürün bilgileri. |
| OrderStates | Saga'nın o sipariş için bulunduğu teknik durum. |
| CatalogRevisions | Katalog cache anahtarının güncel sürümü. |
| Notifications | Siparişle ilgili kalıcı bildirim kaydı. |
| Favorites / Reviews | Kullanıcının favorileri, ürün puanı ve yorumu. |
| Coupons | Kod, indirim, son tarih ve kullanım sayısı. |
| OutboxMessage / OutboxState / InboxState | Mesajların güvenilir teslimi ve tüketim takibi. |

Bir kategorinin birçok ürünü, bir ürünün birçok görseli bulunabilir. Bir siparişin birçok satırı vardır. Sipariş satırı ürün adı ve fiyatını ayrıca saklar. Bu nedenle yarın ürünün adı veya fiyatı değişse de eski siparişin içeriği değişmez. Adres de siparişe metin olarak kopyalanır; kullanıcı adres defterini değiştirdiğinde eski siparişin teslimat bilgisi korunur.

Sku ürünün mağazadaki benzersiz stok kodudur. Id ise veritabanı kimliğidir. Para decimal(18,2), miktarlar decimal(18,3) olarak tutulur. Fiyat için float/double kullanmak ondalıklı para hesaplarında istenmeyen ikili sayı yuvarlamaları doğurabilir. decimal bu hesap için uygundur; yine de indirim ve satır tutarında açık yuvarlama kuralı gerekir.

RowVersion, kaydın başka bir işlem tarafından değiştirilmesini fark etmek için SQL Server'ın ürettiği değerdir. Kullanıcıya görünen tarih değildir. Stok ve sipariş güncellemelerinde çakışmaların sessizce birbirini ezmesini önlemeye yardımcı olur. Tek başına bütün eşzamanlılık sorunlarını çözmez; transaction ve retry ile birlikte değerlendirilir.

## 8. EF Core, migration ve başlangıç verisi

DbContext, veritabanı ile çalışılan oturumdur. DbSet<Product>, ürünler üzerinde sorgu oluşturmayı sağlar. LINQ'te Where filtreler, OrderBy sıralar, Skip/Take sayfalar. ToListAsync gibi bir sonuç alma çağrısında sorgu veritabanında çalışır. Bu projede katalog filtresi bütün ürünleri belleğe çekip sonra elemek yerine SQL tarafında uygulanır.

AsNoTracking, sadece gösterilecek sonuçların değişiklik takibine alınmamasıdır. Include, ilgili kategori/görsel gibi ilişkileri sorguya dahil eder. Add yeni kayıt ekleme niyetini, SaveChangesAsync değişikliklerin SQL'e gönderilmesini belirtir. Birden fazla kayıt tek iş olarak kaydedilecekse transaction kullanılır: commit işlemi kalıcılaştırır, hata halinde rollback o transaction içindeki SQL değişikliklerini geri alır.

Migration, modeldeki şema değişikliğinin sürümlü tarifidir. Bu projede InitialCatalog, AddIdentity, AddAddresses ve OrdersAndCommunity migration'ları var. Add-Migration oluşturmak ile database update uygulamak aynı şey değildir. İlk işlem değişikliğin dosyasını üretir; ikincisi veritabanını o şemaya getirir. Uygulama açılışındaki seeder migration yerine geçmez.

CatalogSeeder geliştirme ortamında örnek ürünleri ekler. Stok kodu mevcutsa ürünün fiyatını/stoğunu sıfırlamaz. Kategori adı değiştirildiğinde başlangıç kategorisini yeniden oluşturmamak için örnek ürün bağlantıları da dikkate alınır. Bu seeder tek yerel geliştirme uygulamasıyla kullanım içindir. Üretimde örnek veri ve çoklu sunucu başlangıcı ayrı planlanmalıdır.

## 9. Üyelik ve güvenlik nasıl çalışıyor?

Kayıtta Identity kullanılır; parola düz metin kaydedilmez. Identity salt içeren parola hash'i saklar ve girişte doğrular. Yeni kayıt her zaman Customer rolündedir. Formdan Admin seçtiren bir alan bulunmaz. Yerel yönetici, Development ortamında User Secrets'taki ayarlar üzerinden hesap yoksa oluşturulur. Mevcut sıradan hesap açılışta kendiliğinden yöneticiye çevrilmez.

Başarılı girişten sonra tarayıcıya korunan bir oturum cookie'si gönderilir. Sonraki isteklerde sunucu bu oturumdan kullanıcı kimliğini ve rollerini bulur. Kullanıcı kimliğini formdaki gizli input'tan almak yerine NameIdentifier claim'inden alıyoruz. Çünkü tarayıcıdaki input değiştirilebilir. Kullanıcı adı/e-posta ile gerçek sistem kimliği aynı kavram değildir.

[Authorize] giriş gerektirir. [Authorize(Roles = Admin)] ayrıca yönetici rolü ister. Adres ve sipariş sorgusunda Id yanında UserId de kontrol edilir. Böylece başkasının sipariş kimliğini URL'ye yazmak o siparişi açmaz; bulunamadı yanıtı döner. POST formları anti-forgery token ile korunur. Bu token kullanıcının gerçek oturumuna bağlı form isteğini doğrulamada kullanılır; yetki kontrolünün yerine geçmez.

Razor yorum metnini normal biçimde HTML-encode eder. İstemciden gelen fiyat ve kullanıcı kimliği iş kuralının kaynağı yapılmaz. Giriş dönüş adresleri yerel adresle sınırlandırılır. Beş yanlış şifrede beş dakikalık kilit vardır. Buna rağmen üretim için e-posta doğrulama, şifre sıfırlama, daha kapsamlı hız sınırlama ve güvenlik değerlendirmesi ayrıca gerekir.

## 10. Türkiye il ve ilçe seçimi

Adres formunda il bir select alanıdır. İl değişince address-locations.js, uygulamanın /Addresses/Districts adresini çağırır. Sunucu seçilen ile ait ilçeleri yerel JSON listesinden döndürür. İl değişirken eski ilçe temizlenir; böylece İstanbul seçiliyken Ankara ilçesinin formda kalması önlenir.

81 il ve 973 ilçelik liste 6 Aralık 2026'da alınan bir yerel anlık görüntüdür. Kaynak ve lisans Infrastructure/Locations/NOTICE.txt içindedir. Her adres ekranında dış bir siteye bağlantı kurulmaz. İnternet kesilse de yerel uygulama ve veritabanı çalışıyorsa liste açılır. İdari değişiklik olduğunda veri dosyasının ayrıca güncellenmesi gerekir.

Sunucu da il-ilçe eşleşmesini doğrular. Sadece JavaScript ile sınırlasaydık kullanıcı isteği değiştirerek geçersiz değer gönderebilirdi. Düzenleme ekranında mevcut ilin ilçeleri sunucuda hazırlanır. Hatalı form yeniden gösterildiğinde seçilen geçerli değerler korunur. Telefon 0 ile başlayan 11 rakam, posta kodu 5 rakamdır. Bunlar biçim doğrulamasıdır; kargo firmasının o adrese teslimat yapacağını garanti etmez.

## 11. Katalog, filtreler ve cache

Katalogda ürün adı araması, kategori, en düşük/en yüksek fiyat ve sıralama birlikte kullanılabilir. Liste 12 ürünlük sayfalara ayrılır. Filtreler GET parametreleri olduğu için sayfa adresi paylaşılabilir; diğer sayfaya geçerken değerler korunur. Aktif olmayan ürün veya kategoriler müşteriye listelenmez.

Ana sayfadaki ürünler ve kategori menüsü sık okunur. Bu iki sonuç Redis'te 15 dakika saklanır. Cache-aside yönteminde önce Redis okunur; kayıt yoksa SQL sorgusu çalışır, sonuç Redis'e yazılır. Redis yoksa katalog SQL'den devam eder. Ürün detayındaki gerçek stok ve checkout kontrolleri cache'e güvenerek yapılmaz.

Anahtar örneği catalog:home:42 veya catalog:categories:42'dir. Sondaki sayı SQL'deki CatalogRevisions.Version değeridir. Yönetici değişiklik yaptığında bu sürüm artırılır ve önceki anahtarlar silinmeye çalışılır. Redis o anda kapalı olsa bile SQL'deki sürüm değişir. Redis geri geldiğinde eski sürümlü anahtar okunmaz. Böylece yalnızca DEL komutuna güvenmekten daha kontrollü bir yenileme sağlanır.

Bu tercih her cache okumasında küçük bir SQL sürüm sorgusu yapar. Yani veritabanına sıfır sorgu hedeflenmiyor; büyük katalog sorgusu azaltılıyor. Transaction sırasında sürüm artırılır. Aynı anda eski sürüme yazan bir okuyucu olsa bile sonraki istek yeni sürümü kullanır; eski anahtar TTL ile biter. Büyük ölçekte cache stampede ve sürüm okuma maliyeti ayrıca iyileştirilebilir.

## 12. Sepet: Redis'te ne tutuluyor?

Giriş yapan kullanıcının sepet anahtarı cart:{userId} biçimindedir. Redis hash içindeki alan ürün kimliği, değer miktarın 1000 katıdır. Örneğin 1,25 metre kablo 1250 olarak tutulur. Lua tarafında tam sayıyla işlem yapmak için bu ölçek kullanılır. SQL miktarı ve ekrandaki miktar yine decimal olarak değerlendirilir.

```text
cart:kullanici-kimligi
  ürün 17 -> 1250   (1,250 metre)
  ürün 23 -> 2000   (2 adet)
```

Fiyat, ürün adı ve stok bu hash'in güvenilir kopyası olarak tutulmaz. Sepet açılırken SQL'deki ürün verisi kullanılır. Yönetici fiyatı değiştirdiyse henüz siparişe dönüşmemiş sepette güncel fiyat görünür. Sipariş verilince ise fiyat snapshot olur. Sepet, stok rezervasyonu değildir; iki müşteri aynı stok için sepet oluşturabilir, son karar sipariş rezervasyonunda verilir.

Ekleme, miktar güncelleme ve üst sınır kontrolü Lua ile Redis üzerinde atomik yapılır. Aynı ürüne iki eşzamanlı ekleme birbirinin sonucunu ezmesin diye sadece uygulamada oku-artır-yaz yapılmaz. Yine de SQL stoku ile Redis işlemi tek transaction değildir; bu yüzden son rezervasyon yeniden kontrol edilir. Adet/torba/kutu tam sayı, diğer birimler en fazla üç ondalık kabul eder.

Sepet ekranını açmak ve değişiklik yapmak 7 günlük TTL'yi yeniler. Sadece menü sayacını görmek bu süreyi yenilemez. Sayaç farklı birimleri toplamamak için toplam metre/adet yerine ürün çeşidi sayısını gösterir. Redis kesintisinde boş sepet uydurulmaz; sepet sayfası açıklamalı 503 döner. Bağlantı zaman aşımında yazmanın sonucu belirsiz olabilir; tekrar eklemeden önce sepeti kontrol etmek gerekir.

## 13. Misafir sepeti ve girişte birleştirme

Misafire rastgele bir sepet kimliği verilir. Bu kimlik Data Protection ile korunmuş cookie'de tutulur; kullanıcı başka birinin kimliğini yazıp kolayca onun sepetini seçemez. Cookie, ürün fiyatını veya yetkiyi taşımaz. Redis'te misafir için ayrı sepet anahtarı kullanılır.

Girişten sonra GuestCartMergeMiddleware, misafir cookie'si varsa iki sepeti birleştirir. Aynı ürün iki tarafta da bulunuyorsa miktarlar toplanır; stok ve birim kuralları uygulanır. Redis Lua işlemi hedefe ekleme ile kaynak miktarı azaltmayı birlikte yapar. Başarıyla aktarılan miktarın tekrar tekrar eklenmesi önlenir.

Aktarılamayan miktar/ürün varsa kaynak tamamen silinmez. Birleştirme sonraki istekte yeniden denenebilir. Redis erişilemiyorsa cookie temizlenmez; kullanıcı sepetinin sessizce kaybolması önlenir. Stok sınırı nedeniyle toplam istenen miktarın hepsi hesaba aktarılamayabilir. Örneğin hesapta 4, misafirde 3 ve stok 5 ise hesap sepeti 7 yapılmaz.

Middleware, Authentication'dan sonra çalışır; çünkü kullanıcının kimliği bilinmelidir. Authorization'dan önce çağrılması, normal giriş sonrası isteklerde sepetin hazır olmasını sağlar. Sipariş oluşturmak için ise giriş yapmak ve kendi adresini seçmek zorunludur.

## 14. Checkout: sipariş ilk kez nasıl oluşuyor?

Checkout ekranı sepetteki güncel ürünleri ve kullanıcının kendi adreslerini gösterir. Formda RequestId adlı rastgele işlem kimliği vardır. POST geldiğinde OrderService önce aynı kullanıcı ve RequestId için sipariş var mı kontrol eder. Varsa yeni kayıt açmak yerine mevcut siparişin kimliğini döndürür. Veritabanında bu ikili için benzersiz indeks de bulunur.

Adresin kullanıcıya ait olduğu, sepetin boş olmadığı, ürünlerin aktif/stok açısından uygun olduğu kontrol edilir. Fiyat tarayıcıdan kabul edilmez. Ürün adı, birim, birim fiyat, miktar ve satır toplamı sipariş satırına kopyalanır. Alıcı ve adres de kopyalanır. Kupon verilmişse kod normalize edilir, geçerlilik ve kullanım sınırı yeniden doğrulanır. Önceden sepette görülen indirim, tek başına hak kazanıldığı anlamına gelmez.

Sipariş Created durumunda SQL'e kaydedilir. Aynı işlem kapsamında OrderCreated mesajı Outbox'a yazılır. SQL commit tamamlanınca kullanıcı sipariş detayına yönlendirilir; RabbitMQ tarafındaki sonraki adımları bekler. Ekranda kısa süre Oluşturuldu görülmesi hatalı değildir. Siparişin onaylanması ayrı bir mesaj akışıdır.

Serializable transaction, aynı anda yapılan kontrolleri ve değişiklikleri daha sıkı izole etmek için seçildi. Bunun karşılığı kilitlenme ve bekleme maliyetidir. Bu eğitim örneği yüksek trafik için optimize edilmiş değildir. Tek kullanıcı için aynı anda işlenen Created sipariş varsa yeni sipariş başlatılmaz; önce onun sonucu beklenir.

## 15. Burada hangi Saga türünü kullandık?

Orchestration kullandık. Merkezde OrderStateMachine var. Bu makine gelen sonuca göre sıradaki komutu yayınlar. Stok consumer'ı kendi başına ödeme servisine karar vermez; stok sonucunu söyler. Orchestrator ProcessPayment mesajını üretir. Böylece akışın haritası tek yerde okunabilir.

Choreography olsaydı hizmetler olayları dinleyip zinciri birbirinden bağımsız sürdürürdü; bu projedeki gibi merkezi bir akış yöneticisi bulunmazdı. RabbitMQ kullanılması tek başına choreography demek değildir. Burada yaklaşımı belirleyen, sıradaki adıma OrderStateMachine'in karar vermesidir.

Saga, SQL + Redis + mesaj kuyruğunu tek büyük veritabanı transaction'ına sokmaz. Her adım kendi işini yapar, sonucunu bildirir. Başarısızlıkta daha önce yapılmış iş için telafi çalıştırılır. Ödeme reddedildikten sonra stok miktarını geri artırmak bir telafidir. Önceki transaction'ı zaman içinde geri sarmak değildir.

Tüketiciler aynı Web uygulamasında çalışıyor. Yine de mesajlar RabbitMQ üzerinden taşınıyor ve Saga durumu SQL'de saklanıyor. Bu düzen ayrı dağıtım yapılan gerçek mikroservis mimarisiyle aynı işletim yapısına sahip değildir; orchestration mantığını öğretmek için tek çözümde uygulanmıştır.

## 16. Saga durumları ve iki örnek akış

```text
OrderCreated -> Reserving
  stok uygun -> Paying
    ödeme başarılı -> Completing -> Approved
    ödeme reddi -> Compensating
      stok iade edildi -> Completing -> Failed
  stok yetersiz -> Completing -> Failed
```

| Teknik durum | Beklediği sonuç | Sonraki işlem |
| --- | --- | --- |
| Reserving | StockReserved veya StockRejected | Ödeme başlat ya da başarısız bitir. |
| Paying | PaymentApproved veya PaymentDeclined | Başarıyla bitir ya da stok telafisi iste. |
| Compensating | StockReleased | Siparişi başarısız tamamla. |
| Completing | OrderCompleted | Approved veya Failed durumuna geç. |
| Approved / Failed | Akışın nihai kaydı | Tamamlanmış Saga SQL'de kalır. |

Başarılı örnek: 2 ürünün birim fiyatı 100 TL, stok 100 olsun. EV10 ile sipariş 180 TL olur. Rezervasyon stoku 98'e indirir. 180 TL eşik altında olduğu için ödeme başarılıdır. Sepet kontrol edilip temizlenir, sipariş Approved olur ve bildirim gönderilir. Bu yol gerçek servislerle denendi.

Başarısız örnek: birimi 1000 TL olan üründen 51 tane alınırsa toplam 51.000 TL'dir. Stok önce ayrılır. Ödeme simülasyonu reddeder. ReleaseStockConsumer stokları geri artırır; sipariş Failed olur. Başarısız siparişin sepeti korunur, kupon kullanımı ayrılmışsa geri bırakılır. Bu yol da SQL ve Saga durumu kontrol edilerek denendi.

Stok rezervasyonu sırasında bir ürün bile yetersizse hiçbir ürünün stoğu kısmen düşürülmez. Önce bütün satırlar kontrol edilir. Bu durumda ödeme çalıştırılmaz. Eşzamanlı siparişlerde RowVersion ve transaction/consumer retry devreye girer. Mesajın CorrelationId değeri sipariş kimliğidir; makine doğru siparişin durumunu bu anahtarla bulur.

## 17. Sipariş durumu ile Saga durumu aynı mı?

Hayır. Order.Status müşterinin gördüğü iş durumudur. OrderState.CurrentState mesaj iş akışının teknik durumudur. Bir sipariş ödeme akışı sürerken Created olabilir; aynı sırada Saga Paying durumunda olabilir. Ödeme tamamlandığında sipariş Approved, Saga da Approved olur. Sonradan yönetici siparişi Preparing yaptığında ödeme Saga'sı yeniden başlamaz.

```text
Müşterinin gördüğü normal yol:
Created -> Approved -> Preparing -> Shipped -> Delivered

Ödeme/stok sorunu: Created -> Failed
Kargodan önce iptal: Created / Approved / Preparing -> Cancelled
```

Yönetici normal ilerlemeyi atlayamaz: Approved'dan doğrudan Delivered'a geçiş reddedilir. Shipped veya Delivered sipariş müşteri tarafından iptal edilemez. İptal edilebilen siparişte ayrılmış ve henüz bırakılmamış stok geri eklenir. Ödeme başarılıysa Refunded işareti simülasyon olarak ayarlanır. Gerçek banka iade isteği gönderilmez.

StockReserved, StockReleased, PaymentProcessed ve CouponReleased gibi alanlar adımların tekrarında aynı etkinin yeniden yapılmamasına yardımcı olur. Örneğin aynı ReleaseStock mesajının tekrar gelmesi stokları ikinci defa artırmamalıdır. Cancelled siparişe geç gelen ödeme veya rezervasyon mesajları da iptal kontrollerine takılır. Kargo için gerçek taşıyıcı rezervasyonu ve ona ait telafi bu projede yoktur.

## 18. Outbox ve Inbox neden önemli?

Sipariş SQL'e kaydolduktan hemen sonra uygulama kapanır ve RabbitMQ mesajı gönderilemezse ne olur? Outbox olmasaydı sipariş Created kalabilir ve akış hiç başlamayabilirdi. Ters sırada mesaj gönderilip SQL kaydı başarısız olursa bu kez kuyruğa olmayan siparişin mesajı düşebilirdi.

Transactional Outbox, iş kaydı ile gönderilecek mesajı aynı SQL transaction'ında saklar. Arka plandaki teslim mekanizması mesajı RabbitMQ'ya gönderir. RabbitMQ kapalıysa SQL'deki mesaj bekler; bağlantı gelince teslim yeniden denenir. Bu projede hem Web servislerindeki yayınlar için Bus Outbox hem consumer işlemleri için EF Outbox yapılandırıldı.

Mesaj birden fazla kez teslim edilebilir. Consumer Inbox teslim kimliği takibine yardımcı olur; iş kurallarındaki bayraklar da tekrarı güvenli yapmayı destekler. Bu, bütün sistemde mutlak exactly-once garantisi verdiğimiz anlamına gelmez. Özellikle harici bir gerçek ödeme sağlayıcısı eklenirse onun isteğinde de idempotency anahtarı kullanılmalıdır.

Consumer retry aralıkları 500 ms, 1 sn, 2 sn ve 5 sn olarak tanımlıdır. Kalıcı hatalar sonsuza kadar başarıya dönüşmez; hata kuyruklarının izlenmesi gerekir. OrderRecoveryWorker 30 saniyede bir eski Created siparişleri kontrol eder ve mevcut Saga durumuna uygun komutu yeniden yayınlar. Böylece ilerlemeyen iş için ek bir toparlama yolu vardır. Manuel operasyon ve alarm sistemi bunun yerine geçmiş sayılmaz.

Yerel kontrolde RabbitMQ durduruldu, sipariş SQL'de Created ve mesaj Outbox'ta görüldü. RabbitMQ tekrar açılınca akış devam etti. Bu test mesajlaşma kesintisini kapsar; gerçek banka, çok sunuculu ortam veya ağır yük altında bütün hata çeşitlerinin test edildiği anlamına gelmez.

## 19. Sepet neden koşullu temizleniyor?

Kullanıcı sipariş verdiğinde ödeme akışı birkaç saniye sürebilir. Bu sırada başka sekmede sepete yeni ürün eklemiş olabilir. Sipariş tamamlandı diye cart:{userId} anahtarını doğrudan silmek yeni eklenen ürünü de kaybettirirdi.

CompleteOrderConsumer, Redis'teki ürün kimliği/miktar kümesi ile sipariş satırlarını Lua içinde karşılaştırır. Tam eşleşiyorsa o sepet silinir. Fark varsa sepet korunur. Bu tercih, aynı alışveriş sırasında sonradan değiştirilen sepeti korur. Farklıysa sadece sipariş edilen miktarı çıkaran karmaşık bir uzlaştırma yapılmaz; kullanıcı kalan sepeti yeniden kontrol eder.

SQL transaction'ı ile Redis silme tek atomik işlem değildir. Dolayısıyla Outbox'ın sağladığı SQL-mesaj güvenilirliğini Redis yan etkisi için birebir iddia edemeyiz. Redis kesintisinde consumer başarısız olabilir, retry/kurtarma ile tekrar denenir. Ödeme simülasyonu bir kez işaretlendiğinden tekrar çalışmada yeniden ücret alma işlemi yoktur. Üretimde bu sınır için ek uzlaştırma ve kalıcı sepet tasarımı değerlendirilebilir.

## 20. Yönetim paneli ve görsel yükleme

Admin paneli bugünkü sipariş sayısını, iade edilmemiş başarılı ödeme tutarını, son siparişleri ve düşük stokları gösterir. Gün hesabı Türkiye saati için UTC+3'e göre yapılır. Tüm siparişlerin sayısı ile gelir aynı şey değildir: başarısız/iptal sipariş sayı içinde olabilir, gelir hesabına aynı şekilde katılmaz.

Ürün formunda stok kodu, ad, kategori, marka, açıklama, fiyat, stok, düşük stok sınırı ve satış birimi bulunur. Fiyat en fazla iki, stok en fazla üç ondalıklıdır. Tarayıcının number alanı noktayı gönderirken Türkçe gösterim virgül kullanabilir; InvariantDecimalBinder bu değerlerin 123.45 yerine 12345 gibi yanlış yorumlanmasını önler.

Silmek, ürünü IsActive=false yaparak katalogdan kaldırmaktır. Eski sipariş satırları korunur. Aktif ürünü olan kategoriyi silme reddedilir. Açık siparişi bulunan bir ürünün satış birimini değiştirmek de engellenir; aksi halde ayrılan 2 metreyi 2 adet olarak geri koyma gibi bir hata oluşabilir.

Görsel, kaydedilmiş ürünün düzenleme ekranından yüklenir. En fazla 5 MB PNG/JPEG/WebP kabul edilir. Dosya uzantısına körü körüne güvenilmez, başlangıç imzası incelenir. Rastgele dosya adı üretilir; kullanıcının dosya adı disk yolu yapılmaz. SQL kaydı başarısızsa yeni dosya kaldırılır. Bu kontroller tam bir görüntü çözümleme, antivirüs veya içerik denetimi değildir. Üretimde dosya doğrulama ve nesne deposu eklenmelidir.

## 21. SignalR: sayfa yenilenmeden değişiklik

Normal HTTP'de tarayıcı ister, sunucu yanıtlar. SignalR açık bağlantı üzerinden sunucunun tarayıcıya olay göndermesini sağlar. Hub, bu bağlantıların giriş noktasıdır. NotificationHub [Authorize] ile korunur; giriş yapmayan misafir burada canlı bağlantı kurmaz.

Admin kullanıcılar sunucu tarafından admins grubuna alınır. Müşteri bildirimi kullanıcının Identity kimliğine gönderilir. Ürün detayı açan giriş yapmış bağlantı product-{id} grubuna katılır. Tarayıcı istediği için kendini admins grubuna ekleyemez; bu karar sunucudadır.

| Olay | Tarayıcıda sonuç |
| --- | --- |
| OrderChanged | Kişisel mesaj gösterilir; açık olan ilgili sipariş detayı yenilenir. |
| AdminOrderChanged | Yönetici sipariş tablosu sunucudan tekrar alınır. |
| StockChanged | Ürünün güncel stoğu yeniden sorgulanır; sıfırsa ekleme düğmesi kapanır. |
| VisitorCount | Yönetim ekranındaki aktif oturum bağlantısı sayısı güncellenir. |

Stok olayındaki sayıyı doğrudan son gerçek kabul etmek yerine güncel stok endpoint'i okunur; gecikmiş bir olayın ekrana eski stok yazması azaltılır. Bağlantı koparsa istemci yeniden bağlanmayı dener ve ürün grubuna tekrar katılır. Created sipariş ekranında ayrıca üç saniyelik durum sorgusu vardır. Canlı bildirim kaybolsa bile SQL'deki sipariş kaydı kaybolmaz.

Sayaç gerçek kişi sayısı değildir. Aynı kişi iki sekme açarsa iki bağlantı sayılabilir. Sadece bu Web sürecini ve giriş yapmış bağlantıları görür. Çok sunucuda ortak sayaç/backplane olmadan genel ziyaretçi ölçümü sayılmaz. Ekrandaki etiket bu kapsamı açıklar. Bildirimler üst üste ekranı kaplamasın diye aynı anda en fazla üç bildirim gösterilir.

## 22. Favoriler, yorumlar ve kupon

Favori kaydının anahtarı UserId + ProductId'dir. Aynı kullanıcı aynı ürünü bir kez favorileyebilir. Sadece kendi favori listesi sorgulanır. Katalogda pasif olan ürün favori ekranında gösterilmez. Favori, ürünü satın almak veya stok ayırmak anlamına gelmez.

Yorumda kullanıcı ve ürün çifti benzersizdir. Aynı ürüne ikinci yorum yazmak yeni kopya oluşturmak yerine mevcut yorumu günceller. Puan 1-5, metin 3-1000 karakterdir. Yazar adı formdan kabul edilmez; hesaptan okunur. Ortalama puan o ürünün yorumlarından hesaplanır. Satın almış olma zorunluluğu, moderasyon ve uygunsuz içerik incelemesi eklenmedi.

Kuponda kod, yüzde, aktiflik, son tarih, kullanım limiti ve kullanılmış sayı var. Sepetteki kupon görünümü ön kontroldür. Sipariş transaction'ında kurallar yeniden kontrol edilir ve kullanım ayrılır. Sipariş başarısız veya iptal olursa kullanım bir kez geri bırakılır. Böylece başarısız deneme kuponu gereksiz tüketmez.

EV10 örnek kodu %10 indirim verir. 123,45 TL'nin %10'u 12,345 TL'dir; AwayFromZero kuralıyla 12,35 TL'ye yuvarlanır. 50.000 TL ödeme sınırı indirimden sonraki toplam içindir. Kupon cookie'sinde kodun bulunması güvenlik sorunu oluşturmaz; cookie içindeki kod indirim yüzdesi veya geçerliliğin kaynağı değildir. Yönetim panelinde kupon CRUD ekranı bu sürümde bulunmaz, başlangıç kuponu seed edilir.

## 23. Testleri nasıl okumalıyım?

Unit test küçük bir kuralı çevresinden ayırarak doğrular. OrderRulesTests ödeme eşiği, hangi durumda iptal yapılacağı ve geçerli durum ilerlemesini kontrol eder. Theory ve InlineData aynı test kodunu farklı girdilerle çalıştırır. Örneğin 50.000 TL başarılı, 50.000,01 TL başarısız olmalıdır. Sınırdaki iki değeri denemek sadece 100 TL'yi denemekten daha anlamlıdır.

CouponTests içinde Moq ile ICouponLookup taklit edilir. Setup, EV10 sorulduğunda hangi kuponun döneceğini tanımlar. ReturnsAsync asenkron sonucu sağlar. lookup.Object gerçek servise verilecek taklit nesnedir. Assert.True/False/Equal sonuçları doğrular. Verify ve Times.Once/Never, bağımlılığın çağrılıp çağrılmadığını doğrular.

```csharp
var lookup = new Mock<ICouponLookup>();
lookup.Setup(x => x.FindAsync("EV10"))
    .ReturnsAsync(new Coupon {
        Code = "EV10", Percentage = 10, UsageLimit = 10,
        ValidUntilUtc = now.AddDays(1)
    });
var result = await new CouponPricingService(lookup.Object)
    .QuoteAsync(" ev10 ", 123.45m, now);
Assert.Equal(12.35m, result.Discount);
lookup.Verify(x => x.FindAsync("EV10"), Times.Once);
```

Testte zamanı sabit vermek önemlidir. DateTime.UtcNow'a bağlı bir test yarın başka sonuç verebilir. Burada sabit zamanla son tarihi geçmiş/aktif olmayan/limiti dolmuş kuponlar denendi. Toplam 26 vaka geçti. Bu sayı tüm satırların test edildiğini veya %100 kapsama olduğunu göstermez; kapsam ölçümü yapılmadı.

Buna ek olarak gerçek SQL Server, Redis, RabbitMQ ve Chrome ile entegrasyon kontrolleri yapıldı. Unit testler hızlı kural kontrolüdür; entegrasyon kontrolleri ise EF sorgusunun, mesaj akışının ve tarayıcının gerçekten çalıştığını gösterir. Favori sorgusunda Include yerleşimi nedeniyle çıkan bir sorun bu gerçek ekran kontrolünde bulunup düzeltildi. İki test türü birbirini tamamlar.

## 24. Gerçek servislerle doğrulanan işlemler

Derleme uyarısız tamamlandı; 26 birim testi geçti. Katalog/yönetim ekranları, kayıt ve misafir sepetinin hesaba aktarılması kontrol edildi. Adres, favori, yorum ve kupon akışları kullanıldı. 180 TL'lik indirimli siparişin onaylandığı, stoğun 100'den 98'e indiği ve sepetin temizlendiği SQL üzerinden doğrulandı. Aynı RequestId tekrar gönderildiğinde ikinci sipariş açılmadı.

51.000 TL siparişte ödeme reddi, Saga Failed durumu ve stok iadesi doğrulandı. Onaylı sipariş iptal edilince stok geri geldi. Yönetici Hazırlanıyor, Kargoda ve Teslim edildi adımlarını ilerletti; teslim edilmiş siparişin iptal isteği reddedildi. Başka hesaptan sipariş okuma ve Customer ile Admin ekranına erişim engeli kontrol edildi.

Görsel yüklemede geçerli küçük PNG kabul edildi, PNG adı verilmiş metin reddedildi ve yüklenen dosya HTTP ile açıldı. Ondalıklı fiyat 123,45 TL olarak kaydedildi. Kategori güncellemesinden sonra önbellekteki menü yenilendi. RabbitMQ durdurularak Created sipariş ve Outbox mesajı görüldü; servis açılınca akışın devam ettiği kontrol edildi. Beklerken stok sıfırlanınca ödeme çalışmadan stok reddi oluştu.

Tarayıcıda yönetici listesinin ve stok etiketinin canlı yenilenmesi, stok sıfırken düğmenin kapanması ve müşteriye kişisel iptal bildirimi kontrol edildi. Bunlar yerel geliştirme kontrolleridir. Otomatik geçici test ürünleri/hesabı/siparişleri temizlendi; asıl katalog ve kullanıcı verileri korunur. Güncel ayrıntılar docs/DOGRULAMA.md içindedir.

## 25. Uygulamayı açmak, kapatmak ve hata ayırmak

Günlük kullanımda önce Docker Desktop açık olmalıdır. YapiMarket klasöründe docker compose up -d çalıştırılır. Ardından dotnet run --project src/YapiMarket.Web --launch-profile http ile Web süreci başlatılır. Tarayıcıda http://localhost:5191 açılır. Visual Studio'da başlangıç projesi YapiMarket.Web seçilerek de çalıştırılabilir.

İlk kurulumda .env ve User Secrets hazırlanmalı, paketler ve yerel EF aracı restore edilmeli, migration uygulanmalıdır. Tam komutlar README.md içindedir. Parolaları rapora veya Git'e yazmıyoruz. Docker Compose .env okur; ASP.NET Core User Secrets okur. İkisinin parolasının uyuşması gerekir. SQL ve Rabbit veri volume'ları ilk kurulumdaki kimlik bilgilerini koruyabilir; sadece .env değiştirmek mevcut veritabanı parolasını kendiliğinden değiştirmez.

| Belirti | İlk kontrol |
| --- | --- |
| Siteye ulaşılamıyor | Web çalışıyor mu? Konsoldaki port 5191 mi? |
| Address already in use | Aynı portta ikinci Web uygulaması mı açıldı? |
| SQL bağlantısı hatası | Docker SQL sağlıklı mı, User Secrets parolası doğru mu? |
| Sepet 503 | Redis container'ı ve 6380 bağlantısı çalışıyor mu? |
| Sipariş Created'da bekliyor | RabbitMQ, uygulama konsolu ve mesaj hata kuyrukları. |
| Migration adı kullanılıyor | Aynı migration'ı yeniden oluşturmadan mevcut dosyayı/şemayı incele. |
| Admin açılmıyor | Doğru yönetici hesabıyla giriş ve Admin rolü. |
| Canlı stok yenilenmiyor | Giriş yapıldı mı, SignalR bağlantısı kuruldu mu? |

dotnet build sadece derler; çalıştırmayı garanti etmez. dotnet test testleri çalıştırır. docker compose stop servisleri durdurur, normalde verilerini silmez. Volume silme komutları veritabanını/sepeti kaybettirebilir; sıradan kapatma için gerekli değildir. Önemli veriler için Docker volume kullanmak tek başına yedekleme değildir.

## 26. Öğrenmek için önerilen uygulamalı sıra

Birinci turda misafir olarak üç farklı kategoride ürüne bak. /Products?sort=price-asc gibi bir filtre adresini incele. Bir ürünün Product nesnesi, ProductSummary modeli ve .cshtml görünümü arasındaki ilişkiyi bul. Bu turda Saga dosyalarını okumak zorunda değilsin.

İkinci turda kayıt ol, bir adres ekle ve il değişince ilçenin nasıl değiştiğini izle. AddressesController ile AddressService içinde UserId filtresini bul. Sepete 1 adet ve 1,25 metre gibi farklı birimli ürünler ekleyerek neden miktar türünün decimal olduğunu açıkla. Menüde neden ürün çeşidi sayısı olduğunu kontrol et.

Üçüncü turda uygun tutarlı bir sipariş ver. OrderService içinde snapshot alanlarını, OrderCreated mesajını, OrderStateMachine içindeki Reserving/Paying geçişlerini ve consumer sınıflarını sırayla takip et. Bir sayfaya şu cümleyi kendi kelimelerinle yaz: 'Stok consumer'ı başarılı olunca sonucu bildirir; sonraki adımı orchestrator seçer.'

Dördüncü turda 50.000 TL üzeri siparişle ödeme reddini dene. Önceki stok ile son stok aynı mı bak. Yönetici ve müşteri için iki ayrı tarayıcı/özel pencere kullan; tek tarayıcının normal sekmeleri aynı oturumu paylaşabilir. Son turda bir testi değiştir, yanlış beklentide kırıldığını ve doğru beklentide geçtiğini gör. Böylece yeşil testin neyi kanıtladığını daha iyi anlarsın.

## 27. Sunum için kısa gösterim planı

İlk olarak mağazayı, günlük ürünleri, filtreyi ve ürün detayını göster. Ardından 'Bu veriler SQL Server'da; ana sayfa ve kategori menüsü Redis'te cache ediliyor' diye açıkla. Bir kullanıcıyla giriş yapıp adres listesini ve il/ilçe seçimini göster. Sepet verisinin Redis'te, siparişin SQL'de tutulduğunu ayır.

EV10 ile bir sipariş oluştur. Kısa bekleme sonrasında Onaylandı durumunu göster. İkinci pencerede yönetici sipariş listesinin yenilenmesini ve stok değişimini göster. Sonra yönetici durumunu Hazırlanıyor yap. Ayrı bir siparişle iptal ve stok iadesini göster; tek siparişi hem teslim edip hem iptal etmeye çalışma.

Ödeme reddi için yeterli stoklu, toplamı 50.000 TL üzeri bir sipariş kullan. Önce stoğu not al, başarısızlıktan sonra geri geldiğini göster. En son 26 testin yeşil sonucunu ve katmanları göster. Gerçek banka veya kargo entegrasyonu varmış gibi anlatma; simülasyon olduğunu açıkça söyle. RabbitMQ kesinti gösterimini canlı sunumda yapacaksan zaman ve geri açma adımını önceden prova et.

## 28. Sorulabilecek sorular ve açıklamalı cevaplar

### Neden MVC seçtin?

Ödevde kullanıcı arayüzünü sunucu tarafında geliştirmek ve form işlemlerini öğrenmek için kullandım. Controller istekleri karşılıyor, servisler işi yapıyor, Razor ekranı üretiyor. Aynı kullanıcı arayüzü için ayrıca SPA ve token tabanlı bir istemci kurmak gerekmedi. Bu seçim MVC'nin her projede en iyi seçenek olduğu anlamına gelmez.

### Neden SQL ve Redis'i birlikte kullanıyorsun?

Sipariş ve ürün gibi kalıcı ilişkisel kayıtlar SQL'de. Sepet ve yeniden üretilebilen katalog cache'i Redis'te. Redis sepeti hızlı ve TTL ile süreli tutmayı sağlıyor. Siparişin güvenilir kaynağı Redis değil SQL. Cache ile sepet aynı kayıp riskine sahip değil.

### Sepete ekleyince stok neden azalmıyor?

Sepet kullanıcı niyetini gösteriyor. Stok azaltmayı sipariş rezervasyonunda yapıyorum. Yoksa alışverişini tamamlamayan herkes stoğu süresiz tutabilirdi. Sepette stok sınırı kontrol edilse de sipariş anında yeniden doğrulama zorunlu.

### Aynı anda iki kişi son ürünü alırsa?

Sepete ikisi de koymuş olabilir. Rezervasyon tüketicisi stokları SQL'de yeniden kontrol ediyor; Product RowVersion ve transaction eşzamanlı güncellemelerde çakışmayı fark etmeye yardımcı oluyor. Başarısız iş tekrar deneniyor veya stok reddiyle sonuçlanıyor. Bunu yalnızca tarayıcıdaki max alanına bırakmıyorum. Büyük yükte kilit/deadlock ve retry davranışı ayrıca test edilmelidir.

### Neden choreography değil orchestration?

Akışa OrderStateMachine karar veriyor. Stok/ödeme consumer'ları sonuç bildiriyor, merkezi makine sıradaki komutu yayınlıyor. Böylece telafi yolu tek yerde görülebiliyor. RabbitMQ kullanmak yaklaşımı tek başına belirlemiyor.

### Stok iadesi rollback mi?

Saga açısından compensation. Önceki adım kendi transaction'ını tamamladı. Daha sonra yeni bir işlem stok miktarını geri artırıyor. SQL rollback yalnızca hâlâ açık olan ilgili SQL transaction'ındaki değişiklikleri geri alır; günler önce tamamlanmış başka hizmet işlemini geri sarmaz.

### Neden hem Order hem OrderState var?

Order müşteri ve yöneticinin iş kaydı. OrderState orchestration'ın teknik ilerlemesi. Sipariş Preparing olduğunda ödeme akışını yeniden başlatmak istemiyoruz. Bu nedenle yaşam döngüleri ayrı tutuluyor.

### Mesaj iki kez gelirse ne olur?

Inbox teslim takibine, iş bayrakları idempotent davranışa yardımcı olur. Örneğin StockReleased zaten true ise tekrar stok eklemiyorum. Mesaj sisteminde birden fazla teslimi mümkün kabul ediyorum. Her dış yan etkinin kendisi de tekrar güvenli tasarlanmalı.

### Outbox olmazsa hangi hata çıkar?

Sipariş kaydıyla mesaj gönderimi arasında kopma olabilir. Outbox iş kaydı ile mesajı SQL'e birlikte yazar; teslimi sonradan tamamlar. RabbitMQ kapalıyken sipariş kaybolmaz ama anında tamamlanması da beklenmez.

### SignalR kapalı olursa sipariş kaybolur mu?

Hayır, SignalR ekrandaki bildirimi taşıyor. Sipariş SQL'de. Geçmiş veya detay sayfası tekrar açıldığında gerçek durum okunur. Created detayında kısa aralıkla durum sorgusu da var. Bildirim almakla işin başarıyla commit edilmesini aynı şey saymıyorum.

### Bir müşteri başka müşterinin adresini kullanabilir mi?

Checkout adresi seçerken adres Id ve oturumdaki UserId birlikte sorgulanıyor. Gizli input veya URL değiştirmek yeterli değil. Aynı sahiplik yaklaşımı sipariş detayında da var.

### Ürün fiyatı değişince eski sipariş değişir mi?

Hayır. Sipariş satırında ad, birim, birim fiyat, miktar ve tutar kopyası var. Adresin de kopyası var. Güncel ürün tablosundan geçmiş sipariş fiyatını tekrar hesaplamıyorum.

### Redis kapalıyken mağaza çalışır mı?

Katalog cache'i SQL'den yeniden okunabildiği için ürünlere bakılabilir. Sepet ise Redis'te saklandığından 503 açıklaması verir; boşmuş gibi gösterilmez. Bu ayrımı kullanıcıya açık tutmak veri kaybı izlenimini azaltır.

### Cache'i neden sürümlüyorsun?

Sadece Redis anahtarını silmeye çalışırsam Redis kesintisinde eski veri kalabilir. SQL'deki sürüm numarası değiştiğinde eski cache anahtarına dönmüyorum. Bunun bedeli sürümü okumak için küçük bir SQL sorgusu; bu tasarımda kabul edildi.

### Testlerde Moq neyi taklit ediyor?

Kupon aramasını yapan ICouponLookup'ı. Test SQL'e bağlanmadan istediğim kuponu döndürüyorum. Kuponun kod normalizasyonu, indirim yuvarlaması ve geçersizliği test ediliyor. Gerçek SQL/RabbitMQ davranışı için ayrıca entegrasyon kontrolü yaptım.

### Neden silme yerine pasifleştirme?

Ürünün geçmiş siparişlerle ilişkili anlamını korumak için. IsActive=false yeni alışverişte görünmesini engelliyor. Bunun karşılığında yönetim sorguları aktif/pasif ayrımını bilinçli yapmalı. Görsel dosyasını silmek ayrı bir yaşam döngüsü işi.

### Bu proje üretime hazır mı?

Eğitim ödevinin işlevlerini gösteren yerel bir prototip. Gerçek ödeme/kargo, e-posta akışları, yedekleme/izleme, yüksek yükte eşzamanlılık, dosya güvenliği ve çoklu sunucu tasarımı üretim için ayrıca yapılmalı. Derlemenin ve 26 testin geçmesi bu çalışmaların yerini tutmuyor.

## 29. Sonradan geliştirilebilecek yerler

İlk geliştirme alanı gerçek ödeme sağlayıcısıdır: sağlayıcı idempotency anahtarı, callback doğrulaması, geç ödeme sonucu ve gerçek iade durumu ayrı tasarlanmalıdır. Kargoda gerçek gönderi oluşturma/iptal, takip numarası ve teslimat bildirimi eklenebilir. E-posta doğrulama, şifre sıfırlama ve işlem bildirimleri de eksiktir.

İkinci alan işletimdir: SQL/Redis/Rabbit yedekleme ve izleme, hata kuyruğu alarmı, Outbox birikim takibi, kalıcı Data Protection anahtarları, HTTPS, gizli ayar yönetimi ve kullanıcı verisi politikaları gerekir. SignalR çoklu sunucuda backplane veya yönetilen servis ister. Aktif ziyaretçi metriği tek sunucu bağlantı sayısından ayrı düşünülmelidir.

Üçüncü alan deneyim ve testtir: gerçek ürün fotoğrafları, görsel silme/sıralama, admin listelerinde arama/sayfalama, kupon yönetim ekranı, yorum moderasyonu, erişilebilirlik ve daha geniş mobil kontrol eklenebilir. Saga hata yarışları için otomatik entegrasyon paketi, yük testleri ve kod kapsama ölçümü yapılabilir. Bunlar mevcut işlevlerin çalıştığı yerel doğrulamanın kapsamından ayrıdır.

## 30. Kendi kendini kontrol et

Kod açmadan şu beş soruyu anlatabiliyorsan ana akış oturmaya başlamıştır: Bir ürün sayfası SQL'den tarayıcıya nasıl geliyor? Sepet neden sipariş değil? Ödeme reddedilince stok nasıl geri geliyor? RabbitMQ kapalıyken mesaj nerede bekliyor? Bir müşterinin başka müşterinin siparişini okuması nasıl engelleniyor?

Sonra kodu açıp her cevabın bulunduğu dosyayı göster. CatalogService, RedisCartService, OrderStateMachine/consumer'lar, Outbox yapılandırması ve OrderService içindeki UserId filtresi bu soruların karşılıklarıdır. Ezber yerine 'hangi veri nerede, hangi sınıf hangi kararı veriyor, hata olursa ne oluyor?' sorularını takip etmek bu projeyi anlamanın en sağlam yoludur.
