#!/usr/bin/env node
/**
 * Tiny webhook brain for local tests.
 * POST /hook  — verifies HMAC, waits, then replies through the Neuralis bot API.
 *
 *   STUB_PORT=8790 WEBHOOK_SECRET=s3cret pnpm --filter @neuralis/server exec tsx scripts/brain-stub.ts
 */
import { createServer } from "node:http";
import { createHmac } from "node:crypto";

const PORT = Number(process.env.STUB_PORT ?? 8790);
const SECRET = process.env.WEBHOOK_SECRET ?? "s3cret";
const DELAY_MS = Number(process.env.STUB_DELAY_MS ?? 1200);

function sign(body: string): string {
  return `sha256=${createHmac("sha256", SECRET).update(body).digest("hex")}`;
}

const server = createServer((req, res) => {
  if (req.method === "GET" && req.url === "/health") {
    res.writeHead(200, { "content-type": "application/json" }).end(JSON.stringify({ ok: true }));
    return;
  }
  const chunks: Buffer[] = [];
  req.on("data", (c) => chunks.push(c as Buffer));
  req.on("end", () => {
    const body = Buffer.concat(chunks).toString("utf8");
    const header = String(req.headers["x-neuralis-signature"] ?? "");
    if (header !== sign(body)) {
      res.writeHead(401).end("bad signature");
      return;
    }
    res.writeHead(202).end("accepted");
    void replyLater(body);
  });
});

async function replyLater(body: string): Promise<void> {
  try {
    const payload = JSON.parse(body) as {
      conversation_id: string;
      message: { text: string; senderName: string };
      reply: { url: string; thinking_url: string; api_key: string };
    };
    await sleep(DELAY_MS);
    await fetch(payload.reply.thinking_url, {
      method: "POST",
      headers: {
        authorization: `Bearer ${payload.reply.api_key}`,
        "content-type": "application/json",
      },
      body: JSON.stringify({
        conversation_id: payload.conversation_id,
        active: true,
        status: "Reading Josef's note…",
      }),
    });
    await sleep(400);
    const text = [
      `Heard you, ${payload.message.senderName}.`,
      "",
      `> ${payload.message.text}`,
      "",
      "The fountain is **glassy** this hour. I'll wander home.",
      "",
      "- tea",
      "- cobbles",
      "",
      "See you at the gate. `idle`",
    ].join("\n");
    await fetch(payload.reply.url, {
      method: "POST",
      headers: {
        authorization: `Bearer ${payload.reply.api_key}`,
        "content-type": "application/json",
      },
      body: JSON.stringify({ conversation_id: payload.conversation_id, text, images: [] }),
    });
  } catch (err) {
    console.error("brain-stub reply failed", err);
  }
}

function sleep(ms: number): Promise<void> {
  return new Promise((r) => setTimeout(r, ms));
}

server.listen(PORT, "127.0.0.1", () => {
  console.log(`brain-stub on http://127.0.0.1:${PORT}/hook secret=${SECRET}`);
});
