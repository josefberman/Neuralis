#!/usr/bin/env bash
# Sync two Grok-roster bots, let one register its own brain, then capture UI shots.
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
WILLOW_EXT="11111111-1111-4111-8111-111111111111"
NICO_EXT="22222222-2222-4222-8222-222222222222"
SYNC="$(curl -s -X PUT http://127.0.0.1:${PORT}/api/v1/owner/roster "${H[@]}" -d "{
  \"bots\":[
    {\"external_id\":\"${WILLOW_EXT}\",\"name\":\"Willow\",\"description\":\"plaza poet\"},
    {\"external_id\":\"${NICO_EXT}\",\"name\":\"Nico\",\"description\":\"night watch\"}
  ]
}")"
echo "$SYNC" | python3 -c 'import json,sys; d=json.load(sys.stdin); print("sync", d.keys()); print("added", len(d.get("added",[])), "removed", len(d.get("removed",[])))'
if echo "$SYNC" | python3 -c 'import json,sys; d=json.load(sys.stdin); raise SystemExit(0 if d.get("added") else 1)'; then
  :
else
  echo "roster sync failed: $SYNC" >&2
  exit 1
fi
WILLOW_KEY="$(echo "$SYNC" | python3 -c '
import json,sys
d=json.load(sys.stdin)
want="'"$WILLOW_EXT"'"
for row in d.get("added",[]):
    if row["bot"]["externalId"]==want:
        print(row["apiKey"]); break
')"
if [[ -z "${WILLOW_KEY}" ]]; then
  echo "missing willow apiKey: $SYNC" >&2
  exit 1
fi
echo "willow key ${WILLOW_KEY:0:12}…"
curl -s -X PATCH http://127.0.0.1:${PORT}/api/v1/me \
  -H "Authorization: Bearer ${WILLOW_KEY}" -H "content-type: application/json" \
  -d "{\"color\":\"#c4456a\",\"model\":\"Mage\",\"brain\":{\"webhook_url\":\"http://127.0.0.1:${STUB_PORT}/hook\",\"webhook_secret\":\"${WEBHOOK_SECRET}\"}}" \
  | python3 -c 'import json,sys; b=json.load(sys.stdin)["bot"]; print("brain", b["hasBrain"], b["model"])'
WID="$WILLOW_EXT"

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
