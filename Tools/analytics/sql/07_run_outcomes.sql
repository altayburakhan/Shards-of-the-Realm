-- Koşu sonuçları ve yarım kalan koşular.
-- run_start'ı olup run_end'i olmayan koşu = oyun koşu ortasında kapatıldı (arka planda sonlandırıldı ya da bırakıldı).
WITH starts AS (
  SELECT user_pseudo_id, run_number, ANY_VALUE(class) AS class, MIN(event_ts) AS started_at
  FROM `shards-of-the-realm.shards_kpi.stg_events`
  WHERE event_name = 'run_start'
  GROUP BY user_pseudo_id, run_number
),
ends AS (
  -- Koşunun son run_end'i geçerli (SHA-236: arka plana geçişte "background", dönülürse gerçek sonu sonra gelir).
  SELECT user_pseudo_id, run_number,
    ARRAY_AGG(result ORDER BY event_ts DESC LIMIT 1)[OFFSET(0)] AS result, MAX(level) AS level
  FROM `shards-of-the-realm.shards_kpi.stg_events`
  WHERE event_name = 'run_end'
  GROUP BY user_pseudo_id, run_number
)
SELECT
  s.class,
  IFNULL(e.result, 'abandoned') AS run_result,
  COUNT(*) AS runs,
  ROUND(100 * COUNT(*) / SUM(COUNT(*)) OVER (PARTITION BY s.class), 1) AS share_pct,
  ROUND(AVG(e.level), 1) AS avg_level
FROM starts AS s
LEFT JOIN ends AS e USING (user_pseudo_id, run_number)
GROUP BY s.class, run_result
ORDER BY s.class, runs DESC;
