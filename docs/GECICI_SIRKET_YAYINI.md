# Geçici şirket gösterimi

Bu düzen kalıcı hosting değildir. Yerel uygulama, parola korumalı Cloudflare Quick Tunnel üzerinden HTTPS ile gösterilir. Bilgisayarın, Docker'ın ve tünelin açık kalması gerekir. Yeniden açılan Quick Tunnel farklı adres verebilir.

## Erişim ve veri ayrımı

Kullanıcının daha sonraki açık isteğiyle şirket bağlantısındaki ortak giriş penceresi kaldırılmıştır. `Demo:RequireAccessPassword=false` bu kapıyı devre dışı bırakır; varsayılan değer `true` olarak kalır. Demo ortamı ve ayrı veritabanları korunur. Mağazanın müşteri oturumu ve Admin yetkilendirmesi etkilenmez. Bu durumda bağlantıya sahip herkes katalog ve üyelik ekranlarını görebilir.

- `Demo:AccessPassword` tanımlanınca bütün HTTP yolları ortak HTTP Basic erişim kapısından geçer. Kullanıcı adı `demo`, parola dış yapılandırmadan gelir. Bu kapı mağazadaki müşteri/yönetici oturumunun yerine geçmez.
- Uygulama `Production` ortamında çalıştırılır. Yerel tünelden gelen HTTPS bilgisi varsayılan güvenilir proxy sınırlarıyla işlenir. Hata ayrıntıları dışarı açılmaz.
- Şirket gösterimi `YapiMarketCompanyDemo` SQL veritabanını, Redis mantıksal veritabanı 1'i ve RabbitMQ `company-demo` sanal sunucusunu kullanır. Mevcut geliştirme kayıtları üzerinde gösterim yapılmaz.
- `Demo:InitializeDatabase=true` başlangıç verilerini ve ayrı demo yöneticisini oluşturur. Bu seçenek yalnızca SQL veritabanının adı tam olarak `YapiMarketCompanyDemo` olduğunda çalışır; aksi halde başlangıç durdurulur.
- Demo yöneticisi `reviewer@example.test` adresidir. Parolası `Demo:AdminPassword` ile dışarıdan verilir. Şifreler kaynak kodda veya bu belgede tutulmaz.

## Çalıştırma ayarları

`ConnectionStrings:DefaultConnection` ayrı demo SQL veritabanını göstermelidir. `ConnectionStrings:Redis` içinde `defaultDatabase=1` ve `Rabbit:VirtualHost=company-demo` kullanılmalıdır. RabbitMQ kullanıcısına yalnızca gerekli sanal sunucu izinleri ayrıca tanımlanır. Uygulama içindeki vhost ayarı broker üzerinde kendiliğinden vhost oluşturmaz.

Yayımlanmış MVC uygulaması yalnızca `http://127.0.0.1:5291` üzerinde dinler. `AllowedHosts` için `*.trycloudflare.com;127.0.0.1;localhost` tanımlanır. Tünel bu yerel adrese yönlenir. SQL Server, Redis ve RabbitMQ portları tünelle yayımlanmaz.

Önce parolasız isteklerin 401, geçerli ortak parola ile isteklerin 200 döndüğü kontrol edilir. Ardından mağazada müşteri kaydı, adres, renk seçimi, sepet, sipariş, iptal/telafi ve yönetici yetkileri denenir. Ortak demo parolasını kaldırıp mevcut veritabanını herkese açmak bu gösterim düzeninin bir parçası değildir.

## Kalıcı yayına geçiş

Kalıcı sunucu için HTTPS/alan adı, kalıcı Data Protection anahtarları ve yüklenen dosyalar, veritabanı yedekleme ve izleme ayrıca kurulmalıdır. Dockerfile yalnızca web uygulamasının imajını üretmek içindir; bu altyapıyı tek başına kurmaz. Oracle Ampere ARM sunucuda SQL Server x64 konteynerinin doğrudan çalışacağı varsayılmamalıdır.

Kaynak: [Cloudflare Quick Tunnels](https://developers.cloudflare.com/cloudflare-one/networks/connectors/cloudflare-tunnel/do-more-with-tunnels/trycloudflare/).
