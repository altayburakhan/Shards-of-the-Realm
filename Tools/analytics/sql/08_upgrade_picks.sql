-- Gelişme seçimleri: hangi kart ne sıklıkla alınıyor ve alan oyuncunun koşusu nasıl bitiyor.
-- Oyun sunulan seçenekleri göndermediği için gerçek "pick rate" yerine seçim payı ve kazanmayla ilişkisi.
WITH picks AS (
  SELECT user_pseudo_id, class, upgrade, event_ts
  FROM `shards-of-the-realm.shards_kpi.stg_events`
  WHERE event_name = 'upgrade_chosen'
),
run_ends AS (
  SELECT user_pseudo_id, event_ts AS ended_at, result, level
  FROM `shards-of-the-realm.shards_kpi.stg_events`
  WHERE event_name = 'run_end'
),
picks_with_outcome AS (
  -- Seçimden sonraki ilk run_end o koşunun sonucudur.
  SELECT
    p.class,
    p.upgrade,
    ARRAY_AGG(STRUCT(r.result, r.level) ORDER BY r.ended_at LIMIT 1)[SAFE_OFFSET(0)] AS outcome
  FROM picks AS p
  LEFT JOIN run_ends AS r
    ON r.user_pseudo_id = p.user_pseudo_id AND r.ended_at >= p.event_ts
  GROUP BY p.class, p.upgrade, p.user_pseudo_id, p.event_ts
)
SELECT
  class,
  upgrade,
  COUNT(*) AS picks,
  ROUND(100 * COUNT(*) / SUM(COUNT(*)) OVER (PARTITION BY class), 1) AS share_of_picks_pct,
  ROUND(100 * COUNTIF(outcome.result = 'victory') / COUNT(*), 1)    AS win_rate_after_pick_pct,
  ROUND(AVG(outcome.level), 1)                                       AS avg_final_level
FROM picks_with_outcome
GROUP BY class, upgrade
ORDER BY class, picks DESC;
