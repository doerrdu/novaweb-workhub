#!/usr/bin/env bash
set -euo pipefail

BASE_URL="${1:-http://127.0.0.1:30080}"
EXPECTED_ENV="${2:-STAGING}"

echo "==> Starte Smoke-Test gegen ${BASE_URL} (Erwartete Umgebung: ${EXPECTED_ENV})"

for attempt in {1..15}; do
  if curl -fsS --max-time 5 "${BASE_URL}/health/ready" > /dev/null 2>&1; then
    break
  fi
  echo "Warte auf Readiness-Probe (${attempt}/15)..."
  sleep 2
done

CURL_OPTS=(-fsS --max-time 5 --retry 5 --retry-delay 2 --retry-all-errors)

LIVE_STATUS=$(curl "${CURL_OPTS[@]}" "${BASE_URL}/health/live")
READY_STATUS=$(curl "${CURL_OPTS[@]}" "${BASE_URL}/health/ready")
INFO_JSON=$(curl "${CURL_OPTS[@]}" "${BASE_URL}/api/info")
INDEX_HTML=$(curl "${CURL_OPTS[@]}" "${BASE_URL}/")

echo "Liveness:  ${LIVE_STATUS}"
echo "Readiness: ${READY_STATUS}"
echo "API-Info:  ${INFO_JSON}"

if [[ "${LIVE_STATUS}" != "Healthy" || "${READY_STATUS}" != "Healthy" ]]; then
  echo "FEHLER: Health-Checks sind nicht Healthy!"
  exit 1
fi

if [[ "${INFO_JSON}" != *"${EXPECTED_ENV}"* ]]; then
  echo "FEHLER: Erwartete Umgebung '${EXPECTED_ENV}' nicht in /api/info gefunden!"
  exit 1
fi

if [[ "${INDEX_HTML}" != *"NovaWeb WorkHub"* ]]; then
  echo "FEHLER: Startseite enthält nicht den erwarteten Anwendungstitel!"
  exit 1
fi

echo "==> Smoke-Test erfolgreich bestanden!"
