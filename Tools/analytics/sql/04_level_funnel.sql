-- Bölüm hunisi ve bölüm ölüm oranı, sınıfa göre.
-- reach_pct: o bölüme en az bir kez ulaşan oyuncu ÷ 1. bölüme ulaşan oyuncu.
-- death_rate_pct: o bölümdeki ölüm ÷ o bölümün başlama sayısı (zorluk sıçramalarını gösterir).
WITH starts AS (
  SELECT class, level, COUNT(*) AS level_starts, COUNT(DISTINCT user_pseudo_id) AS players
  FROM `shards-of-the-realm.shards_kpi.stg_events`
  WHERE event_name = 'level_start'
  GROUP BY class, level
),
deaths AS (
  SELECT class, level, COUNT(*) AS deaths
  FROM `shards-of-the-realm.shards_kpi.stg_events`
  WHERE event_name = 'player_death'
  GROUP BY class, level
)
SELECT
  s.class,
  s.level,
  s.players,
  ROUND(100 * s.players / FIRST_VALUE(s.players) OVER (PARTITION BY s.class ORDER BY s.level), 1) AS reach_pct,
  s.level_starts,
  IFNULL(d.deaths, 0) AS deaths,
  ROUND(100 * IFNULL(d.deaths, 0) / s.level_starts, 1) AS death_rate_pct
FROM starts AS s
LEFT JOIN deaths AS d USING (class, level)
ORDER BY s.class, s.level;
