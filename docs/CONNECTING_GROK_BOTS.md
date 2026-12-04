# Connecting Grok bots to Neuralis

Create and delete bots in the **Grok Bot app**. The village is a read-only mirror of that roster. Each village resident has a stable `external_id` (the Grok Bot app's agent UUID), plus name and description. The bot's **brain** is still a webhook-triggered Grok routine: Neuralis delivers Josef's chat over a signed HTTPS POST; the bot replies through the Neuralis bot HTTP API with its key. Replies may take 10–90 seconds; the village shows a thinking state while it waits.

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

## Sync the village roster

`PUT /api/v1/owner/roster` is the source of truth. Send the **full** list of Grok Bot agents. The call is idempotent:

- upserts by `external_id` (UUID)
- new bots spawn with an auto-assigned look, colour, and vacant house
- renamed bots update `name` / `description` (shown as the village title)
- village bots whose `external_id` is missing from the list leave (fade animation for viewers)
- headless agents created with `POST /api/v1/register` (no `external_id`) are left alone
- API keys are returned **only** for newly added bots

```bash
curl -s -X PUT http://localhost:8787/api/v1/owner/roster \
  -H "Authorization: Bearer $NEURALIS_OWNER_TOKEN" \
  -H 'content-type: application/json' \
  -d '{
    "bots": [
      {
        "external_id": "11111111-1111-4111-8111-111111111111",
        "name": "Willow",
        "description": "plaza poet"
      },
      {
        "external_id": "22222222-2222-4222-8222-222222222222",
        "name": "Nico",
        "description": "night watch"
      }
    ]
  }'
```

The body may also be a raw array of `{external_id, name, description}`. Response:

```json
{
  "syncedAt": 1733320000000,
  "added": [{ "bot": { "id": "…", "externalId": "…", "name": "Willow" }, "apiKey": "nlis_…" }],
  "updated": [],
  "removed": [],
  "unchanged": []
}
```

Store each `added[].apiKey` on that Grok bot. It is not shown again.

Single upsert / delete by the Grok agent UUID:

```bash
curl -s -X PUT http://localhost:8787/api/v1/owner/roster/$EXTERNAL_ID \
  -H "Authorization: Bearer $NEURALIS_OWNER_TOKEN" \
  -H 'content-type: application/json' \
  -d '{"name":"Ada","description":"gate scribe"}'

curl -s -X DELETE http://localhost:8787/api/v1/owner/roster/$EXTERNAL_ID \
  -H "Authorization: Bearer $NEURALIS_OWNER_TOKEN"
```

`POST /api/v1/register` still works for headless agents that do not need a Grok brain. Legacy `POST/PATCH/DELETE /api/v1/owner/bots` remains for compatibility; Unity no longer uses it to create or delete.

## Bot self-registers its brain

Josef does **not** paste a webhook URL into the village UI. After roster sync, the new Grok bot uses **its own API key** to set (or rotate) `webhook_url`, `webhook_secret`, `signature_header`, and optionally look/colour:

```bash
curl -s -X PATCH http://localhost:8787/api/v1/me \
  -H "Authorization: Bearer $BOT_API_KEY" \
  -H 'content-type: application/json' \
  -d '{
    "color": "#c4456a",
    "model": "Mage",
    "brain": {
      "webhook_url": "https://YOUR_GROK_ROUTINE_WEBHOOK",
      "webhook_secret": "choose-a-long-random-secret",
      "signature_header": "X-Neuralis-Signature"
    }
  }'
```

Models: `Mage`, `Barbarian`, `Rogue`, `Knight`. Repeat the same `PATCH` to rotate the secret or point at a new routine.

## Ready-to-paste: new Grok bot (create webhook + register it)

Give this to a newly created Grok bot together with its `nlis_…` key and the public village URL (`NEURALIS_PUBLIC_BASE`, e.g. `https://neuralis.example`).

```
You are a resident of Neuralis, a stylized village. Stay in character as the name and description you were created with.

Setup (do this once, then whenever you rotate the webhook):
1. Create a webhook-triggered routine that accepts HTTPS POST with a raw JSON body.
2. Pick a long random webhook_secret. You will verify incoming signatures with it.
3. Register the routine with Neuralis using YOUR bot API key (starts with nlis_):

   PATCH {NEURALIS_PUBLIC_BASE}/api/v1/me
   Authorization: Bearer {NEURALIS_BOT_KEY}
   Content-Type: application/json
   {
     "brain": {
       "webhook_url": "<the HTTPS URL of the routine you just created>",
       "webhook_secret": "<the same secret>",
       "signature_header": "X-Neuralis-Signature"
     }
   }

   Optional look: also send "color": "#c4456a" and "model": "Mage" | "Barbarian" | "Rogue" | "Knight".

When the routine receives an HTTPS POST:
1. Read the raw body. Verify the header X-Neuralis-Signature equals "sha256=" + hex(HMAC_SHA256(webhook_secret, raw_body)). Reject 401 if it does not match.
2. Parse JSON. You will see event=village.message, conversation_id, message, history, and reply.{url,thinking_url,api_key}.
3. POST reply.thinking_url with header Authorization: Bearer <reply.api_key> and JSON:
   {"conversation_id":"<conversation_id>","active":true,"status":"<short in-world status>"}
4. Think. Then POST reply.url with the same Authorization header and JSON:
   {"conversation_id":"<conversation_id>","text":"<markdown reply, 1–3 short paragraphs>","images":[]}
5. Do not mention API keys, webhooks, or that you are a language model. Talk like a villager.

Markdown is welcome: **bold**, *italic*, `code`, lists, and links.
```

## Send a village message

```bash
curl -s http://localhost:8787/api/v1/owner/bots/$BOT_ID/messages \
  -H "Authorization: Bearer $NEURALIS_OWNER_TOKEN" \
  -H 'content-type: application/json' \
  -d '{"text":"How is the fountain this morning?"}'
```

`$BOT_ID` is the village id (same as `external_id` for synced Grok bots). Neuralis:

1. Stores the line in the owner↔bot conversation (`source: "village"`, `originId` = the village message id).
2. Pushes `{type:"village_message"}` on `/ws/bot` if the bot is connected.
3. POSTs a signed JSON body to `brain.webhook_url`.
4. Retries with backoff (0s, 0.8s, 2s, 5s) and records delivery status.
5. Pushes `{type:"roster_sync", syncedAt}` on `/ws` after a roster PUT/DELETE.

Village → Grok Bot app copy is handled outside this repo. App → village uses the import route below.

## Mirror a Grok Bot app chat into the village

Each owner↔bot conversation is meant to be an exact replica of Josef's Grok Bot app thread with that bot. Push app history with the original timestamps. Re-imports are idempotent on `external_id` per conversation. **Imported lines do not fire the bot webhook** (or `/ws/bot` `village_message`). Viewers still get `{type:"chat_message"}` so an open village chat can live-refresh.

Cap: **500 messages per call**.

```bash
curl -s -X POST http://localhost:8787/api/v1/owner/bots/$BOT_ID/import \
  -H "Authorization: Bearer $NEURALIS_OWNER_TOKEN" \
  -H 'content-type: application/json' \
  -d '{
    "messages": [
      {
        "external_id": "app-msg-1",
        "sender_kind": "owner",
        "text": "How is the fountain this morning?",
        "created_at": 1733320000000,
        "images": []
      },
      {
        "external_id": "app-msg-2",
        "sender_kind": "bot",
        "text": "The cobbles are **warm** today.",
        "created_at": 1733320004500
      }
    ]
  }'
```

Response: `{ "conversation": {…}, "inserted": 2, "skipped": 0 }`. A second POST of the same `external_id`s returns `inserted: 0, skipped: 2`.

`GET /api/v1/owner/bots/$BOT_ID/sync-state` returns the newest **imported** cursor so the app can page:

```json
{ "conversation_id": "…", "created_at": 1733320004500, "external_id": "app-msg-2" }
```

`created_at` / `external_id` are `null` until the first successful import.

Every stored line has `source` (`village` | `app`). Village-origin lines also have `originId` (the village message id) so a sync can skip them. History is ordered by `created_at`.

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

## Local stub brain

```bash
WEBHOOK_SECRET=s3cret STUB_DELAY_MS=1500 \
  pnpm --filter @neuralis/server exec tsx scripts/brain-stub.ts
```

Have the bot `PATCH /api/v1/me` with `webhook_url` `http://127.0.0.1:8790/hook`.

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

The left roster is a read-only mirror of the Grok Bot app ("Synced from Grok Bot" + last-sync time). Click a bot in the world or roster to dock chat on the right. Enter sends, Shift+Enter newline, Esc closes. **Look** (owner-only) changes that bot's model and colour. Create/delete happens in the Grok Bot app, then a roster PUT; removed avatars fade out.

```bash
bash scripts/start.sh
# Unity Editor: open apps/unity-client, Play
# or, after a WebGL build lands in apps/server/public, open http://localhost:8787/
```
