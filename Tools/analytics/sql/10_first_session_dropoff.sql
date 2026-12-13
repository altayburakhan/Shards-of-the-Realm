-- İlk oturumda nerede bırakıyorlar: geri dönmeyen (D1'de oturum açmayan) oyuncuların ilk günde ulaştığı en derin bölüm.
-- Onboarding ve ilk bölümlerin zorluğu için en doğrudan sinyal.
WITH cohort AS (
  SELECT user_pseudo_id, MIN(event_date) AS cohort_date
  FROM `shards-of-the-realm.shards_kpi.stg_events`
  WHERE event_name = 'first_open'
  GROUP BY user_pseudo_id
),
returned AS (
  SELECT DISTINCT c.user_pseudo_id
  FROM cohort AS c
  JOIN `shards-of-the-realm.shards_kpi.stg_events` AS e
    ON e.user_pseudo_id = c.user_pseudo_id AND e.event_name = 'session_start'
   AND e.event_date > c.cohort_date
),
first_day_depth AS (
  SELECT c.user_pseudo_id, IFNULL(MAX(IF(e.event_name = 'level_start', e.level, NULL)), 0) AS max_level
  FROM cohort AS c
  LEFT JOIN `shards-of-the-realm.shards_kpi.stg_events` AS e
    ON e.user_pseudo_id = c.user_pseudo_id AND e.event_date = c.cohort_date
  GROUP BY c.user_pseudo_id
)
SELECT
  IF(r.user_pseudo_id IS NULL, 'did_not_return', 'returned') AS segment,
  f.max_level AS deepest_level_day0,
  COUNT(*) AS players
FROM first_day_depth AS f
LEFT JOIN returned AS r USING (user_pseudo_id)
GROUP BY segment, deepest_level_day0
ORDER BY segment, deepest_level_day0;
-- max_level = 0: oyunu açıp hiç koşu başlatmadan bırakan oyuncular.
