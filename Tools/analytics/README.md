# Shards of the Realm: oyun analitiği

Telefondaki oyun olayları Firebase Analytics'e, oradan günlük olarak BigQuery'ye gider. Bu klasör BigQuery
tarafındaki KPI katmanıdır (SHA-129). Olay ve parametre tanımları: `Docs/Analytics/olay_sozlugu.md`.

```
Unity (Telemetry.Log) → Firebase Analytics → BigQuery: analytics_<ID>.events_YYYYMMDD (ham, GA4 şeması)
                                                      → shards_kpi.stg_events (düz görünüm)
                                                      → KPI sorguları (01..10) → Looker Studio (SHA-130)
```

## Kurulum

1. Firebase konsolu → Proje ayarları → Entegrasyonlar → **BigQuery → Bağla**. Google Analytics aktarımı açık,
   konum **US**. Ücretsiz plan BigQuery sandbox'ı kullanır: tablolar 60 gün sonra silinir, günlük aktarım bir
   sonraki gün gelir.
2. İlk günlük tablo geldikten sonra BigQuery konsolunda `shards-of-the-realm` altında `analytics_<ID>` veri seti
   görünür. `sql/00_setup.sql` içindeki `analytics_XXXXXXXXX` yerine bu adı yaz ve çalıştır: `shards_kpi` veri seti,
   parametre fonksiyonları ve `stg_events` görünümü kurulur.
3. KPI sorgularını sırayla çalıştır.

## KPI sorguları

| Dosya | Soru |
|---|---|
| `01_dau.sql` | Günlük aktif ve yeni oyuncu |
| `02_sessions.sql` | Oturum süresi (ortalama, medyan), oturum başına koşu |
| `03_retention.sql` | first_open kohortlarına göre D1 / D3 / D7 elde tutma |
| `04_level_funnel.sql` | Bölüm hunisi ve bölüm başına ölüm oranı, sınıfa göre |
| `05_deaths.sql` | Hangi bölümde hangi düşman öldürüyor |
| `06_class_comparison.sql` | Savaşçı ve Büyücü: kazanma oranı, ilerleme, koşu süresi |
| `07_run_outcomes.sql` | Koşu sonuçları ve yarım bırakılan koşular |
| `08_upgrade_picks.sql` | Kart seçim payı ve seçimden sonraki koşu sonucu |
| `09_crafting_economy.sql` | Atölyede altın harcaması (gold sink) |
| `10_first_session_dropoff.sql` | Geri dönmeyen oyuncular ilk gün nerede bırakıyor |

## Flood-It: aynı KPI'lar gerçek ölçekte (SHA-130)

Kendi oyunumda oyuncu az olduğu için aynı KPI katmanı Firebase'in herkese açık örnek verisinde de çalışır:
Flood-It! (`firebase-public-project.analytics_153293282`), 2018 yazı, ~15 bin oyuncu, Android + iOS. Şema aynı.

- `sql/floodit/00_setup_floodit.sql`: `floodit_kpi.stg_events` görünümü, `shards_kpi.stg_events` ile aynı kolonlar.
  Olay eşlemesi dosyanın başında (ör. `level_fail` → `player_death`, hızlı oyun tahtaları → `run_start / run_end`).
- `run_kpi.sh`: KPI sorgularını seçilen veri setinde çalıştırır.

```
./run_kpi.sh shards  03_retention     # kendi oyunum
./run_kpi.sh floodit 04_level_funnel  # Flood-It
./run_kpi.sh floodit                  # 01..10 hepsi
```

Dikkat: Flood-It verisi tam değil, **günlük örneklem** (her gün tam 50.000 olay). Mutlak sayılar (DAU, yeni oyuncu)
güvenilmez, bazı günlerde örneklem farklı çekildiği için yeni oyuncu 0 görünür. Oran tipindeki KPI'lar (bölüm başına
başarısızlık, koşu sonucu dağılımı) daha sağlam; retention örneklem yüzünden olduğundan düşük çıkar. 06, 08, 09 bu
veride anlamsızdır (sınıf, kart, atölye yok).

## Notlar

- Oyuncu Ayarlar → Veri Paylaşımı'nı kapatırsa olay gönderilmez; analiz yalnız paylaşımı açık oyuncuları kapsar.
- `08`: oyun sunulan seçenekleri göndermediği için gerçek seçilme oranı (offered → picked) hesaplanamaz.
  Bunun için `upgrade_offered` olayı eklenmeli (olay sözlüğüne sürüm notuyla).
- Sentetik veri (SHA-130) aynı şemada ayrı bir veri setine yüklenir, `stg_events` gibi bir görünümle okunur;
  gerçek veriyle karışmaz ve dashboard'da "synthetic" diye etiketlenir.
