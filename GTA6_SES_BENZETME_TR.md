# GTA 6 için karaktere özel Türkçe dublaj — deneysel kaynak sürümü

Bu sürüm, CouchSubs'ın Windows dublaj sistemine **karakterden alınan WAV ses örnekleriyle Türkçe ses benzetme** özelliğinin ilk aşamasını ekler. CouchSubs'ın mevcut çeviri sistemi, Qwen/Ollama ayarları, 6 hazır ses ve altyazı özellikleri korunmuştur. Önceki iPhone ikinci ekran özelleştirmesi de kaynakta durur.

## Tamamlanan ilk aşama

- **Jason, Lucia, başka bir ad:** Ayarlar → Türkçe dublaj → **Doğal** → **Karaktere özel ses benzetme** alanında adı yaz, ses WAV'ını seç.
- **İsimsiz altyazılar:** Konuşmacı adları görünmüyorsa ayrı ayrı “İsimsiz altyazılar / anlatıcı” ve “İkinci konuşmacı” için ses örneği belirle. Diğer karakterlerde de bu iki ses kullanılabilir; kimin konuştuğu kesin bilinmez.
- **Dinle:** Yüklenen sesle kısa Türkçe bir deneme cümlesi üretir (bilgisayar hoparlöründen).
- **Eşlemeyi kaldır:** Karakterin özel eşlemesini kaldırır; kişinin yüklediği asıl WAV'a ve diğer kayıt dosyalarına dokunmaz.
- **Güvenli yerel kayıt:** Örnekler `%LOCALAPPDATA%\CouchSubs\character-voices\` içine SHA-256 tabanlı dosya adıyla kopyalanır. Ayarlara ses dosyasının kendisi değil bu dosya adı yazılır. Her örnek en çok 15 MB olabilir.
- **Geri dönüş:** Dosya bozulursa, eksikse veya hızlı ses motoru seçilirse, CouchSubs hazır seslere döner. Dublaj motoru ayrı işlemde çalışır.

## Dublajı nasıl ayarlayacaksın?

1. Önce oyunda altyazıyı aç. **Konuşan isimlerini göster** seçeneği varsa aç.
2. CouchSubs'ta **Ayarlar → Türkçe dublaj → Doğal** seç. 440 MB civarındaki doğal ses modelini indir.
3. Ayarlar'da **Karaktere özel ses benzetme (deneysel)** bölümünü aç.
4. `Karakter adı` seçiliyken `Jason` yaz; **WAV örneği seç ve karaktere ata** düğmesinden Jason'ın tek başına konuştuğu kısa bir ses dosyası seç.
5. Lucia için tekrarla. **Dinle** ile Türkçe benzetme örneğini kontrol et.
6. Karakter adı altyazıda görünmüyorsa aynı bölümdeki **İsimsiz altyazılar / anlatıcı** ve **İkinci konuşmacı** rollerine ayrı ses örnekleri ata. Bu yöntem konuşmacıyı **tespit etmez**, yalnız sıra ve rol üzerinden farklı sesler kullanır.

### Örnek ses nasıl hazırlanır?

PS5'in kendi oynanış kaydından, mümkünse **başka kimsenin konuşmadığı, müzik/efektlerin az olduğu 4–15 saniyelik** karakter sesi al. Yalnız erişim hakkın olan kendi kayıtlarını kullan. Video dosyasındaki konuşma bölümünü ücretsiz bir ses düzenleyicide WAV olarak dışarı aktarabilirsin. İdeal biçim **mono, 24 kHz PCM WAV**. Sürekli bağırma/silah sesi olan klip, benzerliği bozabilir. Çıkan Türkçe sesin özgün İngilizceyle birebir aynı olması garanti değildir.

### Teknik işleyiş

1. CouchSubs PS5 görüntüsündeki İngilizce altyazıyı okur ve mevcut Ollama `qwen3:8b` ile Türkçeye çevirir.
2. Altyazıda `JASON:` gibi konuşmacı adı varsa karakter eşlemesini seçer. Ad yoksa anlatıcı/ikinci ses rolüne döner.
3. CouchSubs'ın mevcut **Pocket TTS Turkish** motoruna Türkçe metinle beraber karaktere ait yerel WAV örneğinin adresini verir.
4. Doğal ses motoru Türkçe ses dosyasını üretir; PC/TV ses çıkışı mevcut ayarlardaki gibi çalışır. Oyundan gelen ses ile dublaj arasında gecikme olabilir.

**Önemli:** Aşağıdaki yeni otomatik tanıma denemesi, oyunun sesinden konuşmacı profili oluşturur; ancak henüz OCR altyazılarıyla güvenilir biçimde zaman eşleştirip **Türkçe dublajda otomatik olarak kullanmaz**. Dublaj kısmında yukarıdaki manuel eşleme/hazır sesler mevcut davranışını korur. Araç hiçbir karakteri yanlışlıkla Jason sanıp herkesi onun sesiyle okutmasın diye bu adım ayrı tutuldu.

## Yeni: PS5'ten otomatik konuşmacı profili toplama (deneysel)

1. GitHub Actions'ın **yeşil** biten `windows` çalışmasındaki `couchsubs-windows` ZIP'ini aç.
2. ZIP içindeki `GTA6-Otomatik-Ses.cmd` dosyasına **çift tıkla** (uygulama içindeki `CouchSubs.exe` kendiliğinden açılır). Programı eski `CouchSubs.exe` kısayolundan açarsan otomatik mod **kapalı** kalır.
3. PS5 bağlantısını ve CouchSubs'ın çevirisini normal şekilde başlat, oyunda **birkaç farklı kişinin konuştuğu bir sahneye** ilerle. İlk 10 saniyede konuşma olmazsa sorun değil: otomatik mod oyun boyunca dinler. Manuel WAV yüklemeye gerek yoktur.
4. En az yaklaşık **4 saniyelik konuşma** biriktirilebilen kişi için `%LOCALAPPDATA%\CouchSubs\character-voices` klasöründe kısa `.wav` sesi üretilir. `auto-speakers.json` dosyasında `AUTO_001`, `AUTO_002` gibi etiketler ve karşılarındaki WAV dosyası görünür. Bunlar Jason/Lucia adı değil, **oyunun sesinden çıkarılan geçici konuşmacı kimlikleridir**.

Otomatik mod, yerel CPU üzerinde **Silero VAD** ile konuşmayı arar, **Sherpa-ONNX CAM++** ile ses benzerliğini karşılaştırır ve aynı sesi tekrar duyunca aynı `AUTO_xxx` etiketini kullanmaya çalışır. Çalışma zamanı, Python 3.12 ve iki model Windows ZIP'inin içinde gelir; ayrıca kurulum veya hesap gerektirmez. Modellerin ve Python tekerleğinin SHA-256 özeti derleme sırasında doğrulanır. İlk kayıtlar tek tek değil, ses algılandıkça otomatik oluşur. En fazla 48 otomatik konuşmacı profili tutulur; oyun sesinin tamamı kaydedilmez veya internete gönderilmez.

**Sınırlar:** Silero VAD konuşma olmayan müzik efektlerini bazen konuşma zannedebilir; üst üste konuşmalar ayırt edilemeyebilir. Ses profillerinde arka plan müziği kalabilir. `AUTO_001` gerçek karakter adı demek değildir. İlk hedef, ses yakalama ve konuşmacı ayrımının sahada çalışıp çalışmadığını test etmektir. Onaylanırsa bir sonraki sürümde **ses–altyazı zaman eşleştirmesi ve otomatik Türkçe dublaj** bağlanacaktır.

### Sıradaki teknik adımlar

- Karakter adı görünmeden, ses profillerini İngilizce repliğin zaman damgasıyla ve Türkçe çeviriyle eşlemek.
- Algılanan konuşmacıdan alınan örneği Pocket TTS'ye otomatik iletmek ve gecikmeyi düşürmek.
- Müziği/efektleri daha iyi ayırmak, konuşma güven skorlarını eklemek; kalabalık sahnelerde sesleri karıştırmamak.

RTX 3050 8 GB üzerinde Qwen zaten GPU'yu kullandığından, ilk sürümün Pocket TTS'ini **CPU'da** çalıştırmak amaçlanmıştır. Otomatik ses tanıma ve ileri düzey ses taklidinde işlem yükü/gecikme ölçülmeli.

## Geliştirme / derleme notu

Bu kaynak ZIP **Windows `.exe` içermez**. Kullanıcının GitHub Actions `windows` iş akışı, gerekli Windows `.exe` dosyalarını üretir. Bu çalışma ortamında .NET 10 / WPF derleyicisi olmadığı için *yeni otomatik modun tamamını gerçek PS5 sesiyle Windows üzerinde henüz çalıştırıp doğrulayamadık*; Python'un saf birim/PCM testleri geçti. İş akışı artık derlemeye ek olarak gerçek Sherpa modellerini de yükleyip dener ve hata varsa kırmızı olur. Mevcut çalışan CouchSubs sürümünün üzerine yalnız `.cs` dosyalarını kopyalama: GitHub'da ayrı bir yeni derleme al.

Windows 11'de **.NET 10 SDK** ve projenin resmi Windows derleme bağımlılıkları kurulduğunda, depo kök dizininde:

```powershell
dotnet build windows/CouchSubs.Windows.slnx -c Release
dotnet test windows/CouchSubs.Windows.slnx -c Release --no-build -m:1
```

Uygulama çıktısı için resmî `./.github/workflows/windows.yml` derleme/paketleme adımlarına uyulmalı. Doğal dublaj için `tts/pocket-tts.exe` ve model dosyaları da gereklidir. Bu gereksinimleri sağlamadan hazırlanmış bir `dotnet publish` çıktısı, hazır kurulum dosyasıyla eşdeğer değildir.

## Lisans ve kaynak

Temel yazılım: CouchSubs, AGPL-3.0-only. Telif, `LICENSE`, `NOTICE` ve üçüncü taraf lisans dosyaları pakette korunmuştur. Pocket TTS Turkish: `wite-tech/pocket-tts-turkish`, CC BY 4.0; yerel ses üretimi motoru: Kyutai pocket-tts (MIT). Orijinal oyun içeriği kullanıcı tarafından temin edilir, bu pakette karakter sesleri veya oyun kayıtları yoktur.
