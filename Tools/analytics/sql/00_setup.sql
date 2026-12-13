-- Shards of the Realm: KPI katmanı kurulumu (SHA-129)
-- Firebase'in BigQuery aktarımı ham olayları `analytics_<ID>.events_YYYYMMDD` tablolarına yazar (GA4 şeması:
-- her olay bir satır, parametreler event_params dizisinde). Bu dosya `shards_kpi` veri setini, parametre okuyan
-- yardımcı fonksiyonları ve olayları düz kolonlara açan `stg_events` görünümünü kurar. KPI sorguları (01..10)
-- yalnız `stg_events`'i okur: ham şema değişirse tek yer düzelir.
--
-- Çalıştırmadan önce: analytics_XXXXXXXXX yerine Firebase'in açtığı veri setinin adını yaz
-- (BigQuery konsolunda proje altında görünür).

CREATE SCHEMA IF NOT EXISTS `shards-of-the-realm.shards_kpi`
OPTIONS (location = 'US', description = 'Shards of the Realm KPI katmanı (SHA-129)');

-- Metin parametresi.
CREATE OR REPLACE FUNCTION `shards-of-the-realm.shards_kpi.p_str`(params ANY TYPE, k STRING) AS (
  (SELECT p.value.string_value FROM UNNEST(params) AS p WHERE p.key = k LIMIT 1)
);

-- Sayı parametresi: oyun tam sayıları int_value'ya, süreleri double_value'ya yazar; ikisini de okur.
CREATE OR REPLACE FUNCTION `shards-of-the-realm.shards_kpi.p_num`(params ANY TYPE, k STRING) AS (
  (SELECT COALESCE(p.value.double_value, p.value.float_value, CAST(p.value.int_value AS FLOAT64))
   FROM UNNEST(params) AS p WHERE p.key = k LIMIT 1)
);

CREATE OR REPLACE VIEW `shards-of-the-realm.shards_kpi.stg_events` AS
SELECT
  PARSE_DATE('%Y%m%d', event_date)                          AS event_date,
  TIMESTAMP_MICROS(event_timestamp)                         AS event_ts,
  event_name,
  user_pseudo_id,
  CAST(`shards-of-the-realm.shards_kpi.p_num`(event_params, 'ga_session_id') AS INT64) AS session_id,
  CAST(`shards-of-the-realm.shards_kpi.p_num`(event_params, 'engagement_time_msec') AS INT64) AS engagement_msec,
  -- Oyun parametreleri (Docs/Analytics/olay_sozlugu.md)
  `shards-of-the-realm.shards_kpi.p_str`(event_params, 'class')    AS class,
  `shards-of-the-realm.shards_kpi.p_str`(event_params, 'subclass') AS subclass,
  CAST(`shards-of-the-realm.shards_kpi.p_num`(event_params, 'level') AS INT64)        AS level,
  CAST(`shards-of-the-realm.shards_kpi.p_num`(event_params, 'total_levels') AS INT64) AS total_levels,
  CAST(`shards-of-the-realm.shards_kpi.p_num`(event_params, 'run_number') AS INT64)   AS run_number,
  `shards-of-the-realm.shards_kpi.p_num`(event_params, 'is_boss') = 1                  AS is_boss,
  `shards-of-the-realm.shards_kpi.p_num`(event_params, 'duration_s')                   AS duration_s,
  `shards-of-the-realm.shards_kpi.p_num`(event_params, 'hp_pct')                       AS hp_pct,
  `shards-of-the-realm.shards_kpi.p_str`(event_params, 'killer')                       AS killer,
  `shards-of-the-realm.shards_kpi.p_num`(event_params, 'level_time_s')                 AS level_time_s,
  `shards-of-the-realm.shards_kpi.p_num`(event_params, 'run_time_s')                   AS run_time_s,
  `shards-of-the-realm.shards_kpi.p_str`(event_params, 'boss')                         AS boss,
  `shards-of-the-realm.shards_kpi.p_str`(event_params, 'upgrade')                      AS upgrade,
  CAST(`shards-of-the-realm.shards_kpi.p_num`(event_params, 'offer_size') AS INT64)    AS offer_size,
  CAST(`shards-of-the-realm.shards_kpi.p_num`(event_params, 'rerolls') AS INT64)       AS offer_rerolls,
  -- Seçim anında ekranda sunulan kartlar (offered_1..offered_n), sırasıyla.
  ARRAY(SELECT p.value.string_value FROM UNNEST(event_params) AS p
        WHERE STARTS_WITH(p.key, 'offered_')
        ORDER BY SAFE_CAST(SUBSTR(p.key, 9) AS INT64))                                 AS offered,
  `shards-of-the-realm.shards_kpi.p_str`(event_params, 'scroll')                       AS scroll,
  `shards-of-the-realm.shards_kpi.p_str`(event_params, 'result')                       AS result,
  CAST(`shards-of-the-realm.shards_kpi.p_num`(event_params, 'gold') AS INT64)          AS gold,
  CAST(`shards-of-the-realm.shards_kpi.p_num`(event_params, 'upgrades') AS INT64)      AS upgrades,
  CAST(`shards-of-the-realm.shards_kpi.p_num`(event_params, 'scrolls') AS INT64)       AS scrolls,
  `shards-of-the-realm.shards_kpi.p_str`(event_params, 'piece')                        AS piece,
  CAST(`shards-of-the-realm.shards_kpi.p_num`(event_params, 'progress') AS INT64)      AS craft_progress,
  CAST(`shards-of-the-realm.shards_kpi.p_num`(event_params, 'tier') AS INT64)          AS craft_tier,
  `shards-of-the-realm.shards_kpi.p_num`(event_params, 'ascension') = 1                AS craft_ascension,
  CAST(`shards-of-the-realm.shards_kpi.p_num`(event_params, 'gold_spent') AS INT64)    AS gold_spent,
  CAST(`shards-of-the-realm.shards_kpi.p_num`(event_params, 'bank_after') AS INT64)    AS bank_after,
  -- Cihaz ve sürüm
  app_info.version          AS app_version,
  device.mobile_model_name  AS device_model,
  device.operating_system_version AS os_version,
  geo.country               AS country,
  platform
FROM `shards-of-the-realm.analytics_XXXXXXXXX.events_*`
-- Günlük tablolar; akış (intraday) tabloları açıksa aynı olaylar iki kez sayılmasın.
WHERE _TABLE_SUFFIX NOT LIKE 'intraday_%';
