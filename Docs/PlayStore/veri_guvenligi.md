# Play Console: Veri güvenliği formu cevapları (SHA-128)

Oyunun Android sürümü için. Kaynak: Firebase Analytics (Unity SDK 14.2.0), toplama varsayılan açık, oyuncu Ayarlar → Veri Paylaşımı ile kapatabilir
(`Telemetry.Consented`; reklam ayarları `Assets/Plugins/Android/ShardsPrivacy.androidlib`).
Firebase'in kendi beyan rehberiyle karşılaştır: https://firebase.google.com/docs/android/play-data-disclosure

## Genel sorular

| Soru | Cevap |
|---|---|
| Uygulama, gerekli kullanıcı verisi türlerinden herhangi birini topluyor ya da paylaşıyor mu? | **Evet** |
| Toplanan tüm veriler aktarım sırasında şifreleniyor mu? | **Evet** (Firebase HTTPS) |
| Kullanıcılar verilerinin silinmesini isteyebilir mi? | **Evet**: Ayarlar → Veri Paylaşımı kapatılınca cihazdaki veri sıfırlanır; ayrıca e-postayla talep |
| Hesap oluşturma var mı? | **Hayır** |

## Veri türleri

| Kategori → tür | Toplanıyor | Paylaşılıyor | Geçici mi | Zorunlu / isteğe bağlı | Amaç |
|---|---|---|---|---|---|
| Uygulama etkinliği → Uygulama etkileşimleri | Evet | Hayır | Hayır | İsteğe bağlı (Ayarlar'dan kapatılır) | Analiz |
| Cihaz veya diğer kimlikler → Cihaz veya diğer kimlikler (app instance ID) | Evet | Hayır | Hayır | İsteğe bağlı (Ayarlar'dan kapatılır) | Analiz |
| Uygulama bilgisi ve performansı → Tanılama | Hayır | | | | (Crashlytics yok) |
| Konum → Yaklaşık konum | Firebase rehberine göre işaretle (IP'den ülke türetilir, IP saklanmaz) | Hayır | | İsteğe bağlı | Analiz |
| Kişisel bilgiler, finansal bilgiler, mesajlar, fotoğraflar, kişiler | Hayır | | | | |

"Paylaşılıyor: Hayır" çünkü Google burada hizmet sağlayıcı (veri işleyen); Play'in tanımına göre bu paylaşım sayılmaz.

## Diğer Play Console beyanları

- **Gizlilik politikası URL'si:** https://altayburakhan.github.io/shards-privacy/ (kaynağı `Docs/Privacy/index.html`, herkese açık `shards-privacy` deposu; değişince oraya da gönder).
- **Reklam kimliği (AD_ID):** Toplanmıyor (`google_analytics_adid_collection_enabled=false`). DİKKAT: kütüphane manifest'indeki `tools:node="remove"` izni silmedi (0.2.0 APK'sında AD_ID ve ACCESS_ADSERVICES izinleri hâlâ var). Play'e dönülürse kaldırma kuralı ana manifest'e (Custom Main Manifest) taşınmalı ya da Play Console'da "AD_ID kullanılıyor, analiz için" beyan edilmeli.
- **Reklam içeriyor mu:** Hayır.
- **Hedef kitle:** 13 yaş ve üstü (Families programına girmemek için 13 altı seçilmez).
- **İçerik derecelendirmesi (IARC):** fantastik şiddet (iskelet ve canavarlarla dövüş), kan çizgisel/az; kumar, cinsellik, uyuşturucu yok; kullanıcılar arası etkileşim yok.
- **Uygulama erişimi:** Tüm işlevler giriş yapmadan açık.
