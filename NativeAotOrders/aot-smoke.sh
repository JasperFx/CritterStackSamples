#!/usr/bin/env bash
# Publishes the sample as a Native AOT binary, starts it in Production, and drives every endpoint.
# Needs the repository's PostgreSQL (docker compose up -d) and the .NET 10 SDK with the native toolchain.
set -euo pipefail
cd "$(dirname "$0")"

RID="${RID:-$(dotnet --info | awk '/ RID:/ {print $2}')}"
PORT="${PORT:-5317}"
BASE="http://127.0.0.1:$PORT"

echo "== codegen write (Roslyn, under dotnet run)"
(cd NativeAotOrders && dotnet run -- codegen write > /dev/null 2>&1)

echo "== dotnet publish -c Release -r $RID (Native AOT)"
dotnet publish NativeAotOrders -c Release -r "$RID" -o publish -nologo -v q > publish.log 2>&1 \
  || { cat publish.log; exit 1; }

echo "== start the native binary"
cd publish
ASPNETCORE_URLS="$BASE" ./NativeAotOrders > ../native.log 2>&1 &
app=$!
cd ..
trap 'kill "$app" 2>/dev/null || true' EXIT

for _ in $(seq 1 60); do
  curl -s -o /dev/null "$BASE/orders/00000000-0000-0000-0000-000000000001" && break
  sleep 0.25
done

fail() { echo "FAIL: $1"; echo "--- native.log"; tail -40 native.log; exit 1; }
expect() { [ "$2" = "$3" ] || fail "$1: expected $3, got $2"; echo "ok   $1 ($2)"; }

status() { curl -s -o /dev/null -w '%{http_code}' "$@"; }

location=$(curl -s -i -X POST "$BASE/orders" -H 'content-type: application/json' \
  -d '{"customer":"Ada","total":42.5}' | tr -d '\r' | awk 'tolower($1)=="location:" {print $2}')
[ -n "$location" ] || fail "POST /orders returned no Location"
echo "ok   POST /orders -> $location"

expect "POST $location/ship" "$(status -X POST "$BASE$location/ship")" 202
expect "POST $location/ship again (already shipped)" "$(status -X POST "$BASE$location/ship")" 409
expect "POST /orders with an invalid body" \
  "$(status -X POST "$BASE/orders" -H 'content-type: application/json' -d '{"customer":"","total":0}')" 400

order=$(curl -s "$BASE$location")
case "$order" in *'"shipped":true'*) echo "ok   GET $location -> $order" ;; *) fail "the order is not shipped: $order" ;; esac

# The cascaded NotifyCustomer message runs on a durable local queue, so give it a moment
id="${location#/orders/}"
for _ in $(seq 1 40); do
  [ "$(status "$BASE/shipments/$id")" = 200 ] && break
  sleep 0.25
done
expect "GET /shipments/$id (stored by the cascaded handler)" "$(status "$BASE/shipments/$id")" 200

echo "PASS: the native binary placed, shipped and read an order, and handled the cascaded message"
