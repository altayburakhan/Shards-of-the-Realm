-- Ölüm noktaları: hangi bölümde kim öldürüyor (ısı haritası verisi).
-- share_of_level_pct: o bölümdeki ölümlerin yüzde kaçı bu düşmandan.
SELECT
  class,
  level,
  is_boss,
  killer,
  COUNT(*) AS deaths,
  ROUND(100 * COUNT(*) / SUM(COUNT(*)) OVER (PARTITION BY class, level), 1) AS share_of_level_pct,
  ROUND(AVG(level_time_s), 1) AS avg_seconds_into_level
FROM `shards-of-the-realm.shards_kpi.stg_events`
WHERE event_name = 'player_death'
GROUP BY class, level, is_boss, killer
ORDER BY class, level, deaths DESC;
