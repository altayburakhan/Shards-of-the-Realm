-- Flood-It uyarlaması (SHA-130)
-- Firebase'in herkese açık örnek verisi: Flood-It! adlı gerçek bir mobil bulmaca oyunu, 2018-06-12 → 2018-10-03,
-- yaklaşık 15 bin oyuncu (Android + iOS). Şema Shards'ın ham verisiyle aynı (Firebase → GA4 dışa aktarımı).
--
-- Bu dosya `floodit_kpi` veri setinde, Shards'ın `shards_kpi.stg_events` görünümüyle AYNI kolonlara sahip bir
-- `stg_events` görünümü kurar. KPI sorguları (01..10) değişmeden, yalnız veri seti adı değiştirilerek çalışır:
--   sed 's/shards_kpi\.stg_events/floodit_kpi.stg_events/' 03_retention.sql | bq query --use_legacy_sql=false
-- (Tools/analytics/run_kpi.sh bunu yapar.)
--
-- Olay eşlemesi (Flood-It → Shards sözlüğü):
--   İlerleme modu (numaralı bölümler)  → class = 'progress'
--     level_start                    → level_start
--     level_complete                 → level_complete
--     level_fail                     → player_death   (killer = 'out_of_moves': hamle bitti)
--   Hızlı oyun (tek tahta, S/M/L)      → class = 'quickplay', subclass = tahta boyu
--     level_start_quickplay          → run_start
--     level_complete_quickplay       → run_end, result = 'victory'
--     level_fail_quickplay           → run_end, result = 'death'
--     level_reset_quickplay          → run_end, result = 'restart' (oyuncu tahtayı baştan başlattı)
--   Ekonomi
--     spend_virtual_currency / use_extra_steps → aynı adla; gold_spent = harcanan ek hamle (value)
--   Diğer olaylar (session_start, first_open, user_engagement, app_remove, ...) aynen geçer.
--
-- Karşılaşılan farklar:
--   * 2018 verisinde ga_session_id parametresi yok. Oturum kimliği, kullanıcının o ana kadarki session_start
--     sayısından türetilir (her session_start yeni oturum açar).
--   * `level` parametresi uygulama sürümüne göre int_value ya da double_value'da; bazı olaylarda hiç yok ama
--     level_name ('level_27') var. Üçü sırayla denenir.
--   * Shards'ta olmayan kavramlar (boss, kart, parşömen, atölye) NULL kalır; ilgili KPI'lar (06, 08, 09) bu veride
--     anlamsızdır.

CREATE SCHEMA IF NOT EXISTS `shards-of-the-realm.floodit_kpi`
OPTIONS (location = 'US', description = 'Flood-It! herkese açık Firebase verisi, Shards KPI şemasına uyarlanmış (SHA-130)');

CREATE OR REPLACE VIEW `shards-of-the-realm.floodit_kpi.stg_events` AS
WITH raw AS (
  SELECT
    PARSE_DATE('%Y%m%d', event_date) AS event_date,
    TIMESTAMP_MICROS(event_timestamp) AS event_ts,
    event_name AS raw_name,
    user_pseudo_id,
    CAST(`shards-of-the-realm.shards_kpi.p_num`(event_params, 'engagement_time_msec') AS INT64) AS engagement_msec,
    COALESCE(
      CAST(`shards-of-the-realm.shards_kpi.p_num`(event_params, 'level') AS INT64),
      SAFE_CAST(REGEXP_EXTRACT(`shards-of-the-realm.shards_kpi.p_str`(event_params, 'level_name'), r'(\d+)$') AS INT64)
    ) AS level,
    `shards-of-the-realm.shards_kpi.p_str`(event_params, 'board') AS board,
    CAST(`shards-of-the-realm.shards_kpi.p_num`(event_params, 'value') AS INT64) AS value,
    app_info.version AS app_version,
    device.mobile_model_name AS device_model,
    device.operating_system_version AS os_version,
    geo.country AS country,
    platform
  FROM `firebase-public-project.analytics_153293282.events_*`
),
mapped AS (
  SELECT
    *,
    CASE raw_name
      WHEN 'level_fail'               THEN 'player_death'
      WHEN 'level_start_quickplay'    THEN 'run_start'
      WHEN 'level_complete_quickplay' THEN 'run_end'
      WHEN 'level_fail_quickplay'     THEN 'run_end'
      WHEN 'level_reset_quickplay'    THEN 'run_end'
      ELSE raw_name
    END AS event_name,
    CASE
      WHEN raw_name IN ('level_start', 'level_complete', 'level_fail', 'level_retry', 'level_reset', 'level_end')
        THEN 'progress'
      WHEN ENDS_WITH(raw_name, '_quickplay') THEN 'quickplay'
    END AS class
  FROM raw
)
SELECT
  event_date,
  event_ts,
  event_name,
  user_pseudo_id,
  -- ga_session_id yok: kullanıcının o ana kadarki session_start sayısı. Veri penceresi başlamadan açılmış
  -- oturumun kalıntısı (ilk session_start'tan önceki olaylar) 0 alır, oturum sayılmasın diye NULL yapılır.
  NULLIF(COUNTIF(raw_name = 'session_start') OVER (
    PARTITION BY user_pseudo_id ORDER BY event_ts
    ROWS BETWEEN UNBOUNDED PRECEDING AND CURRENT ROW), 0)                     AS session_id,
  engagement_msec,
  class,
  IF(class = 'quickplay', board, NULL)                                        AS subclass,
  IF(class = 'progress', level, NULL)                                         AS level,
  CAST(NULL AS INT64)                                                         AS total_levels,
  -- Hızlı oyunda her tahta bir "koşu": kullanıcının o ana kadarki tahta başlangıç sayısı (bitiş olayı da son
  -- başlayan tahtanın numarasını alır, 07_run_outcomes başlangıç ve bitişi bununla eşler)
  IF(class = 'quickplay', COUNTIF(raw_name = 'level_start_quickplay') OVER (
    PARTITION BY user_pseudo_id ORDER BY event_ts
    ROWS BETWEEN UNBOUNDED PRECEDING AND CURRENT ROW), NULL)                 AS run_number,
  CAST(NULL AS BOOL)                                                          AS is_boss,
  CAST(NULL AS FLOAT64)                                                       AS duration_s,
  CAST(NULL AS FLOAT64)                                                       AS hp_pct,
  IF(event_name = 'player_death', 'out_of_moves', NULL)                       AS killer,
  CAST(NULL AS FLOAT64)                                                       AS level_time_s,
  CAST(NULL AS FLOAT64)                                                       AS run_time_s,
  CAST(NULL AS STRING)                                                        AS boss,
  CAST(NULL AS STRING)                                                        AS upgrade,
  CAST(NULL AS INT64)                                                         AS offer_size,
  CAST(NULL AS INT64)                                                         AS offer_rerolls,
  CAST([] AS ARRAY<STRING>)                                                   AS offered,
  CAST(NULL AS STRING)                                                        AS scroll,
  CASE raw_name
    WHEN 'level_complete_quickplay' THEN 'victory'
    WHEN 'level_fail_quickplay'     THEN 'death'
    WHEN 'level_reset_quickplay'    THEN 'restart'
  END                                                                         AS result,
  CAST(NULL AS INT64)                                                         AS gold,
  CAST(NULL AS INT64)                                                         AS upgrades,
  CAST(NULL AS INT64)                                                         AS scrolls,
  CAST(NULL AS STRING)                                                        AS piece,
  CAST(NULL AS INT64)                                                         AS craft_progress,
  CAST(NULL AS INT64)                                                         AS craft_tier,
  CAST(NULL AS BOOL)                                                          AS craft_ascension,
  IF(raw_name IN ('spend_virtual_currency', 'use_extra_steps'), value, NULL)  AS gold_spent,
  CAST(NULL AS INT64)                                                         AS bank_after,
  app_version,
  device_model,
  os_version,
  country,
  platform
FROM mapped;
