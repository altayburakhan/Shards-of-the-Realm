#!/usr/bin/env bash
# KPI sorgularını seçilen veri setinde çalıştırır.
#   ./run_kpi.sh shards  03_retention      -> shards_kpi.stg_events (kendi oyunum)
#   ./run_kpi.sh floodit 04_level_funnel   -> floodit_kpi.stg_events (Flood-It, herkese açık veri)
# İkinci argüman verilmezse 01..10 hepsi çalışır. Çıktı: tablo (pretty); CSV için FORMAT=csv.
set -euo pipefail
cd "$(dirname "$0")/sql"
case "${1:-}" in
  shards)  ds=shards_kpi ;;
  floodit) ds=floodit_kpi ;;
  *) echo "kullanım: $0 shards|floodit [sorgu_adi]" >&2; exit 1 ;;
esac
files=("${2:-}")
[ -z "${2:-}" ] && files=($(ls [0-9][0-9]_*.sql | grep -v '^00_' | sed 's/\.sql$//'))
for f in "${files[@]}"; do
  echo "=== $f ($ds)"
  sed "s/shards_kpi\.stg_events/${ds}.stg_events/g" "$f.sql" \
    | bq query --use_legacy_sql=false --format="${FORMAT:-pretty}" --max_rows="${MAX_ROWS:-200}" 2>&1 \
    | grep -v -i "warn\|Waiting on" || true
done
