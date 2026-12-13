-- DAU ve yeni kullanıcı (günlük).
-- DAU: gün içinde oturum açan tekil oyuncu. Yeni: o gün first_open gönderen oyuncu.
SELECT
  event_date,
  COUNT(DISTINCT IF(event_name = 'session_start', user_pseudo_id, NULL)) AS dau,
  COUNT(DISTINCT IF(event_name = 'first_open', user_pseudo_id, NULL))    AS new_users,
  COUNT(DISTINCT IF(event_name = 'run_start', user_pseudo_id, NULL))     AS players_who_started_a_run
FROM `shards-of-the-realm.shards_kpi.stg_events`
GROUP BY event_date
ORDER BY event_date;
