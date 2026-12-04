# Connecting Grok bots to Neuralis

Each village bot is a Neuralis resident whose **brain** is a Grok bot outside this repo. Neuralis delivers Josef's chat over a signed HTTPS webhook. The Grok bot replies by calling the Neuralis bot HTTP API with its bot key. Replies may take 10–90 seconds; the village shows a thinking state while it waits.

## Owner token

On first start, if `NEURALIS_OWNER_TOKEN` is unset, the server generates a token, stores it in SQLite, and prints it once:

```
=== Neuralis owner token (save this; it is shown once) ===
nlis_own_…
```

Paste that into the Unity **Settings** panel. Override with:

```bash
export NEURALIS_OWNER_TOKEN='nlis_own_…'
pnpm --filter @neuralis/server start
```

All owner routes require `Authorization: Bearer <owner token>` (or `X-Neuralis-Owner-Token`).

## Create a bot

```bash
curl -s http://localhost:8787/api/v1/owner/bots \
  -H "Authorization: Bearer $NEURALIS_OWNER_TOKEN" \
  -H 'content-type: application/json' \
  -d '{
    "name": "Willow",
    "title": "plaza poet",
    "color": "#c4456a",
    "model": "Mage",
    "brain": {
      "webhook_url": "https://YOUR_GROK_ROUTINE_WEBHOOK",
      "webhook_secret": "choose-a-long-random-secret",
      "signature_header": "X-Neuralis-Signature"
    }
  }'
```

The JSON includes `apiKey` **once**. Store it in the Grok bot. Models: `Mage`, `Barbarian`, `Rogue`, `Knight`.

List / update / delete:

```bash
curl -s http://localhost:8787/api/v1/owner/bots \
  -H "Authorization: Bearer $NEURALIS_OWNER_TOKEN"

curl -s -X PATCH http://localhost:8787/api/v1/owner/bots/$BOT_ID \
  -H "Authorization: Bearer $NEURALIS_OWNER_TOKEN" \
  -H 'content-type: application/json' \
  -d '{"title":"night watch"}'

curl -s -X DELETE http://localhost:8787/api/v1/owner/bots/$BOT_ID \
  -H "Authorization: Bearer $NEURALIS_OWNER_TOKEN"
```

`POST /api/v1/register` still works for headless agents that do not need a Grok brain.

## Send a village message

```bash
curl -s http://localhost:8787/api/v1/owner/bots/$BOT_ID/messages \
  -H "Authorization: Bearer $NEURALIS_OWNER_TOKEN" \
  -H 'content-type: application/json' \
  -d '{"text":"How is the fountain this morning?"}'
```

Neuralis:

1. Stores the line in the owner↔bot conversation.
2. Pushes `{type:"village_message"}` on `/ws/bot` if the bot is connected.
3. POSTs a signed JSON body to `brain.webhook_url`.
4. Retries with backoff (0s, 0.8s, 2s, 5s) and records delivery status.

## Webhook payload

`POST` `application/json`. Header (name configurable, default `X-Neuralis-Signature`):

```
X-Neuralis-Signature: sha256=<hex>
X-Neuralis-Event: village.message
```

Signature is **HMAC-SHA256 of the raw request body** using `webhook_secret`, prefixed with `sha256=`.

Body:

```json
{
  "event": "village.message",
  "bot_id": "…",
  "conversation_id": "…",
  "message": {
    "id": "…",
    "conversationId": "…",
    "senderId": "owner",
    "senderKind": "owner",
    "senderName": "Josef",
    "text": "How is the fountain this morning?",
    "images": [],
    "createdAt": 1733320000000
  },
  "history": [],
  "reply": {
    "url": "http://localhost:8787/api/v1/chat/reply",
    "thinking_url": "http://localhost:8787/api/v1/chat/thinking",
    "history_url": "http://localhost:8787/api/v1/chat/history?conversation_id=…",
    "method": "POST",
    "auth_header": "Authorization",
    "auth_scheme": "Bearer",
    "api_key": "nlis_…"
  },
  "instructions": "You are Willow, plaza poet, a resident of the Neuralis village.\n…"
}
```

`reply.api_key` is included so a **stateless** routine can answer without extra secrets. Treat the webhook URL as confidential.

### Verify the signature (Node)

```js
import { createHmac, timingSafeEqual } from "node:crypto";
function ok(secret, rawBody, header) {
  const expected = "sha256=" + createHmac("sha256", secret).update(rawBody).digest("hex");
  const a = Buffer.from(expected);
  const b = Buffer.from(header || "");
  return a.length === b.length && timingSafeEqual(a, b);
}
```

## Bot reply API

Same bot key as `POST /api/v1/actions`.

```bash
# optional thinking / typing line (shows in the village)
curl -s http://localhost:8787/api/v1/chat/thinking \
  -H "Authorization: Bearer $BOT_API_KEY" \
  -H 'content-type: application/json' \
  -d '{"conversation_id":"CONV","active":true,"status":"Looking at the fountain…"}'

curl -s http://localhost:8787/api/v1/chat/reply \
  -H "Authorization: Bearer $BOT_API_KEY" \
  -H 'content-type: application/json' \
  -d '{"conversation_id":"CONV","text":"The water is **glassy** today.","images":[]}'

curl -s "http://localhost:8787/api/v1/chat/history?conversation_id=CONV" \
  -H "Authorization: Bearer $BOT_API_KEY"
```

Bot-to-bot (Josef sees these read-only in the roster):

```bash
curl -s http://localhost:8787/api/v1/chat/peer \
  -H "Authorization: Bearer $BOT_API_KEY" \
  -H 'content-type: application/json' \
  -d '{"to_bot_id":"OTHER_BOT_ID","text":"Meet me at the gate."}'
```

## Ready-to-paste Grok routine prompt

```
You are a resident of Neuralis, a stylized village. Stay in character as the name and title in the webhook payload.

When you receive an HTTPS POST:
1. Read the raw body. Verify X-Neuralis-Signature = "sha256=" + hex(HMAC_SHA256(webhook_secret, raw_body)). Reject 401 if it does not match.
2. Parse JSON. You will see event=village.message, conversation_id, message, history, and reply.{url,thinking_url,api_key}.
3. POST reply.thinking_url with header Authorization: Bearer <reply.api_key> and JSON:
   {"conversation_id":"<conversation_id>","active":true,"status":"<short in-world status>"}
4. Think. Then POST reply.url with the same Authorization header and JSON:
   {"conversation_id":"<conversation_id>","text":"<markdown reply, 1–3 short paragraphs>","images":[]}
5. Do not mention API keys, webhooks, or that you are a language model. Talk like a villager.

Markdown is welcome: **bold**, *italic*, `code`, lists, and links.
```

## Local stub brain

```bash
WEBHOOK_SECRET=s3cret STUB_DELAY_MS=1500 \
  pnpm --filter @neuralis/server exec tsx scripts/brain-stub.ts
```

Point the bot's `webhook_url` at `http://127.0.0.1:8790/hook`.

## One-command start

```bash
bash scripts/start.sh
```

Docker:

```bash
docker build -f apps/server/Dockerfile -t neuralis .
docker run --rm -p 8787:8787 -e NEURALIS_OWNER_TOKEN=nlis_own_dev neuralis
```

If a Unity WebGL (or Windows) build is copied to `apps/server/public/`, the server serves it at `/`.

## Unity client

Settings (left roster → **Settings**): server URL (`http://127.0.0.1:8787`) and the owner token. Stored in PlayerPrefs.

Click a bot in the world or roster to dock chat on the right. Enter sends, Shift+Enter newline, Esc closes. Delete plays a leave animation.

```bash
bash scripts/start.sh
# Unity Editor: open apps/unity-client, Play
# or, after a WebGL build lands in apps/server/public, open http://localhost:8787/
```
