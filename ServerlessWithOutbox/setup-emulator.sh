#!/usr/bin/env bash
# Creates the "orders" topic and its PUSH subscription in the Pub/Sub emulator. Wolverine does not create
# push subscriptions: in Google Cloud this is gcloud, Terraform or Pulumi.
#
# The emulator runs in a container, so it reaches the application on the host through
# host.docker.internal (Docker Desktop). On Linux, set PUSH_HOST to the host's address on the bridge.
set -euo pipefail

EMULATOR="${PUBSUB_EMULATOR_HOST:-localhost:8085}"
PROJECT="${PUBSUB_PROJECT_ID:-wolverine}"
PUSH_HOST="${PUSH_HOST:-host.docker.internal}"
PORT="${PORT:-5319}"
API="http://$EMULATOR/v1/projects/$PROJECT"

curl -s -o /dev/null -X PUT "$API/topics/orders"

# Start clean: a subscription left from another run may point at another port
curl -s -o /dev/null -X DELETE "$API/subscriptions/orders" || true

curl -s -f -o /dev/null -X PUT "$API/subscriptions/orders" -H 'content-type: application/json' -d "{
  \"topic\": \"projects/$PROJECT/topics/orders\",
  \"pushConfig\": { \"pushEndpoint\": \"http://$PUSH_HOST:$PORT/pubsub/push\" },
  \"ackDeadlineSeconds\": 30
}"

echo "orders topic and push subscription -> http://$PUSH_HOST:$PORT/pubsub/push"
