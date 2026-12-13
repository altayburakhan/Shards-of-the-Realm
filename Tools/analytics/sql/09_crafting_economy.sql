-- Atölye ekonomisi: altın nereye harcanıyor (gold sink) ve harcamadan sonra ne kadar kalıyor.
SELECT
  class,
  piece,
  craft_tier,
  COUNT(*)                         AS crafts,
  COUNT(DISTINCT user_pseudo_id)   AS players,
  SUM(gold_spent)                  AS gold_spent_total,
  ROUND(AVG(gold_spent), 0)        AS avg_gold_per_craft,
  ROUND(AVG(bank_after), 0)        AS avg_bank_after,
  COUNTIF(craft_ascension)         AS ascensions
FROM `shards-of-the-realm.shards_kpi.stg_events`
WHERE event_name = 'item_crafted'
GROUP BY class, piece, craft_tier
ORDER BY gold_spent_total DESC;
