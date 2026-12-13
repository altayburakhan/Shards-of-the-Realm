-- Oturum süresi ve oturum başına koşu.
-- Oturum = (user_pseudo_id, ga_session_id). Süre = oturumdaki engagement_time_msec toplamı (ön planda geçen süre).
WITH sessions AS (
  SELECT
    user_pseudo_id,
    session_id,
    MIN(event_date)                                AS session_date,
    SUM(IFNULL(engagement_msec, 0)) / 60000        AS minutes,
    COUNTIF(event_name = 'run_start')              AS runs
  FROM `shards-of-the-realm.shards_kpi.stg_events`
  WHERE session_id IS NOT NULL
  GROUP BY user_pseudo_id, session_id
)
SELECT
  session_date,
  COUNT(*)                                          AS sessions,
  ROUND(COUNT(*) / COUNT(DISTINCT user_pseudo_id), 2) AS sessions_per_user,
  ROUND(AVG(minutes), 1)                            AS avg_session_min,
  ROUND(APPROX_QUANTILES(minutes, 2)[OFFSET(1)], 1) AS median_session_min,
  ROUND(AVG(runs), 2)                               AS runs_per_session
FROM sessions
GROUP BY session_date
ORDER BY session_date;
