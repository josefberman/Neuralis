#!/usr/bin/env bash
# Register two bots, drive a delayed webhook brain, then capture owner UI shots.
set -euo pipefail
export PATH="${HOME}/.local/bin:${PATH}"
ROOT="$(cd "$(dirname "$0")/../../.." && pwd)"
cd "$ROOT"

TOKEN="${NEURALIS_OWNER_TOKEN:-nlis_own_e2e_local}"
export NEURALIS_OWNER_TOKEN="$TOKEN"
export WEBHOOK_SECRET="${WEBHOOK_SECRET:-s3cret}"
export STUB_PORT="${STUB_PORT:-8791}"
export STUB_DELAY_MS="${STUB_DELAY_MS:-1200}"
export PORT="${PORT:-8798}"
export NEURALIS_HTTP="${NEURALIS_HTTP:-http://127.0.0.1:${PORT}}"
export NEURALIS_PUBLIC_BASE="$NEURALIS_HTTP"
export NEURALIS_DB="${NEURALIS_DB:-/tmp/neuralis-e2e-world.sqlite}"
export NEURALIS_CHAT_DB="${NEURALIS_CHAT_DB:-/tmp/neuralis-e2e-chat.sqlite}"
fuser -k "${PORT}/tcp" 2>/dev/null || true
fuser -k "${STUB_PORT}/tcp" 2>/dev/null || true
sleep 0.3
rm -f "$NEURALIS_DB" "$NEURALIS_CHAT_DB"

pnpm --filter @neuralis/server exec tsx scripts/brain-stub.ts >/tmp/neuralis-brain-stub.log 2>&1 &
STUB_PID=$!
pnpm --filter @neuralis/server start >/tmp/neuralis-server-e2e.log 2>&1 &
SRV_PID=$!
cleanup() {
  kill "$STUB_PID" "$SRV_PID" 2>/dev/null || true
  pkill -f "scripts/brain-stub.ts" 2>/dev/null || true
  fuser -k "${PORT}/tcp" 2>/dev/null || true
}
trap cleanup EXIT

for i in $(seq 1 80); do
  if curl -sf http://127.0.0.1:${PORT}/health >/dev/null; then break; fi
  sleep 0.25
done
curl -sf http://127.0.0.1:${PORT}/health >/dev/null

H=( -H "Authorization: Bearer ${TOKEN}" -H "content-type: application/json" )
WILLOW="$(curl -s http://127.0.0.1:${PORT}/api/v1/owner/bots "${H[@]}" -d "{
  \"name\":\"Willow\",\"title\":\"plaza poet\",\"color\":\"#c4456a\",\"model\":\"Mage\",
  \"brain\":{\"webhook_url\":\"http://127.0.0.1:${STUB_PORT}/hook\",\"webhook_secret\":\"${WEBHOOK_SECRET}\"}
}")"
NICO="$(curl -s http://127.0.0.1:${PORT}/api/v1/owner/bots "${H[@]}" -d "{
  \"name\":\"Nico\",\"title\":\"night watch\",\"color\":\"#4db8a6\",\"model\":\"Barbarian\"
}")"
echo "$WILLOW" | python3 -c 'import json,sys; d=json.load(sys.stdin); print("willow", d["bot"]["id"], d["apiKey"][:12]+"…")'
echo "$NICO" | python3 -c 'import json,sys; d=json.load(sys.stdin); print("nico", d["bot"]["id"])'
WID="$(echo "$WILLOW" | python3 -c 'import json,sys; print(json.load(sys.stdin)["bot"]["id"])')"

curl -s http://127.0.0.1:${PORT}/api/v1/owner/bots/${WID}/messages "${H[@]}" \
  -d '{"text":"How is the fountain this morning?"}' >/dev/null
sleep 0.4
curl -s http://127.0.0.1:${PORT}/api/v1/owner/bots "${H[@]}" | python3 -c 'import json,sys; b=json.load(sys.stdin)["bots"][0]; print("thinking", b.get("thinking"), b.get("thinkingStatus"))'
sleep 2.2
curl -s http://127.0.0.1:${PORT}/api/v1/owner/bots/${WID}/messages "${H[@]}" \
  -d '{"text":"Bring Nico if the *gate* is quiet."}' >/dev/null
sleep 2.4
curl -s "http://127.0.0.1:${PORT}/api/v1/owner/bots/${WID}/messages?limit=20" "${H[@]}" \
  | python3 -c 'import json,sys; ms=json.load(sys.stdin)["messages"]; print("turns", len(ms)); print(ms[-1]["text"][:80] if ms else "empty")'

bash apps/unity-client/scripts/capture-owner-ui.sh
