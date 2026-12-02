#!/usr/bin/env bash
# The "Integration Testing" demo: CritterCrush's Bobcat specifications on an AlbaHostPool (a host, and a database
# Marten creates on the fly, per parallel test), run under Bobcat's supervisor and tracked in a Bobcat monitor.
#
#   ./hostpool-demo.sh monitor    # a Bobcat monitor of its own on 5612 (leave it running in its own terminal)
#   ./hostpool-demo.sh watch      # the pool databases on the server, refreshed every second
#   ./hostpool-demo.sh dbs        # the pool databases, once
#   ./hostpool-demo.sh schema     # how many tables and functions Marten and Wolverine created in each pool database
#   ./hostpool-demo.sh build      # build the HostPool configuration ahead of time
#   ./hostpool-demo.sh run        # supervised: 2 worker processes x 4 pooled hosts, retries 2
#   ./hostpool-demo.sh flaky      # the same, with one specification staged to fail once and pass on retry
#   ./hostpool-demo.sh red        # the staged failure with no retries: a red run to drill into in the monitor
#   ./hostpool-demo.sh teardown   # drop every crittercrush_pool_* database
#
# Postgres is the crittercrush-demo-pg container on 5446. BOBCAT_MONITOR_URL picks the monitor (5612 by default).
set -euo pipefail

here="$(cd "$(dirname "$0")" && pwd)"
container="${PG_CONTAINER:-crittercrush-demo-pg}"
monitor_port="${MONITOR_PORT:-5612}"
export ConnectionStrings__Marten="${POOL_SERVER:-Host=localhost;Port=5446;Database=postgres;Username=postgres;Password=postgres}"
export ASPNETCORE_ENVIRONMENT=Development
export BOBCAT_MONITOR_URL="${BOBCAT_MONITOR_URL:-http://127.0.0.1:$monitor_port}"

psql() { docker exec "$container" psql -U postgres -Atc "$1"; }

pool_dbs() {
  psql "select datname from pg_database where datname like 'crittercrush_pool_%' order by 1"
}

case "${1:-}" in
  monitor)
    mkdir -p "$HOME/.bobcat/monitor-hostpool-demo"
    BOBCAT_MONITOR_DATA="$HOME/.bobcat/monitor-hostpool-demo" exec bobcat ui --port "$monitor_port"
    ;;
  watch)
    while true; do
      clear
      dbs="$(pool_dbs)"
      echo "$(date +%T)  databases on localhost:5446 named crittercrush_pool_*: $(printf '%s' "$dbs" | grep -c . || true)"
      echo
      printf '%s\n' "$dbs"
      sleep 1
    done
    ;;
  dbs)
    pool_dbs
    ;;
  schema)
    for db in $(pool_dbs); do
      counts="$(docker exec "$container" psql -U postgres -d "$db" -Atc "select (select count(*) from information_schema.tables where table_schema = 'crittercrush') || ' tables, ' || (select count(*) from information_schema.routines where routine_schema = 'crittercrush') || ' functions'")"
      echo "$db: $counts in schema crittercrush"
    done
    ;;
  build)
    dotnet build "$here/CritterCrush.Specs" -c HostPool
    ;;
  run)
    cd "$here/CritterCrush.Specs"
    bobcat run --configuration HostPool --workers 2 --retries 2 "${@:2}"
    ;;
  flaky)
    marker="${TMPDIR:-/tmp}/crittercrush-demo-flake"
    rm -f "$marker"
    cd "$here/CritterCrush.Specs"
    CRITTERCRUSH_DEMO_FLAKE="$marker" bobcat run --configuration HostPool --workers 2 --retries 2 "${@:2}"
    ;;
  red)
    marker="${TMPDIR:-/tmp}/crittercrush-demo-flake"
    rm -f "$marker"
    cd "$here/CritterCrush.Specs"
    CRITTERCRUSH_DEMO_FLAKE="$marker" bobcat run --configuration HostPool --workers 2 "${@:2}"
    ;;
  teardown)
    for db in $(pool_dbs); do
      psql "drop database \"$db\" with (force)" > /dev/null
      echo "dropped $db"
    done
    ;;
  *)
    sed -n '2,15p' "$0"
    exit 1
    ;;
esac
