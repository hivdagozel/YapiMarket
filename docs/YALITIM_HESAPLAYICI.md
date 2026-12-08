# Dalmaçyalı yalıtım hesabı ve animasyonlar

8 Aralık 2026.

## Mağazadaki ürünler

Yalıtım kategorisine Filli Boya Dalmaçyalı serisinden fotoğraflı 12 stok kodu eklendi. Önceki ürünler korunur. Güncel toplam 162 ayrı ürün/aile, renklerle birlikte 225 stok kaydıdır. Yalıtım kategorisinde 26 ürün bulunur.

| Ürün | Satış birimi | Örnek birim fiyat |
| --- | --- | ---: |
| İdeal Carbon EPS 5 cm | m² | 185,00 TL |
| İdeal Carbon EPS 8 cm | m² | 270,00 TL |
| Stonewool SW035 taşyünü 5 cm | m² | 375,00 TL |
| Stonewool SW035 taşyünü 8 cm | m² | 540,00 TL |
| Sistem yapıştırıcısı | 25 kg torba | 320,00 TL |
| Sistem sıvası | 25 kg torba | 370,00 TL |
| Mineral kaplama 1,5 mm ince tane | 25 kg torba | 490,00 TL |
| Mineral kaplama 1,0 mm kum doku | 25 kg torba | 470,00 TL |
| S160 donatı filesi | 55 m² rulo | 1.450,00 TL |
| Plastik çivili EPS dübeli 13,5 cm | adet | 6,50 TL |
| Çelik çivili taşyünü dübeli 15,5 cm | adet | 12,50 TL |
| Fileli PVC köşe profili | 2,5 m adet | 95,00 TL |

Bu fiyatlar eğitim amaçlı başlangıç değerleridir; üreticinin güncel fiyat listesi değildir. Hesaplayıcı fiyatları doğrudan SQL Server'daki aktif ürünlerden okur. Yönetimden değişen fiyat bir sonraki hesapta kullanılır. Eski ürünlerin fiyatları ve stokları değiştirilmedi.

## Nasıl kullanılır?

Ana sayfadaki veya Yalıtım kategorisindeki **m² maliyetini hesapla** bağlantısı `/Insulation` sayfasını açar. Dalmaçyalı ürün detaylarında ve sayfa altındaki mağaza bağlantılarında da hesaplayıcı bulunur.

Net cephe alanı, levha türü/kalınlığı, mineral kaplama dokusu, fire yüzdesi ve dübel yoğunluğu seçilir. İstenirse köşe profili için toplam kenar uzunluğu girilir. Sonuçta her malzemenin ihtiyacı, satın alınacak miktarı, satış birimi, ayrı birim fiyatı, ara toplamı ve net cephe m²'sine düşen maliyeti gösterilir. Her satırdaki **Bu miktarı ekle** düğmesi o satırın hesaplanan miktarını sepete ekler; ürünler topluca eklenmez. Tekrar basılması mevcut sepet miktarına ekleme yapar. Sepete eklemek stok rezervasyonu değildir.

## Hesap kuralları

Hesap alanı = net alan × (1 + fire / 100).

- EPS levha 50×100 cm olduğundan satın alınacak alan 0,5 m²'nin katına; taşyünü levha 60×100 cm olduğundan 0,6 m²'nin katına yukarı yuvarlanır.
- Yapıştırıcı ve mineral kaplama altındaki sistem sıvası: EPS'de 4,5 kg/m²; taşyününde 6,5 kg/m². Bunlar ilgili üretici aralıklarının üst sınırıdır. 25 kg torbaya yukarı yuvarlanır.
- İnce tane 1,5 mm mineral kaplama: 2,2 kg/m². Kum doku 1,0 mm: 1,8 kg/m². 25 kg torbaya yukarı yuvarlanır.
- S160 file: hesap alanına ayrıca %10 bindirme payı eklenir; 55 m² ruloya yukarı yuvarlanır. Üreticinin rulo ölçüsü 50 m × 1,1 m'dir.
- Dübel adedi, kullanıcının seçtiği 6–12 adet/m² varsayımına göre hesaplanır ve tam adede yukarı yuvarlanır. EPS için plastik, taşyünü için çelik çivili ürün seçilir.
- Köşe uzunluğu girilmişse o uzunluğa fire eklenir ve 2,5 metrelik profile yukarı yuvarlanır. Girilmemişse profil toplamda bulunmaz.
- Her satırın tutarı satın alınacak miktar × güncel birim fiyattır; iki ondalığa yuvarlanır. Toplam m² maliyeti bütün satın alma tutarının **net cephe alanına** bölünmesidir. Böylece ambalajdan kalan malzeme de toplamda yer alır.

100 m², EPS 5 cm, %5 fire, ince tane 1,5 mm, 6 dübel/m² ve köşe profili olmadan başlangıç fiyatlarıyla: 105 m² levha, 19 torba yapıştırıcı, 19 torba sıva, 3 rulo file, 10 torba mineral kaplama ve 630 dübel gerekir. Toplam 45.880,00 TL; net cephe m²'si başına 458,80 TL'dir.

İşçilik, kargo, kaplama astarı ve son kat boya dahil değildir. Bu bir yaklaşık malzeme planıdır. Levha kalınlığı, dübel sayısı/boyu ve gerçek tüketim uygulama projesine ve yüzeye göre değişir. Üretici aralıkları hesap ekranındaki kaynak bağlantılarından incelenebilir. Fire, bindirme payı ve dübel yoğunluğu hesaplayıcı varsayımları olarak açıkça belirtilir.

## Yapısı

`InsulationEstimator` hesabı yapan Application sınıfıdır. SQL veya tarayıcıya bağımlı değildir. Alan/sınır kontrollerini, tam ambalaj hesabını ve fiyat toplamını içerir. `IInsulationCatalog` üzerinden çalışan Infrastructure sınıfı yalnızca aktif ürün/kategorileri, gerçek satış birimlerini, fiyatları ve stokları okur. Controller, hesabı sunucuda yapar; tarayıcıdan birim fiyat kabul etmez. Ürün eksik veya satış birimi değiştirilmişse yanıltıcı bir toplam gösterilmez. Stok yetmiyorsa hesap görülebilir ancak ilgili miktarı ekleme düğmesi kapanır; sepet ve sipariş mevcut stok/fiyat kontrollerini tekrar yapar.

Yeni veritabanı alanı gerekmedi. Ürünler mevcut, tekrar çalıştırılabilir CatalogRangeSeeder ile stok koduna göre eklenir. Tekrar açılış stok, fiyat ve yönetici düzenlemelerini sıfırlamaz. Görseller yerel `wwwroot/images/products/insulation` altındadır. Resmi ürün ve fotoğraf kaynakları [DALMACYALI_SOURCES.json](DALMACYALI_SOURCES.json) dosyasındadır.

## Hareketler

Mevcut Stitch renkleri ve sayfa düzeni korundu. Ana sayfanın ürün vitrininde üç boya kutusu sırayla sahneye gelir ve hafifçe salınır; renk örnekleri döner. El aleti seti ve yalıtım levhası da yavaşça hareket eder. Ürün ve kategori kartları ekrana girerken hafifçe belirir; üzerine gelince kart ve görsel küçük bir hareket yapar. Hesaplayıcıda mantolama katmanlarını temsil eden çizim hareketlidir; toplam tutar kısa bir belirme efektiyle vurgulanır; parasal değer animasyon boyunca değişmez. Destekleyen tarayıcılarda sayfa geçişi yumuşatılır. Harici animasyon kütüphanesi kullanılmadı.

Sistemde “hareketi azalt” tercihi açıksa sürekli animasyonlar, tutar vurgusu ve giriş efektleri kapanır. JavaScript kapalıysa ürünler, hesap sonucu ve form kullanılabilir kalır; hesap sunucuda yapılır.

## Kontroller

Derleme: sıfır uyarı, sıfır hata. Mevcut 26 teste eklenen 16 hesap testiyle toplam 42 test başarılı. Testler torba/rulo ve levha yuvarlamasını, EPS/taşyünü tüketim farkını, doku seçimini, güncel fiyatı, geçersiz alanları, eksik/yanlış birimli ürünü ve stok yetersizliğini kapsar.

Tarayıcı kontrolü: dört levha × iki doku seçeneği, isteğe bağlı profil, hatalı girdiler, hesaplanan m²/torba miktarının sepete aktarılması, ürün fotoğrafları, ana sayfa bağlantısı ve 390/768/1440 piksel düzenleri. Hareketi azaltma tercihi de ayrıca kontrol edilir.

### Yumuşak animasyon güncellemesi

Ana sayfa açılışı boya, el aletleri ve yalıtım için üç görselli vitrin alanından oluşur; başlık, açıklama ve butonlar sırayla belirir. Ürün/kategori kartları kaydırma sırasında 780 ms yumuşak giriş yapar. Ürün detayında görsel değişimi ve işlem bildirimleri kısa geçişlerle görünür. Üstteki ince ilerleme çizgisi sayfada kaydırılan mesafeyi gösterir. Ana görselin ilk girişi ile sürekli, yavaş hareketi ayrıdır. Efektler yerleşimi değiştirmez; parasal değerler sabit kalır. 390 ve 1440 pikselde ana sayfa, katalog ve hesaplayıcı; hareketi azalt tercihinin sayfa açıkken değiştirilmesi ve JavaScript hata kontrolü doğrulandı.
