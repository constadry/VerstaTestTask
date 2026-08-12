#!/usr/bin/env bash
set -euo pipefail

project_name="versta-delivery-orders-core"
base_url="${BASE_URL:-http://localhost:5080}"
export POSTGRES_IMAGE="${POSTGRES_IMAGE:-postgres:16}"
export REDIS_IMAGE="${REDIS_IMAGE:-redis:alpine}"
export KAFKA_IMAGE="${KAFKA_IMAGE:-apache/kafka:4.3.1}"
export KAFBAT_UI_IMAGE="${KAFBAT_UI_IMAGE:-ghcr.io/kafbat/kafka-ui:v1.5.0}"

cleanup() {
  docker compose -p "$project_name" down -v --remove-orphans >/dev/null 2>&1 || true
}

wait_for_ready() {
  for _ in $(seq 1 90); do
    if curl -fsS "$base_url/health/ready" >/dev/null; then
      return 0
    fi

    sleep 2
  done

  docker compose -p "$project_name" logs web
  return 1
}

read_kafka_message() {
  docker compose -p "$project_name" exec -T kafka \
    /opt/kafka/bin/kafka-console-consumer.sh \
      --bootstrap-server localhost:9092 \
      --topic orders.created.v1 \
      --from-beginning \
      --timeout-ms 2000 \
      --max-messages 1 2>/dev/null || true
}

wait_for_kafka_message() {
  local expected_order_number="$1"

  for _ in $(seq 1 60); do
    message="$(read_kafka_message)"
    if printf '%s' "$message" | grep -q "$expected_order_number"; then
      printf '%s' "$message"
      return 0
    fi

    sleep 2
  done

  docker compose -p "$project_name" logs web kafka
  return 1
}

trap cleanup EXIT

docker compose -p "$project_name" up --build -d postgres redis kafka web
wait_for_ready

orders_json="$(curl -fsS "$base_url/api/orders?page=1&pageSize=25")"
printf '%s' "$orders_json" | grep -q 'ORD-DEMO-001'
printf '%s' "$orders_json" | grep -q 'ORD-DEMO-002'
printf '%s' "$orders_json" | grep -q 'ORD-DEMO-003'

created_json="$(curl -fsS \
  -H 'Content-Type: application/json' \
  -d '{"senderCity":"Тула","senderAddress":"Проспект Ленина, 10","recipientCity":"Москва","recipientAddress":"Тверская улица, 10","cargoWeightKg":7.25,"pickupDate":"2099-01-01"}' \
  "$base_url/api/orders")"

created_id="$(printf '%s' "$created_json" | sed -n 's/.*"id":"\([^"]*\)".*/\1/p')"
created_number="$(printf '%s' "$created_json" | sed -n 's/.*"number":"\([^"]*\)".*/\1/p')"
test -n "$created_id"
test -n "$created_number"

curl -fsS "$base_url/api/orders/$created_id" | grep -q '"senderCity":"Тула"'
curl -fsS "$base_url/orders" | grep -q '<div id="app">'

kafka_message="$(wait_for_kafka_message "$created_number")"
printf '%s' "$kafka_message" | grep -q '"eventId"'
printf '%s' "$kafka_message" | grep -q "\"orderId\":\"$created_id\""
printf '%s' "$kafka_message" | grep -q "\"orderNumber\":\"$created_number\""
if printf '%s' "$kafka_message" | grep -Eq 'sender(Address|City)|recipient(Address|City)'; then
  echo "Kafka message unexpectedly contains address/city fields"
  exit 1
fi

echo "compose core + kafka smoke passed"
