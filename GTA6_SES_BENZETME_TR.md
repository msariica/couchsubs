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

**Önemli:** Bu aşamada konuşan kişiyi **oyun sesinden otomatik tanıyan** bir yazılım henüz eklenmedi. Sahnede altyazıdaki isim yoksa konuşmacı kesin olarak belirlenemez. Doğrudan PS5 bağlantısında sesi test etmek için ayrıca opt-in Opus/PCM ses alma prototipi hazırlandı; ayrıntılar: [`PS5_SES_YAKALAMA_TR.md`](PS5_SES_YAKALAMA_TR.md). Gerçek ses doğrulaması ve karakter eşleme hâlâ yapılacak.

## Sonraki aşama: Otomatik konuşmacı tanıma

- PS5 oyun sesinin PC'ye aktarılması (uygun Remote Play ses akışı veya bilgisayar ses girişi).
- İngilizce konuşma ile müzik/efektleri ayırma; konuşan değişimini ve ses kimliğini çıkarma.
- Önceden tanıtılmış karakterlerin örnekleriyle benzerlik eşleme (belirsiz konuşmaları yanlış karaktere zorlamama).
- Algılanan konuşmacıyı yeni Türkçe altyazıyla zaman eşleme.
- Ses üretme süresi dolduğunda eski repliği atıp canlı altyazıya yetişme.

RTX 3050 8 GB üzerinde Qwen zaten GPU'yu kullandığından, ilk sürümün Pocket TTS'ini **CPU'da** çalıştırmak amaçlanmıştır. Otomatik ses tanıma ve ileri düzey ses taklidinde işlem yükü/gecikme ölçülmeli.

## Geliştirme / derleme notu

Bu ZIP **Windows `.exe` içermez; kaynak kodu paketidir.** Linux ortamında .NET 10 / WPF derlemesi yapılamadığı için uygulama Windows üzerinde henüz test edilmemiştir. Mevcut çalışan CouchSubs sürümünün üzerine `.cs` dosyalarını kopyalama: önce ayrı bir dizinde derle ve test et.

Windows 11'de **.NET 10 SDK** ve projenin resmi Windows derleme bağımlılıkları kurulduğunda, depo kök dizininde:

```powershell
dotnet build windows/CouchSubs.Windows.slnx -c Release
dotnet test windows/CouchSubs.Windows.slnx -c Release --no-build -m:1
```

Uygulama çıktısı için resmî `./.github/workflows/windows.yml` derleme/paketleme adımlarına uyulmalı. Doğal dublaj için `tts/pocket-tts.exe` ve model dosyaları da gereklidir. Bu gereksinimleri sağlamadan hazırlanmış bir `dotnet publish` çıktısı, hazır kurulum dosyasıyla eşdeğer değildir.

## Lisans ve kaynak

Temel yazılım: CouchSubs, AGPL-3.0-only. Telif, `LICENSE`, `NOTICE` ve üçüncü taraf lisans dosyaları pakette korunmuştur. Pocket TTS Turkish: `wite-tech/pocket-tts-turkish`, CC BY 4.0; yerel ses üretimi motoru: Kyutai pocket-tts (MIT). Orijinal oyun içeriği kullanıcı tarafından temin edilir, bu pakette karakter sesleri veya oyun kayıtları yoktur.
