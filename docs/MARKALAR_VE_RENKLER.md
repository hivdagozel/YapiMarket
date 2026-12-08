# Marka, renk ve fotoğraf eklemesi

7 Aralık 2026. Bu belge ilk marka/renk eklemesini açıklar. Güncel katalog 150 ürün/aile ve 213 stok kaydıdır; sonraki genişleme için [150 ürünlük katalog](KATALOG_150_URUN.md) belgesine bakın.

## Kullanım

Katalogdaki Marka alanından Filli Boya, DYO veya Polisan seçilir. Boya kartındaki Renk seç bağlantısı ürün detayını açar. Detayda marka değiştirilebilir; karteladan o markaya ait bir renk seçilir. Renk adı ve kodu ekranda, sepette ve siparişte görünür.

Her markadan mağazaya alınmış 12 iç cephe rengi bulunur. Bunlar markaların bütün kartelası değildir. Filli Boya Momento Silan, DYO Dinamik İpek Mat ve Polisan Elegans Extra Mat aileleri eklendi. Marka değiştirilince yeni markanın kendi kartelası açılır. Aynı boyanın renkleri ayrı stok kodlarıdır; farklı renkler sepette birleşmez. Ekrandaki renk görünümü ışık ve ekran ayarına göre değişebilir.

## Kayıt yapısı

Product üzerinde PaintGroup, ColorName, ColorCode ve ColorHex bulunur. Aynı PaintGroup'a ait renkler bir ürün ailesidir. Katalog, filtreye uyan aileyi tek kartla listeler; ürün detayında aktif renklerin tamamı gösterilir. Böylece 12 renk 12 kopya kart oluşturmaz. Aramada bir renk adı yazılırsa filtreye uyan renk temsilci olarak açılabilir.

Redis sepetinde anahtar yine ürün kimliğidir. Her renk ayrı Product.Id olduğu için mevcut miktar ve stok mantığı korunur. Checkout sırasında ColorName ve ColorCode, OrderItem'a ayrıca kopyalanır. Sonradan katalog düzenlense bile eski siparişin seçtiği renk kaybolmaz. Migration: PaintBrandsAndColorVariants.

## Ürünler

Önceki 48 kayıt korunur. Bosch Professional'dan 5, İzeltaş'tan 6, Stanley'den 1 olmak üzere 12 el aleti eklendi. Tornavidalar, maket bıçağı, su terazileri, farklı pense ve set seçenekleri, çekiç ve şerit metre bulunur. El Aletleri kategorisi 4 üründen 16 ürüne çıktı.

Üç boya ailesi ve renkleriyle veritabanında 96 ürün/stok varyantı, katalogda 63 ürün/aile vardır. Fiyat ve stoklar eğitim amaçlı örnektir; markaların güncel ticari fiyat/stoğu olarak sunulmaz.

## Fotoğraflar

Mevcut 48 ürünün temsili çizim kayıtları ürün fotoğraflarıyla değiştirildi. Yeni ürünler de fotoğraflıdır. Dosyalar wwwroot/images/products altında yereldir; çalışma anında üçüncü taraf görsel sunucusuna bağımlılık yoktur. Kullanıcının yönetimden yüklediği fotoğraflar önceliklidir. Orijinal ürünlerin genel fotoğrafları ölçü/ambalaj için temsili olabilir; siparişin ambalaj bilgisi ürün adıdır.

Seed verisi Infrastructure/Catalog/catalog-expansion.json içinde gömülüdür. CatalogExpansionSeeder eksik yeni SKU'ları ekler ve önceki çizimleri değiştirir; mevcut ürünlerin fiyat/stoğunu her açılışta sıfırlamaz. Yeni kayıtlar değişince cache sürümü artırılır. Ana sayfa, boyaları, el aletini ve günlük kullanım ürünlerini birlikte gösterir.

Mevcut Stitch yerleşimi, renk sistemi ve sayfa akışları kullanılır. Yeni CSS yalnızca marka/renk kontrolleri ve fotoğraf sunumu içindir.

## Renk kaynakları

- Filli Boya: https://www.filliboya.com/renkler/ic-cephe-renkleri
- DYO: https://dekoratif.dyo.com.tr/renkler/2025-renk-kartelasi-ic-cephe
- Polisan: https://www.kansaipolisan.com/fikir-atolyesi/e-kartela

Ad, kod ve dijital renk değerleri bu resmi sayfalardan seçildi. Renkler 7 Aralık 2026'da alınmış yerel bir veri kümesidir; sürekli marka servisi senkronizasyonu yoktur. Fotoğraf kaynak dosyası wwwroot/images/products/SOURCES.json içindedir.

## Doğrulama

Gerçek SQL Server, Redis, RabbitMQ ve Chrome ile üç markanın filtresi ve birbirinden farklı kartelaları, mobil taşma, iki rengin ayrı sepet satırları olması, başarılı ödeme Saga'sı, siparişte kalıcı renk bilgisi ve iptalde varyant stoklarının iadesi denendi. Tüm seçilmiş fotoğraf dosyaları yerel HTTP üzerinden kontrol edildi. Sonra yalnızca bu denemenin hesabı/adresi/siparişi kaldırıldı. Mevcut birim testleri de yeniden çalıştırıldı.
