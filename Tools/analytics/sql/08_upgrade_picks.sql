-- Gelişme seçimleri: kart sunulduğunda ne sıklıkla seçiliyor (pick rate) ve alan oyuncunun koşusu nasıl bitiyor.
-- pick_rate_pct: kartın seçildiği teklif ÷ kartın ekranda göründüğü teklif. offered_* parametresi 0.2.1'den beri
-- gönderiliyor; eski sürümlerin seçimleri times_offered'a girmez, yalnız seçim payında sayılır.
WITH picks AS (
  SELECT user_pseudo_id, class, upgrade, offered, event_ts
  FROM `shards-of-the-realm.shards_kpi.stg_events`
  WHERE event_name = 'upgrade_chosen'
),
offers AS (
  -- Her teklifte görünen her kart bir satır; seçilen kart was_picked.
  SELECT p.class, card AS upgrade, card = p.upgrade AS was_picked
  FROM picks AS p, UNNEST(p.offered) AS card
),
pick_rates AS (
  SELECT class, upgrade, COUNT(*) AS times_offered, COUNTIF(was_picked) AS picked_when_offered
  FROM offers
  GROUP BY class, upgrade
),
run_ends AS (
  SELECT user_pseudo_id, event_ts AS ended_at, result, level
  FROM `shards-of-the-realm.shards_kpi.stg_events`
  WHERE event_name = 'run_end'
  -- Koşunun yalnız son run_end'i (SHA-236: dönülen "background" sonları sayılmaz).
  QUALIFY ROW_NUMBER() OVER (PARTITION BY user_pseudo_id, run_number ORDER BY event_ts DESC) = 1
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
),
pick_outcomes AS (
  SELECT
    class,
    upgrade,
    COUNT(*) AS picks,
    ROUND(100 * COUNT(*) / SUM(COUNT(*)) OVER (PARTITION BY class), 1) AS share_of_picks_pct,
    ROUND(100 * COUNTIF(outcome.result = 'victory') / COUNT(*), 1)    AS win_rate_after_pick_pct,
    ROUND(AVG(outcome.level), 1)                                       AS avg_final_level
  FROM picks_with_outcome
  GROUP BY class, upgrade
)
SELECT
  COALESCE(o.class, r.class)     AS class,
  COALESCE(o.upgrade, r.upgrade) AS upgrade,
  IFNULL(r.times_offered, 0)     AS times_offered,
  IFNULL(o.picks, 0)             AS picks,
  ROUND(100 * SAFE_DIVIDE(r.picked_when_offered, r.times_offered), 1) AS pick_rate_pct,
  o.share_of_picks_pct,
  o.win_rate_after_pick_pct,
  o.avg_final_level
FROM pick_outcomes AS o
FULL OUTER JOIN pick_rates AS r
  ON r.class = o.class AND r.upgrade = o.upgrade
-- Hiç seçilmeyen ama sunulan kartlar da listelenir (pick_rate 0): en zayıf görünen kartlar bunlar.
ORDER BY class, pick_rate_pct DESC NULLS LAST, picks DESC;
