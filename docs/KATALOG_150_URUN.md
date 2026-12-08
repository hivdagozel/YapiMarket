# 150 ürünlük katalog

7 Aralık 2026. Bu belge 150 ürünlük aşamayı açıklar. Sonraki Dalmaçyalı eklemesiyle güncel toplam 162 ürün/aile, 225 stok kaydıdır; [yalıtım hesaplayıcı](YALITIM_HESAPLAYICI.md) belgesine bakın. Önceki 96 stok kaydı korunarak katalog 150 ayrı ürüne/ürün ailesine çıkarıldı. Renk varyantları ayrı ürün sayılmadı. SQL Server'da renkler dahil 213 stok kaydı vardır.

| Kategori | Ürün / aile |
| --- | ---: |
| Boya ve Yapı Kimyasalları | 37 |
| El Aletleri | 26 |
| Hırdavat ve Günlük İhtiyaç | 18 |
| Elektrik | 16 |
| Tesisat | 16 |
| Yalıtım | 14 |
| Bağlantı Elemanları | 9 |
| Seramik ve Zemin | 8 |
| Çimento ve Harç | 6 |
| Toplam | 150 |

## Boya seçenekleri

Filli Boya, DYO ve Polisan'ın her birinde yedi ana ürün ailesi bulunur: iç cephe boyası, dış cephe boyası, tavan boyası, geçiş astarı, sentetik astar, antipas ve yağlı/sentetik parlak boya. DYO için sentetik tiner de vardır. Boya tavası, rulo yedeği, uzatma sapı, koruma örtüsü, zımpara, spatula ve karıştırıcı uç gibi yardımcı ürünler eklendi.

Marka filtresinden sonra Boya / Malzeme Türü seçilebilir. Sayfalama ve sıralama seçilen türü korur. İç cephede marka başına 12; dış cephe ve yağlı/sentetik boyada marka başına altışar mağaza rengi bulunur. Bunlar markaların bütün renk kartelaları değildir. İç cephe, dış cephe ve sentetik renkler birbirine karıştırılmaz. Detayda marka değiştirilirse aynı boya türünün diğer markadaki ürünü açılır.

Tavan boyası beyazdır. Astar ve antipas ürünleri standart ürün olarak satılır; bunlarda renk kartelası açılmaz. Kova/litre/kilogram bilgisi ürün adında belirtilir; adet fiyatı belirtilen ambalajın tamamına aittir. Fiyat ve stoklar eğitim amaçlı örnektir.

Her renk ayrı Product.Id, stok kodu ve stok miktarına sahiptir. Farklı renkler sepette farklı satır olur. Sipariş oluşturulurken renk adı ve kodu OrderItem'a kopyalanır; mevcut stok rezervasyonu ve iade akışı kullanılır.

## Diğer kategoriler

El aletlerine lokma, alyan ve tornavida setleri, yan keski, kargaburun, kurbağacık anahtar, testere, gönye, pense ve keski gibi seçenekler eklendi. Elektrikte ampul, LED şerit, projektör, uzatma prizi ve kontrol kalemi; tesisatta duş başlığı, hortum, sifon ve bağlantı aksesuarları; hırdavatta eldiven, gözlük, kilit, menteşe ve düzenleme ürünleri bulunur. Yalıtım, bağlantı ve zemin uygulama seçenekleri de genişletildi.

## Fotoğraflar ve kaynaklar

Yeni 87 ürün/ailenin tamamında yerel ürün fotoğrafı vardır. Dosyalar `wwwroot/images/products/range` altındadır. Fotoğraflar çalışma sırasında uzaktaki bir siteye bağlı değildir. Genel ürün görselleri temsili olabilir; satış ölçüsü ve paket içeriği ürün adında yazılıdır. Yönetimden yüklenen fotoğrafların önceliği korunmuştur.

Ürün, ambalaj fotoğrafı ve renk kaynaklarının bağlantıları [CATALOG_RANGE_SOURCES.json](CATALOG_RANGE_SOURCES.json) dosyasındadır. Boya çeşitleri resmi üretici sayfalarından, renkler markaların ilgili kartelalarından alınmıştır. Filli sentetik kartelasının dijital tonları görsel örnekten yaklaşık alınmıştır; diğer kartelalarda üreticinin web renk değerleri kullanılmıştır. Her iki durumda da ekran görünümü fiziksel kartela yerine geçmez.

## Eklenen yapı

Product.PaintType boya/malzeme türünü saklar. Nullable alan eski ürünleri ve siparişleri etkilemez. ProductPaintType migration'ı yalnızca bu alanı ekler. CatalogRangeSeeder, `Catalog/catalog-range.json` dosyasından eksik stok kodlarını ekler. Uygulamanın tekrar açılması fiyat, stok veya mevcut yönetici düzenlemelerini sıfırlamaz. Yeni kayıt eklenince katalog önbelleğinin sürümü artırılır.

Stitch sayfa düzeni ve mevcut tasarım korundu. Değişiklikler ürün içeriği, fotoğraf, tür filtresi ve mevcut kartela alanının kapsamıdır.

## Doğrulama

Derleme başarılı; mevcut 26 test geçti. Tarayıcıda 13 katalog sayfası, 150 ürün/aile sayısı, bütün yerel ürün fotoğrafları, marka/tür filtreleri, altı renkli yeni kartelalar, türü koruyan marka değişimi, iki rengin ayrı sepet satırları ve 390/768/1440 piksel genişlikleri kontrol edildi. Astar ve tavan boyalarında renk seçimi gösterilmediği doğrulandı.
