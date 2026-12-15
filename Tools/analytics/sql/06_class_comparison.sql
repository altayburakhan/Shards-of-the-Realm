-- Sınıf karşılaştırması: koşu sayısı, kazanma oranı, ortalama ilerleme ve süre.
SELECT
  class,
  COUNT(*)                                             AS runs,
  COUNT(DISTINCT user_pseudo_id)                       AS players,
  ROUND(100 * COUNTIF(result = 'victory') / COUNT(*), 1) AS win_rate_pct,
  ROUND(100 * COUNTIF(result = 'death') / COUNT(*), 1)   AS death_rate_pct,
  ROUND(AVG(level), 1)                                 AS avg_level_reached,
  ROUND(AVG(SAFE_DIVIDE(level, total_levels)) * 100, 1) AS avg_progress_pct,
  ROUND(AVG(run_time_s) / 60, 1)                       AS avg_run_min,
  ROUND(AVG(gold), 0)                                  AS avg_gold,
  ROUND(AVG(upgrades), 1)                              AS avg_upgrades
FROM (
  -- Arka plana geçişte "background" yazılır, oyuncu dönerse koşunun gerçek sonu ayrı gelir: koşunun son run_end'i (SHA-236).
  SELECT *
  FROM `shards-of-the-realm.shards_kpi.stg_events`
  WHERE event_name = 'run_end'
  QUALIFY ROW_NUMBER() OVER (PARTITION BY user_pseudo_id, run_number ORDER BY event_ts DESC) = 1
)
GROUP BY class
ORDER BY runs DESC;
