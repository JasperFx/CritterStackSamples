#!/usr/bin/env bash
# Runs the application against the Pub/Sub emulator and walks the ServerlessWithOutbox story end to end.
# Needs PostgreSQL and the emulator: docker compose up -d && docker compose --profile gcp-pubsub up -d
#
#   ./serverless-smoke.sh            the normal path: inline send, push delivery, the durability pass
#   ./serverless-smoke.sh --outage   also stops the emulator, places an order, and lets a later pass send it
#                                    (takes over a minute: the pass only recovers outbox rows older than
#                                    OutboxStaleTime, 60 seconds in this mode)
set -euo pipefail
cd "$(dirname "$0")"

PORT="${PORT:-5319}"
BASE="http://localhost:$PORT"
EMULATOR_CONTAINER="${EMULATOR_CONTAINER:-$(docker ps --filter publish=8085 --format '{{.Names}}' | head -1)}"

./setup-emulator.sh

echo "== start the application"
dotnet build ServerlessWithOutbox -nologo -v q > /dev/null
(cd ServerlessWithOutbox && exec dotnet run --no-build) > app.log 2>&1 &
app=$!
# dotnet run starts the application as a child process, so stop both
trap 'pkill -P "$app" 2>/dev/null || true; kill "$app" 2>/dev/null || true' EXIT

status() { curl -s -o /dev/null -w '%{http_code}' "$@"; }
for _ in $(seq 1 120); do [ "$(status "$BASE/orders/00000000-0000-0000-0000-000000000001")" != 000 ] && break; sleep 0.25; done

fail() { echo "FAIL: $1"; echo "--- app.log"; grep -E '^(warn|fail)' -A3 app.log | tail -30; exit 1; }
place() {
  curl -s -m 60 -i -X POST "$BASE/orders" -H 'content-type: application/json' -d "$1" \
    | tr -d '\r' | awk 'tolower($1)=="location:" {print $2}'
}
wait_for() {   # wait_for <url> <fragment> <tries>
  for _ in $(seq 1 "$3"); do
    case "$(curl -s "$1")" in *"$2"*) return 0 ;; esac
    sleep 0.25
  done
  return 1
}
pass() { curl -s -X POST "$BASE/_wolverine/durability/pass?maxDuration=20"; }
field() { python3 -c "import sys,json; print(json.load(sys.stdin)['$1'])"; }

order=$(place '{"sku":"widget","quantity":2}')
[ -n "$order" ] || fail "POST /orders returned no Location"
echo "ok   POST /orders -> $order (OrderPlaced sent to Pub/Sub inline, after the commit)"

wait_for "$BASE$order" '"confirmed":true' 40 || fail "Pub/Sub never pushed OrderPlaced back to /pubsub/push"
echo "ok   the push subscription delivered OrderPlaced; its handler confirmed the order"

case "$(curl -s "$BASE$order")" in
  *'"audited":false'*) echo "ok   AuditOrder is waiting in the inbox: nothing in the process will run it" ;;
  *) fail "AuditOrder ran without a durability pass" ;;
esac

recovered=$(pass | field incomingRecovered)
[ "$recovered" -ge 1 ] || fail "the durability pass recovered $recovered incoming messages"
wait_for "$BASE$order" '"audited":true' 20 || fail "the order was not audited after the pass"
echo "ok   POST /_wolverine/durability/pass handled AuditOrder ($recovered recovered)"

[ "$(status -X POST "$BASE/orders" -H 'content-type: application/json' -d '{"sku":"","quantity":0}')" = 400 ] \
  || fail "an invalid order was not refused"
echo "ok   an invalid order is refused (400)"

if [ "${1:-}" = "--outage" ]; then
  [ -n "$EMULATOR_CONTAINER" ] || fail "no container publishes port 8085; set EMULATOR_CONTAINER"
  echo "== stop Pub/Sub ($EMULATOR_CONTAINER)"
  docker stop "$EMULATOR_CONTAINER" > /dev/null

  stranded=$(place '{"sku":"offline","quantity":1}')
  [ -n "$stranded" ] || fail "POST /orders failed while Pub/Sub was down"
  echo "ok   POST /orders -> $stranded answered 201 with Pub/Sub down: the order and its outbox row committed"

  docker start "$EMULATOR_CONTAINER" > /dev/null
  for _ in $(seq 1 40); do curl -s -o /dev/null "http://localhost:8085" && break; sleep 0.5; done
  ./setup-emulator.sh > /dev/null     # the emulator keeps nothing across a restart

  [ "$(pass | field outgoingSent)" = 0 ] || fail "a pass sent the message before it was stale"
  echo "ok   a pass straight away sends nothing: the row is younger than OutboxStaleTime"

  echo "     waiting for the row to go stale (60 seconds)..."
  sent=0
  for _ in $(seq 1 30); do
    sent=$(pass | field outgoingSent)
    [ "$sent" != 0 ] && break
    sleep 5
  done
  [ "$sent" != 0 ] || fail "no pass ever sent the stranded OrderPlaced"
  wait_for "$BASE$stranded" '"confirmed":true' 40 || fail "the recovered OrderPlaced was never pushed back"
  echo "ok   a later pass sent the stranded OrderPlaced, and the order was confirmed"
fi

echo "PASS"
