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
FROM `shards-of-the-realm.shards_kpi.stg_events`
WHERE event_name = 'run_end'
GROUP BY class
ORDER BY runs DESC;
