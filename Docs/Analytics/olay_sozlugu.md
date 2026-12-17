# Shards of the Realm: Analiz Olay Sözlüğü (Event Taxonomy)

Sürüm 1 (SHA-126). Platform: mobil (Android, sonra iOS) üzerinde Firebase Analytics, ardından BigQuery aktarımı.
PC sürümünde analiz kapalıdır.
Sürüm 1.1 (SHA-128): toplama varsayılan açık; oyuncu telefon Ayarlar → Veri Paylaşımı ile kapatabilir, kapatınca cihazdaki analiz verisi sıfırlanır ve olay gitmez.

Kod: `Assets/_Project/Scripts/Core/Analytics/` (Telemetry, TelemetryEvents), `World/RunTelemetry.cs`,
`World/Crafting/CraftedGear.cs` (üretim).

## Kurallar

- Adlar `snake_case`, en çok 40 karakter; metin değeri en çok 100 karakter; olay başına en çok 25 parametre.
- Süreler saniye cinsindendir ve oyun zamanıyla ölçülür (`Time.time`), bu yüzden duraklatma menüsü süreye eklenmez.
- `level` 1'den başlar. Normal koşuda 24 bölüm vardır (`total_levels`), boss odası `is_boss = 1` ile işaretlenir.
- Bir olayın adı ya da anlamı değişirse bu dosyaya yeni sürüm satırı eklenir. Eski veri sorgularda ayrı tutulur.

## Firebase'in kendi topladıkları

| Olay | KPI |
|---|---|
| `first_open` | Yeni kullanıcı, kohort başlangıcı (D1/D7 elde tutma) |
| `session_start` | Oturum sayısı, DAU/MAU |
| `user_engagement` (`engagement_time_msec`) | Oturum süresi, günlük oynama süresi |

## Oyun olayları

| Olay | Ne zaman | Parametreler | Hangi soruya cevap verir |
|---|---|---|---|
| `run_start` | Koşunun ilk bölümü başlarken | `class`, `run_number` (cihazdaki kaçıncı koşu), `scene`, `region` (SHA-266: bölge kimliği, ör. `silent_dungeon`; bölgesiz test koşusu `none`) | Koşu/oturum, sınıf tercihi, ilk koşu hunisi |
| `level_start` | Her bölüm başında | `class`, `level`, `total_levels` | Bölüm hunisi (her bölüme ulaşan oyuncu) |
| `level_complete` | Bölümden çıkış başlarken | `class`, `level`, `is_boss`, `duration_s`, `hp_pct` | Bölüm süresi, zorluk (kalan can) |
| `player_death` | Oyuncu ölünce | `class`, `level`, `is_boss`, `killer`, `level_time_s`, `run_time_s` | Ölüm ısı haritası: hangi bölümde, kimin elinden |
| `boss_start` | Boss doğunca (ara boss dahil) | `class`, `level`, `boss` | Boss'a ulaşma oranı |
| `boss_defeated` | Boss yenilince | `class`, `level`, `boss`, `duration_s`, `hp_pct` | Boss zorluğu, yenme süresi |
| `upgrade_chosen` | Gelişme seçilince | `class`, `level`, `upgrade`, `offer_size`, `rerolls`, `offered_1`..`offered_n` (ekrandaki kartlar, yeniden atmadan sonraki son hâli) | Sunulduğunda seçilme oranı (pick rate), güçlü/zayıf gelişmeler |
| `scroll_gained` | Parşömen alınınca | `class`, `level`, `scroll` | Ganimet dağılımı |
| `item_crafted` | Atölyede üretim/yükseltme | `class`, `subclass`, `piece`, `progress`, `tier`, `ascension`, `gold_spent`, `bank_after` | Crafting ekonomisi, altın harcama (sink) |
| `run_end` | Koşu bitince | `class`, `region`, `result` (`victory`/`death`/`quit`/`restart`/`surrender`/`background`; SHA-236: `background` uygulama arka plana gidince yazılır, oyuncu dönerse koşunun gerçek sonu ayrı bir `run_end` olur, analizde koşunun son `run_end`'i geçerli; `surrender` duraklatmadaki Pes Et, ardından `player_death` gelmez), `run_number`, `level`, `total_levels`, `run_time_s`, `gold`, `upgrades`, `scrolls` | Kazanma oranı, ortalama ilerleme, koşu süresi |

`killer` değerleri: düşman tanımının kimliği (ör. `skeleton_archer`), boss asset adı ya da kaynağı olmayan hasarda
`env_<tür>` (tuzak, kanama vb.).

`run_start` olup `run_end` olmayan koşular, oyunun koşu ortasında kapatıldığını gösterir (uygulama arka planda
sonlandırıldı). Bu koşular kopuş (churn) analizinde ayrıca sayılır.

## Kullanıcı özellikleri (user properties)

| Özellik | Değer |
|---|---|
| `last_class` | Son koşunun sınıfı (`warrior` / `mage`) |

## KPI tanımları

| KPI | Tanım |
|---|---|
| DAU | Gün içinde `session_start` gönderen tekil `user_pseudo_id` sayısı |
| D1 / D7 elde tutma | `first_open` gününden 1 / 7 gün sonra `session_start` gönderen kullanıcıların oranı |
| Oturum süresi | Oturum başına toplam `engagement_time_msec` |
| Bölüm hunisi | `level_start`'ı her `level` için gönderen tekil kullanıcı ÷ `level = 1` gönderen tekil kullanıcı |
| Bölüm ölüm oranı | Bir `level`'deki `player_death` ÷ o `level`'deki `level_start` |
| Kazanma oranı | `result = victory` olan `run_end` ÷ tüm `run_end` |
| Gelişme seçim oranı (pick rate) | Kartın `upgrade` olarak seçildiği teklif ÷ kartın `offered_*` içinde göründüğü teklif (0.2.1 ve sonrası) |

## Geliştirirken

Editörde **Tools/Shards/Analiz/Olayları Konsola Yaz** açıksa, Play'de olaylar konsola `[Telemetry]` ile yazılır.
