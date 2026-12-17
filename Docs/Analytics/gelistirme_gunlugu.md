# Analitik projesi: geliştirme günlüğü

Shards of the Realm'in mobil analitik hattının (Unity → Firebase Analytics → BigQuery → KPI → dashboard → rapor)
adım adım kaydı. Blog yazısı ve proje dokümanı bu günlükten yazılacak.

Her kayıtta beş soru: **Ne yaptım · Nasıl / ne kullandım · Neden · Neyle karşılaştım, nasıl çözdüm · Sonuç / ders.**
Yeni kayıt en alta eklenir; eski kayıtlar değiştirilmez, sonradan değişen bir karar yeni kayıtta "önceki karar" diye anılır.

İlgili dosyalar: olay sözlüğü `Docs/Analytics/olay_sozlugu.md`, SQL `Tools/analytics/`, Linear SHA-125 (ana iş) ve alt işleri.

---

## 2026-12-07 · Başlangıç: neden ve plan (SHA-125)

**Ne:** Oyunu oyun sektöründe veri analizi portföyü olarak kullanma kararı. Hedef, sektörün standart akışını
uçtan uca kurmak: olay tasarımı → oyuna yerleştirme → Firebase → BigQuery → SQL KPI → Looker Studio → analiz raporu.

**Plan (alt işler):** 1) oyun içi analiz katmanı ve olay sözlüğü, 2) Firebase SDK ve Android bağlantısı,
3) veri onayı ve gizlilik politikası, 4) BigQuery aktarımı ve KPI sorguları, 5) büyük ölçekli veri ve dashboard,
6) analiz raporu.

**Neden:** İş başvurularında verinin miktarından çok yöntem görülmek isteniyor: olay şeması, KPI tanımı, SQL,
dashboard, yorum. Kendi oyunum olduğu için hattın her halkası bende: olayı tasarlayan da, veriye bakıp oyunu
değiştiren de benim.

**Kapsam kararı:** Yalnız mobil. Firebase Analytics Windows'ta çalışmıyor; PC sürümünde analiz kapalı kalır ve
PC davranışı hiç değişmez.

**Hedef KPI'lar:** DAU, oturum süresi, D1/D7 elde tutma, bölüm ilerleme hunisi, ölüm noktaları (bölüm ve düşman),
sınıf tercihi, crafting ekonomisi, ilk deneyim hunisi.

---

## 2026-12-08 · Oyun içi analiz katmanı ve olay sözlüğü (SHA-126, commit dd9ef8e3)

**Ne:** Oyun kodunun analitiğe tek bir çağrıyla (`Telemetry.Log`) olay gönderdiği bir katman ve olay sözlüğü.

**Nasıl:**
- `Telemetry.Log(olay, parametreler)` olayı bir *Sink*'e verir. Sink yoksa (PC, editör) hiçbir şey gönderilmez.
- Firebase'in ad kuralları kodda denetlenir: olay adı en fazla 40 karakter, olay başına en fazla 25 parametre,
  Firebase'e ayrılmış adlar yasak. Kuralı çiğneyen olay geliştirme sırasında yakalanır.
- `RunTelemetry`, koşu nesnesine (`DungeonRun`) çalışma anında takılır. Oyun kodunun içine analiz çağrıları
  serpiştirilmez. Olaylar: `run_start / run_end`, `level_start / level_complete`, `player_death`,
  `boss_start / boss_defeated`, `upgrade_chosen`, `scroll_gained`, `item_crafted`.
- Editörde `Tools/Shards/Analiz/Olayları Konsola Yaz` ile olaylar telefona gerek kalmadan görülür.
- Olay adları sektör alışkanlığıyla İngilizce `snake_case`. Sözlükte her olayın ne zaman atıldığı, parametreleri ve
  hangi KPI'ı beslediği yazılı.

**Neden:**
- Sink soyutlaması: oyun Firebase olmadan da derlenir, PC sürümüne Firebase hiç girmez, olaylar editörde test edilir.
- Analiz hatası oyunu asla durdurmaz: bir ölçüm hatası yüzünden oyuncunun oyunu çökmemeli.
- Olay sözlüğü önce yazıldı: SQL yazarken "bu parametre neydi" sorusu kalmasın, şema değişikliği sürüm notuyla izlensin.

---

## 2026-12-08 → 09 · Firebase SDK ve Android bağlantısı (SHA-127, commit dae2b64a, 5cd3a446)

**Ne:** Firebase Analytics'i Android sürümüne bağlamak.

**Nasıl:**
- Firebase Unity SDK 14.2.0, yalnız App + Analytics + External Dependency Manager. Paketler `GooglePackages/`
  altında Git LFS ile.
- `FirebaseTelemetrySink` ayrı bir derleme biriminde (`ShardsOfTheRealm.Analytics`: Android, iOS, editör).
  Telefonda Firebase hazır olunca `Telemetry.Sink` olur.
- APK alma menüsü, Firebase'in Android kütüphanelerini pencere açmadan önceden çözer.

**Karşılaştığım sorun: ilk APK'dan hiç olay gelmedi.**
- APK'yı açıp baktım: Firebase kütüphaneleri, `google_app_id` ve yerel `.so` dosyaları pakette yoktu.
- Sebep 1: Player Settings'teki Gradle şablonları (main, properties, settings) açılmış ama ayar kaydedilmemişti.
- Sebep 2: Şablon dosyaları salt okunurdu, bağımlılık çözücü içine yazamıyordu.
- Sebep 3: Gradle 9, proje yolundaki boşluklu (`Shards of the Realm`) `file:` adresini dosyaya çeviremiyordu.
- Çözüm: Ayar kaydedildi, kilit kaldırıldı. Her çözümden sonra yerel depo yolundaki boşluklar otomatik `%20`
  yapılıyor. Üretilen yerel depo her seferinde yeniden oluştuğu için `.gitignore`'a alındı.
- Doğrulama: Yeni APK'da FirebaseAnalytics, gms measurement, `libFirebaseCppApp/Analytics` ve `google_app_id` var.

**Ders:** "SDK eklendi" ile "veri geliyor" aynı şey değil. Paketin içine bakmadan hattın çalıştığını varsayma.

---

## 2026-12-13 · Veri onayı ve gizlilik (SHA-128, commit 509a5200, 1acce7a2)

**Ne:** Oyuncunun veri paylaşımı üzerindeki kontrolü, gizlilik politikası ve Play veri güvenliği formu.

**Süreç:**
- İlk sürüm: ilk açılışta resmi dilde bir izin penceresi. Onay verilene kadar Firebase hiçbir şey toplamıyordu,
  `first_open` dahil. Ret ya da geri alma veriyi sıfırlıyordu.
- Sonraki karar: Pencere kaldırıldı. Veri paylaşımı varsayılan olarak açık; oyuncu telefondaki Ayarlar'dan
  `Veri Paylaşımı` satırıyla kapatabiliyor, kapatınca cihazdaki analiz verisi sıfırlanıyor.
- İki sürümde de reklam kimliği ve reklam onayları kapalı. Oyunda reklam yok, kimlik kullanılmıyor.
- Gizlilik politikası Türkçe ve İngilizce, GitHub Pages'te: `altayburakhan.github.io/shards-privacy`.
  Play veri güvenliği formunun cevapları `Docs/PlayStore/veri_guvenligi.md` içinde.

**Neden:** Analitik verisi kişisel veri sayılır. Mağaza ve yasal gereklilikler hattın bir parçası, sonradan
eklenecek bir ayrıntı değil.

**Karşılaşılan:** Reklam kimliği (AD_ID) izni bir kütüphanenin manifest'inden geliyor ve silinmiyor. Play'e not
düşüldü (0.2.0 sürüm notu).

---

## 2026-12-13 · BigQuery KPI katmanı (SHA-129, commit 4c1efa6a, 3384d1fb)

**Ne:** Firebase'in ham olaylarından KPI üreten SQL katmanı (`Tools/analytics/sql`).

**Nasıl:**
- Firebase → BigQuery bağlantısı: konum US, ücretsiz sandbox. Günlük tablolar
  `analytics_<ID>.events_YYYYMMDD` adıyla, bir sonraki gün geliyor. Sandbox'ta tablolar 60 gün sonra siliniyor.
- `00_setup.sql`:
  - `shards_kpi` veri seti.
  - `p_str` ve `p_num` fonksiyonları: GA4 şemasında parametreler `event_params` dizisinde. Unity tam sayıları
    `int_value`'ya, süreleri `double_value`'ya yazıyor; `p_num` ikisini de okuyor.
  - `stg_events` görünümü: her olayı düz kolonlara açar. Intraday tabloları hariç tutar, açılırsa aynı olay iki kez
    sayılmasın diye.
- KPI sorguları 01–10: DAU, oturum süresi, D1/D3/D7 elde tutma, bölüm hunisi ve ölüm oranı, ölüm noktaları,
  sınıf karşılaştırması, koşu sonuçları ve yarım kalan koşular, kart seçimleri, atölye ekonomisi, ilk gün bırakma.

**Neden:** KPI sorguları yalnız `stg_events`'i okuyor. Ham şema değişirse tek bir yer düzeliyor.

**Karşılaştığım sorun: kartların gerçek seçilme oranı hesaplanamıyordu.** Yalnız seçilen kart gönderiliyordu;
ekranda sunulup seçilmeyen kartlar görünmüyordu. Bir kartın gerçekten tercih edilip edilmediği ancak
"seçildiği teklif / göründüğü teklif" oranıyla anlaşılır.
- Çözüm: `upgrade_chosen` olayı ekrandaki kartları da gönderiyor (`offered_1..n`, `offer_size`, `rerolls`).
  Kartlar yeniden atıldıysa son hali gidiyor.
- `stg_events`'e `offered` dizisi eklendi. `08_upgrade_picks` artık gerçek seçilme oranını hesaplıyor ve sunulup
  hiç seçilmeyen kartları da listeliyor.

**Ders:** Analiz sorusunu olay tasarımından önce yaz. Hangi soruyu soracağını bilmezsen gereken veriyi toplamazsın.

---

## 2026-12-15 · İlk gerçek veri ve veri kalitesi bulguları

**Ne:** İlk günlük tablo (`events_20261213`) geldi. Kurulumu çalıştırıp veriyi inceledim.

**Nasıl:**
- WSL'e Google Cloud CLI kuruldu (`~/google-cloud-sdk`, `bq` dahil).
- Giriş sorunu: `gcloud auth login --no-launch-browser` doğrulama kodunu terminalden okumaya çalışıyor; etkileşimsiz
  kabukta `EOFError` ile çöktü. Çözüm: normal akış, yani tarayıcı `localhost:8085`'e dönüyor. WSL2 bu adresi
  Windows'a yönlendirdiği için kod yapıştırmaya gerek kalmadı.
- `00_setup.sql`, veri setinin gerçek adıyla (`analytics_568207402`) çalıştırıldı.

**İlk veri (13 Aralık):**
- 3 kullanıcı kimliği ama 2 telefon. Hepsi Savaşçı oynamış.
- 9 koşu: 6 ölüm, 0 zafer, 3 koşunun sonu yok.
- Ölümler: goblin 4, iskelet 1, tuzak 1.
- Bir oyuncu iki kez 1. bölümü %47 ve %10 canla bitirmiş, 2. bölüme girdikten 11 ve 7 saniye sonra ölmüş.
- 14 Aralık: aynı oyuncu ertesi gün geri gelmiş, ilk D1 dönüşü.

**Veri kalitesi bulguları (asıl öğrendiklerim):**
1. **Yarım kalan koşular.** Koşu sonu yalnız `OnApplicationQuit`'te kaydediliyor. Android'de uygulama arka plandan
   kaydırılıp kapatılınca bu genellikle çalışmıyor, `run_end` hiç gitmiyor. Çözüm adayı: koşuyu
   `OnApplicationPause`'da da kaydetmek. Henüz yapılmadı.
2. **Yeniden kurulum yeni kullanıcı demek.** Oyun silinip kurulunca yeni bir `user_pseudo_id` geliyor; aynı kişi
   iki oyuncu sayılıyor. Küçük örneklemde DAU'yu ve retention'ı şişirir.
3. **Geliştirme sürümü karışıyor.** `app_version = 1.0` olan eski geliştirici build'i gerçek veriye karışmış.
   KPI'larda sürüm süzgeci gerekli.
4. **Sürüm ile şema uyumu.** Telefondaki 0.2.0, `offered` alanlarını ekleyen değişiklikten önce derlenmiş; alan boş.
   Şema değişikliği ancak yeni build yayılınca veri getiriyor.

**Ders:** İlk gerçek veri, analizden önce ölçüm hatalarını gösteriyor. Veri kalitesi kontrolü hattın ilk KPI'ı.

---

## 2026-12-15 · Ne kadar veri yeter? Sentetik yerine herkese açık gerçek veri

**Soru:** Kaç oyuncunun kaç gün oynaması anlamlı bir veri kaynağı olur?

**Hesap (kabaca, %95 güven):**

| Analiz | Gereken |
|---|---|
| Hattın çalıştığını göstermek | 1 oyuncu |
| Bölüm hunisi, ölüm noktaları | ~50–100 oyuncu |
| D1/D7 retention | Haftalık kohort başına ~100 yeni oyuncu, 2–3 hafta (n=100, p=0,3 için ±9 puan) |
| Sınıf karşılaştırması, A/B testi | Kol başına ~300+ oyuncu (10 puanlık farkı görmek için) |

Shards'ın bu sayılara kısa sürede ulaşması gerçekçi değil. Play'in kapalı testi kişisel hesaplarda yaklaşık
12 test kullanıcısıyla 14 gün istiyor; bu küçük ama düzenli gerçek veri sağlar.

**Önceki plan (SHA-130):** Denge simülasyonundan, Firebase şemasında ve açıkça "sentetik" etiketli veri üretmek.

**Yeni karar:** Sentetik veri yerine Firebase'in herkese açık oyun verisi, **Flood-It!**
(`firebase-public-project.analytics_153293282.events_*`):
- 15.175 gerçek oyuncu, 5,7 milyon olay, 2018-06-12 → 2018-10-03, 37 olay türü.
- Shards ile **birebir aynı şema** (Firebase → GA4 dışa aktarımı). KPI katmanı küçük bir uyarlama görünümüyle
  bu veriye de çalışır.
- Oyun olayları var: `level_start / complete / fail / retry / reset`, `spend_virtual_currency`, `use_extra_steps`,
  `first_open`.

**Neden:**
- Gerçek veri, sentetik veriden her zaman daha inandırıcı.
- game-data projesi zaten sentetik veriyle; ikinci bir sentetik proje yeni bir şey göstermez.
- Hikâye "aynı KPI katmanını 15 bin oyunculu gerçek bir mobil oyunda ve kendi oyunumda çalıştırdım" oluyor:
  ölçek Flood-It'ten, ürün sahipliği Shards'tan geliyor.
- Maliyet sorun değil: veri birkaç GB, ücretsiz kota ayda 1 TB sorgu.

**Sıradaki adımlar:**
1. `shards_kpi` içine Flood-It uyarlama görünümü.
2. KPI'ları Flood-It'te çalıştırıp bulguları çıkarmak.
3. Looker Studio, iki kaynak için ayrı sekme.
4. Herkese açık analitik reposu: SQL, olay sözlüğü, bulgular, dashboard linki. Oyun kodu gizli kalır.

---

## 2026-12-15 · Repo herkese açık: README ve temizlik

**Ne:** GitHub'daki proje reposu herkese açıldı. Ana sayfaya bir README yazıldı ve repo, projeye ait olmayan
dosyalardan temizlendi.

**Nasıl:**
- README İngilizce, portföy sayfasıyla aynı çizgide: oyun, teknik yapı, veri hattı, karşılaşılan sorunlar,
  öğrenilenler, yol haritası, proje yapısı, nasıl açılır, kullanılan araçlar.
- README'deki görseller `Marketing/` altındaki Git LFS dosyaları. GitHub bunları README'de sorunsuz gösteriyor.
- Kişisel çalışma notu `Agent.md` repodan çıkarıldı. Yerel not dosyaları `.gitignore`'a eklendi, bir daha
  yanlışlıkla commit'lenmesinler diye.

**Neden:** Repo artık bir işe alımcının açacağı sayfa. İlk ekranda projenin ne olduğu, nasıl yapıldığı ve nelerin
öğrenildiği görünmeli.

---

## 2026-12-15 · Flood-It uyarlaması: aynı KPI katmanı, gerçek ölçek (SHA-130)

**Ne:** Firebase'in herkese açık Flood-It! verisini, Shards'ın KPI sorgularının hiç değişmeden çalışacağı bir
görünüme dönüştürmek.

**Nasıl:**
- `Tools/analytics/sql/floodit/00_setup_floodit.sql`: `floodit_kpi` veri seti ve `stg_events` görünümü.
  Kolonlar, `shards_kpi.stg_events` ile birebir aynı ad ve tipte.
- Olay eşlemesi:
  - İlerleme modu (numaralı bölümler) = `class 'progress'`: `level_start`, `level_complete`, `level_fail` →
    `player_death` (öldüren: `out_of_moves`).
  - Hızlı oyun (tek tahta, S/M/L) = `class 'quickplay'`. Her tahta bir "koşu": `level_start_quickplay` →
    `run_start`, `complete / fail / reset` → `run_end` (`victory / death / restart`).
  - Ek hamle harcaması → `gold_spent`.
- `Tools/analytics/run_kpi.sh shards|floodit [sorgu]`: aynı SQL dosyasını hangi veri setinde çalıştıracağını seçer.
- Shards'a özgü kavramlar (boss, kart, parşömen, atölye) NULL kalıyor. 06, 08 ve 09 numaralı sorgular bu veride
  anlamsız.

**Karşılaştığım sorunlar:**
1. **Oturum kimliği yok.** 2018 dışa aktarımında `ga_session_id` parametresi bulunmuyor. Oturumu, kullanıcının o
   ana kadarki `session_start` sayısıyla türettim (pencere fonksiyonu). Veri penceresi başlamadan açılmış
   oturumların kalıntısı 0 alıyordu, onları NULL yaptım.
2. **Aynı parametre, farklı tipler.** `level` bazı sürümlerde `int_value`, bazılarında `double_value`'da, bazı
   olaylarda hiç yok ama `level_name` (`level_27`) var. Shards için yazdığım `p_num` iki sayı tipini zaten
   okuyordu; ad metninden sayı çıkarmayı yedek olarak ekledim.
3. **Koşuları eşleştirmek.** `07_run_outcomes` başlangıç ve bitişi `run_number` ile eşliyor, Flood-It'te böyle bir
   alan yok. Her olaya, kullanıcının o ana kadarki tahta başlangıç sayısını verdim; bitiş olayı son başlayan
   tahtanın numarasını alıyor.
4. **İlk sonuçta koşuların %54'ü "yarım" çıktı.** Sebep: tahtayı baştan başlatma (`level_reset_quickplay`)
   eşlenmemişti. `restart` olarak eşleyince yarım kalanlar %43'e indi.
5. **En önemlisi: veri tam değil, örneklem.** DAU bazı günler aniden iki katına çıkıp yeni oyuncu 0 görünüyordu.
   Gün gün sayınca 114 günün her birinde **tam 50.000 olay** vardı. Yani veri seti günlük örneklenmiş. Çoğu gün
   ~485 kullanıcı, kullanıcı başına ~106 olay. 5 günde ise ~1.235 kullanıcı, kullanıcı başına ~40 olay ve neredeyse
   hiç `first_open` yok: örneklem o günlerde farklı çekilmiş.
   - Sonuç: Mutlak sayılar (DAU, yeni oyuncu) güvenilmez. Oranlar (bölüm başına başarısızlık, sonuç dağılımı) daha
     sağlam. Retention, kullanıcıların bazı günlerdeki etkinliği örnekleme girmediği için olduğundan düşük çıkar.
     "Yarım kalan" tahtaların bir kısmı da bitiş olayı örnekleme girmediği için yarım görünüyor olabilir.

**İlk bulgular (yorumlar sınırlamalarla birlikte):**
- **Bölüm hunisi zorluk duvarlarını gösteriyor.** 1–4. bölümlerde başarısızlık oranı %0–5. **5. bölümde birden %28**
  ve 9. bölüme kadar artıyor (%41). 11–15 yine kolay (%0–2). Sonra 18, 20 ve 25–27'de yeni sıçramalar var.
  **27. bölüm bir duvar:** 731 oyuncu 6.629 kez başlamış (oyuncu başına ~9 deneme), başarısızlık %57.
  Testere dişi bir zorluk eğrisi: her "bölümün" sonu zor, başı nefes aldırıyor.
- **Bırakma:** 1. bölümü başlatanların %34'ü 9. bölüme, %18'i 21. bölüme ulaşıyor. En büyük kayıp 4 ile 10 arası.
- **Hızlı oyun tahtaları:** %25 kazanma, %19 hamle biterek kaybetme, %13 baştan başlatma, %43 sonu görünmeyen.
- **Retention:** İlk açılışı 26 Eylül'den önce olan 3.998 oyuncuda D1 %19,8, D7 %5,3. Android ve iOS neredeyse
  aynı. Örneklem yüzünden gerçek değerden düşük olmalı.

**Ders:** Herkese açık bir veri setini kullanmadan önce "bu veri nasıl üretilmiş?" diye sor. Günlük olay sayısına
bakmak bir dakika sürdü ve bütün mutlak KPI'ların yorumunu değiştirdi.

**Sıradaki:** Flood-It bulgularını derinleştirme (zorluk duvarında ek hamle kullanımı, duvara takılanların geri
dönüp dönmediği), Looker Studio, Shards'ın kendi verisiyle yan yana karşılaştırma.

---

## 2026-12-15 · Kapanan uygulamada koşu sonu ve Pes Et (SHA-236)

**Ne:** Uygulama arka plana gidince `run_end` artık "background" sonucuyla yazılıyor. Duraklatma penceresine Pes Et
düğmesi eklendi; koşu `run_end` "surrender" ile bitiyor.

**Nasıl:** `RunTelemetry.OnApplicationPause(true)` etkin koşuyu "background" ile kapatıyor. Oyuncu geri dönerse
(`OnApplicationPause(false)`) koşu aynı `run_number` ile sürüyor ve gerçek sonu ayrı bir `run_end` olarak geliyor. SQL
tarafında 06, 07 ve 08 her koşunun **son** `run_end`'ini alıyor
(`QUALIFY ROW_NUMBER() OVER (PARTITION BY user_pseudo_id, run_number ORDER BY event_ts DESC) = 1`). Pes Et karakteri
`Health.Kill()` ile öldürüyor, böylece run sonu ekranı ve altın hesabı ölümle aynı yoldan geçiyor. Telemetri bunu önceden
bildiği için `player_death` yazmıyor; öldüren "surrender" olsaydı düşman ölüm istatistiklerini kirletirdi.

**Neden:** İlk gerçek veride 9 koşunun 3'ü sonsuz kalmıştı. Android, kaydırılıp kapatılan uygulamada
`OnApplicationQuit`'i çağırmıyor; arka plana geçiş ise güvenilir bir şekilde geliyor.

**Karşılaşılan / çözüm:**
- **Seçenek 1:** Arka plana geçişte koşuyu tamamen bitirmek. Ekran kilidi bile koşuyu bitirirdi ve oyuncu dönünce
  gerçek sonuç kaybolurdu.
- **Seçenek 2:** Koşu durumunu diske yazıp bir sonraki açılışta göndermek. Firebase o an hazır olmayabilir, ayrıca
  oyuncu bir daha açmazsa veri yine kaybolur.
- **Seçim:** Arka planda "geçici son" yazıp analizde son kaydı geçerli saymak. Yan etki: 06'daki `QUALIFY`, `GROUP BY`
  ile aynı seviyede çalışmadı ("Expected end of input but got keyword GROUP"). Çözüm, tekilleştirmeyi alt sorguya
  almak oldu.

**Ders:** Mobilde "uygulama kapandı" diye bir olaya güvenme; "arka plana gitti" anı son güvenilir an. Veriyi
düzeltmek, toplamayı mükemmelleştirmekten çoğu zaman daha ucuz.

## 2026-12-17 · Koşuya bölge bilgisi (SHA-266)

**Ne:** `run_start` ve `run_end` olaylarına `region` parametresi eklendi (ör. `silent_dungeon`; test koşusu `none`).

**Nasıl:** Koşu artık bir bölgede geçiyor (12 bölüm, 4/8/12'de boss). `DungeonRun.Region` koşu başında seçili bölgeden
dolar; `RunTelemetry` onu okuyup yazıyor. `total_levels` 24'ten 12'ye indi.

**Neden:** Bölgeler eklenince kazanma oranı, ilerleme ve churn bölge bölge ayrılmadan karşılaştırılamaz.

**Dikkat:** Bu sürümden önceki veride `total_levels = 24`, sonrakinde 12. İlerleme oranını (`level / total_levels`) sürüm
ya da `region` parametresiyle ayırarak hesapla; eski koşularda `region` yok (NULL = eski 24 bölümlük koşu).

## Açık işler
- [x] Yarım kalan koşu: `run_end` arka plana geçişte de yazılıyor (SHA-236). Yeni APK ile `offered` verisi de gelecek.
- [ ] KPI sorgularına sürüm süzgeci: geliştirici build'i (`1.0`) hariç.
- [ ] 2. bölüm başında ölümler: can bölüm geçişinde doluyor mu, düşman girişte mi bekliyor?
- [x] Flood-It uyarlaması (`floodit_kpi.stg_events`, `run_kpi.sh`).
- [ ] Flood-It analizini derinleştirme ve Looker Studio dashboard'u (SHA-130).
- [ ] Analiz raporu (SHA-131).
