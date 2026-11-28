# PS5 oyun sesini doğrudan CouchSubs akışından alma — deneysel ses testi

## Durum

Kullanıcı CouchSubs'ı **PS5'e doğrudan bağlı** kullanıyor. Orijinal Windows yerel katmanındaki
`windows/native/couchsubs_native.c` dosyası `info.audio_video_disabled = CHIAKI_AUDIO_DISABLED`
ayarıyla sesi kapatıyordu. Bu sürüm, kaynakta **ayrı ve isteğe bağlı** bir sesli giriş noktası ekler.

Bu altyapı henüz **otomatik konuşmacı tanıma veya çalışan Windows dublajı değildir**. İlk amaç,
PS5 akışından gerçekten PCM ses alınıp alınmadığını güvenli bir testle doğrulamaktır.

## Yapılan değişiklik

1. Normal uygulama ve `cs_session_start_ex`: **Ses kapalı**, eskisi gibi. Hiçbir ses kaydı oluşturmaz.
2. Yalnız geliştirici `COUCHSUBS_AUDIO_PROBE=1` ayarıyla başlatırsa:
   - PS5 Remote Play isteğinde ses akışına izin verilir (Opus);
   - Chiaki'nin Opus decoder'ı sesi **PCM16** biçimine çözer;
   - küçük ses blokları C# tarafına geri çağrıyla kopyalanır;
   - ilk 10 saniye, **yerel** `%LOCALAPPDATA%\CouchSubs\audio-probes\ps5-ses-....wav` kaydı olarak saklanır.
3. Ses PC hoparlöründe ikinci kez **çalınmaz**; yalnız test amaçlı alınır.
4. Ses blokları bellekte tutulur; 10 saniye dolunca WAV ayrı iş parçacığında oluşturulur. Oyun sesi uzak servise gönderilmez.

**Uyarı:** Sesli PS5 bağlantısının konsol/Remote Play davranışına etkisi gerçek PS5'te henüz
ölçülmedi. Normal oynanışta deneme ayarını açık tutma. Mevcut çalışan CouchSubs kurulumunu
bu prototiple değiştirme; önce ayrı geliştirici derlemesinde dene.

## Windows geliştirici testi (henüz derlenmemiş kaynak)

Proje .NET 10 SDK, MSYS2, FFmpeg, libchiaki ve yerel DLL derlemesi gerektirir. Resmî
`.github/workflows/windows.yml` adımlarını izleyerek ayrı bir test sürümü derlendikten sonra,
komut penceresinde **yalnız test için**:

```cmd
set COUCHSUBS_AUDIO_PROBE=1
CouchSubs.App.exe
```

`CouchSubs.App.exe` test derlemesinin bulunduğu dizinden başlatılmalı; mevcut resmî
kurulum bu yeni giriş noktasını içermez. Ekran görüntüsü/çeviri çalışırken test
WAV dosyası oluşursa ses akışı başarıyla açılmış demektir. Test bittikten sonra programı
kapat. Bu ortam değişkeni normalde kapalıdır; başka CMD penceresinde otomatik açılmaz.

## Sonraki geliştirme

1. WAV örneğinin gerçekten oyun sesi içerdiğini ve diyalogların anlaşılır olduğunu denetle.
2. Diyalog başlangıç/bitişlerini, müzik/efektlerden ayıran hafif bir VAD ekle.
3. Jason/Lucia'nın kullanıcı tarafından tanıtılmış ses örnekleriyle konuşmacı karşılaştırması yap.
4. Sonucu altyazıyla **zaman damgasına** göre eşle, emin olunmayan konuşmalarda hazır sese dön.
5. Ses benzetme eklentisinin `VoiceCast` örneklerini bağla; dublajı geciktirmemek için eski konuşmaları iptal et.

**Önemli:** Kullanıcı bu aşamada oyunda karakter isimlerini göstermiyor. Yalnız metin üzerinden
Jason mı Lucia mı olduğuna karar vermek güvenilir değil. Amaç, gerçek oyun sesinden
konuşmacı kimliği çıkarmak. Diğer yandan dublaj Qwen (`qwen3:8b`) yüzünden RTX 3050
GPU belleğinde sınırlı kalabileceğinden ilk ses tanıma denemeleri CPU'da ölçülecek.
