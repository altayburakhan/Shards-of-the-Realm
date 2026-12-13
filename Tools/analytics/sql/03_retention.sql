-- D1 / D3 / D7 elde tutma, first_open kohortlarına göre.
-- Dn: kohort gününden tam n gün sonra en az bir oturum açan oyuncuların oranı (klasik "gün n" tanımı).
WITH cohort AS (
  SELECT user_pseudo_id, MIN(event_date) AS cohort_date
  FROM `shards-of-the-realm.shards_kpi.stg_events`
  WHERE event_name = 'first_open'
  GROUP BY user_pseudo_id
),
activity AS (
  SELECT DISTINCT user_pseudo_id, event_date
  FROM `shards-of-the-realm.shards_kpi.stg_events`
  WHERE event_name = 'session_start'
)
SELECT
  c.cohort_date,
  COUNT(DISTINCT c.user_pseudo_id) AS cohort_size,
  ROUND(100 * COUNT(DISTINCT IF(DATE_DIFF(a.event_date, c.cohort_date, DAY) = 1, c.user_pseudo_id, NULL))
        / COUNT(DISTINCT c.user_pseudo_id), 1) AS d1_pct,
  ROUND(100 * COUNT(DISTINCT IF(DATE_DIFF(a.event_date, c.cohort_date, DAY) = 3, c.user_pseudo_id, NULL))
        / COUNT(DISTINCT c.user_pseudo_id), 1) AS d3_pct,
  ROUND(100 * COUNT(DISTINCT IF(DATE_DIFF(a.event_date, c.cohort_date, DAY) = 7, c.user_pseudo_id, NULL))
        / COUNT(DISTINCT c.user_pseudo_id), 1) AS d7_pct
FROM cohort AS c
LEFT JOIN activity AS a USING (user_pseudo_id)
GROUP BY c.cohort_date
ORDER BY c.cohort_date;
-- Not: kohortun yaşı n günden küçükse Dn henüz ölçülemez (0 görünür); dashboard'da bu günler soluk gösterilir.
