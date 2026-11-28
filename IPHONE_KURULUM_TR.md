# CouchSubs – iPhone canlı Türkçe altyazı özelleştirmesi

Bu çalışma, Sinan Yorulmaz'ın açık kaynaklı **CouchSubs** projesinin Windows sürümü üzerinden yapılmıştır.
Kaynak: https://github.com/yorulmazsinan/couchsubs

## Önce mevcut sürümü dene

Güncel CouchSubs'un **PC'den telefona altyazı gönderme** özelliği zaten var:

1. PS5, Windows PC ve iPhone'u aynı yerel ağa bağla (PC Ethernet, iPhone Wi-Fi olabilir).
2. PS5'te oyun altyazılarını aç. PC'de CouchSubs'u çalıştırıp PS5'le bağlantı kur.
3. CouchSubs ana ekranında **Başka bir cihazda göster** düğmesine veya **Ayarlar → Başka bir cihazda göster** kartına gir.
4. Açılan QR kodu iPhone kamerasıyla okut; Safari'de adresi aç.
5. PC'de **Çeviriyi başlat**. Canlı Türkçe replikler iPhone ekranında görünecek.

**Not:** `127.0.0.1` ve `localhost` yalnızca ilgili bilgisayarın kendisini gösterir;
iPhone için programın verdiği **ağ adresli** `/view?k=...` bağlantısını kullan.
Varsayılan altyazı sunucusu portu `8787`'dir ancak port meşgulse değişebilir.

**Güvenlik:** `/view?k=...` bağlantısı gizli bir erişim anahtarı içerir. Ekran görüntüsünde,
yayında veya herkese açık bir yerde paylaşma. Yalnız güvenilir ev ağında kullan;
otel misafir ağları cihazların birbirini görmesini engelleyebilir.

## Bu özelleştirmede neler var?

PC–PS5 bağlantısına, Ollama ayarlarına veya canlı altyazı protokolüne dokunulmadı.
Mevcut `core/Sources/CouchSubsCore/Resources/second-screen.html` telefon sayfasına:

- Sağ üstte tek dokunuşla açılan **altyazı ayarları** eklendi.
- **A− / A+** ile canlı altyazı boyutu %75–%150 arasında değiştirilebilir.
- **Önceki** düğmesi eski repliği gösterir/gizler.
- Tercihler iPhone tarayıcısında saklanır. Altyazılar ve erişim anahtarı saklanmaz.
- Düğmelere dokunmak ekranın tam ekran modunu yanlışlıkla tetiklemez.

Windows, Mac ve telefon sürümlerinde aynı `second-screen.html` kaynağı kullanıldığı için
bu düzenleme ortak telefon tarayıcı sayfasına uygulanmıştır.

## Kaynak kod ve test

Bu ZIP, değiştirilmiş CouchSubs kaynak kodunu ve orijinal lisans/atış dosyalarını içerir.
Telefon sayfasının bağımsız JavaScript duman testi:

```cmd
node scripts/test-iphone-screen.cjs
```

Beklenen: `iPhone ikinci ekran testi: BAŞARILI`.

Derlenmiş Windows `.exe` **bu kaynak paketinin içinde değildir**. Windows için bir kurulum
dosyası oluşturmak; projenin `.github/workflows/windows.yml` dosyasındaki .NET 10, MSYS2,
libchiaki ve FFmpeg derleme/paketleme iş akışını Windows ortamında çalıştırmayı gerektirir.
Bu aşamada web sayfası ve JavaScript testi doğrulanmıştır; gerçek PS5–iPhone uçtan uca testi
ve Windows kurulum paketi üretimi henüz yapılmamıştır.

## Lisans ve kaynak

Bu türev çalışma, orijinal proje ve kullanılan bağımlılıkların lisanslarına tabidir.
CouchSubs ve bu değişiklikler GNU **AGPL-3.0** koşullarıyla sunulur. Orijinal telif,
lisans ve `NOTICE` metinleri korunmuştur. Ürünü başka kişilere dağıtmadan önce
lisansın kaynak kodu sunma yükümlülüklerine uyulmalıdır.

## Sonraki adım

Güncel sürümde QR bağlantısını kendi PC ve iPhone'unda dene. Çalışıyorsa bu fork'un
özelleştirilmiş telefon sayfasını içeren bir Windows derlemesi hazırlanabilir.
Çalışmıyorsa bağlantı sorununun kaynağını PC `IP:port/hello` testi ve uygulamanın
**Güvenlik Duvarı izni** bölümüyle tespit etmek gerekir.
