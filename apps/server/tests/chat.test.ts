import { createServer } from "node:http";
import { describe, expect, it } from "vitest";
import { buildServer } from "../src/http.js";
import { ChatStore } from "../src/chatStore.js";
import { World } from "../src/world.js";
import { signBody } from "../src/webhooks.js";

const ownerToken = "nlis_own_test";
const owner = { authorization: `Bearer ${ownerToken}` };

async function harness() {
  const world = new World();
  const chat = new ChatStore(":memory:");
  const app = await buildServer(world, {
    ownerToken,
    chat,
    publicBase: "http://127.0.0.1:8787",
  });
  return { world, chat, app, close: () => app.close() };
}

describe("owner bots + chat", () => {
  it("rejects owner routes without the token", async () => {
    const { app, close } = await harness();
    try {
      const res = await app.inject({ method: "GET", url: "/api/v1/owner/bots" });
      expect(res.statusCode).toBe(401);
    } finally {
      await close();
    }
  });

  it("creates a bot, returns the key once, and lists it", async () => {
    const { app, close } = await harness();
    try {
      const res = await app.inject({
        method: "POST",
        url: "/api/v1/owner/bots",
        headers: owner,
        payload: {
          name: "Willow",
          title: "plaza poet",
          color: "#c4456a",
          model: "Mage",
        },
      });
      expect(res.statusCode).toBe(200);
      const body = res.json();
      expect(body.apiKey).toMatch(/^nlis_/);
      expect(body.bot.name).toBe("Willow");
      expect(body.bot.model).toBe("Mage");
      expect(body.home.kind).toBe("house");

      const list = await app.inject({ method: "GET", url: "/api/v1/owner/bots", headers: owner });
      expect(list.json().bots.some((b: { name: string }) => b.name === "Willow")).toBe(true);
      const hist = await app.inject({
        method: "GET",
        url: `/api/v1/owner/bots/${body.bot.id}/messages`,
        headers: owner,
      });
      expect(hist.statusCode).toBe(200);
      expect(Array.isArray(hist.json().messages)).toBe(true);
    } finally {
      await close();
    }
  });

  it("keeps POST /api/v1/register working", async () => {
    const { app, close } = await harness();
    try {
      const res = await app.inject({
        method: "POST",
        url: "/api/v1/register",
        payload: { name: "Legacy Bot", color: "#22c55e" },
      });
      expect(res.statusCode).toBe(200);
      expect(res.json().apiKey).toMatch(/^nlis_/);
    } finally {
      await close();
    }
  });

  it("stores owner messages, delivers a signed webhook, and accepts a delayed reply", async () => {
    const { app, close } = await harness();
    let received: { headers: Record<string, string | string[] | undefined>; body: string } | null =
      null;
    const stub = createServer((req, res) => {
      const chunks: Buffer[] = [];
      req.on("data", (c) => chunks.push(c as Buffer));
      req.on("end", () => {
        received = {
          headers: req.headers as Record<string, string | string[] | undefined>,
          body: Buffer.concat(chunks).toString("utf8"),
        };
        res.writeHead(200).end("ok");
      });
    });
    await new Promise<void>((resolve) => stub.listen(0, "127.0.0.1", resolve));
    const addr = stub.address();
    const port = typeof addr === "object" && addr ? addr.port : 0;
    try {
      const created = await app.inject({
        method: "POST",
        url: "/api/v1/owner/bots",
        headers: owner,
        payload: {
          name: "Echo",
          title: "stub brain",
          model: "Barbarian",
          brain: {
            webhook_url: `http://127.0.0.1:${port}/hook`,
            webhook_secret: "s3cret",
          },
        },
      });
      const { apiKey, bot } = created.json() as { apiKey: string; bot: { id: string } };

      const sent = await app.inject({
        method: "POST",
        url: `/api/v1/owner/bots/${bot.id}/messages`,
        headers: owner,
        payload: { text: "Hello from the plaza." },
      });
      expect(sent.statusCode).toBe(200);
      const convId = sent.json().conversation.id as string;

      const start = Date.now();
      while (!received && Date.now() - start < 4000) {
        await new Promise((r) => setTimeout(r, 50));
      }
      expect(received).toBeTruthy();
      const payload = JSON.parse(received!.body) as {
        event: string;
        bot_id: string;
        reply: { api_key: string };
        instructions: string;
      };
      expect(payload.event).toBe("village.message");
      expect(payload.bot_id).toBe(bot.id);
      expect(payload.reply.api_key).toBe(apiKey);
      expect(payload.instructions).toContain("POST");
      const sig = String(received!.headers["x-neuralis-signature"] ?? "");
      expect(sig).toBe(signBody("s3cret", received!.body));

      const think = await app.inject({
        method: "POST",
        url: "/api/v1/chat/thinking",
        headers: { authorization: `Bearer ${apiKey}` },
        payload: { conversation_id: convId, active: true, status: "Looking at the fountain…" },
      });
      expect(think.statusCode).toBe(200);

      const reply = await app.inject({
        method: "POST",
        url: "/api/v1/chat/reply",
        headers: { authorization: `Bearer ${apiKey}` },
        payload: {
          conversation_id: convId,
          text: "The cobbles are **warm** today.\n\n- drink tea\n- wave at Josef",
        },
      });
      expect(reply.statusCode).toBe(200);

      const hist = await app.inject({
        method: "GET",
        url: `/api/v1/owner/conversations/${convId}/messages`,
        headers: owner,
      });
      const messages = hist.json().messages as { senderKind: string; text: string }[];
      expect(messages.map((m) => m.senderKind)).toEqual(["owner", "bot"]);
      expect(messages[1]?.text).toContain("**warm**");
    } finally {
      stub.close();
      await close();
    }
  });

  it("lets two bots talk, visible read-only to the owner", async () => {
    const { app, close } = await harness();
    try {
      const a = await app.inject({
        method: "POST",
        url: "/api/v1/owner/bots",
        headers: owner,
        payload: { name: "Ada Bot", model: "Mage" },
      });
      const b = await app.inject({
        method: "POST",
        url: "/api/v1/owner/bots",
        headers: owner,
        payload: { name: "Nico Bot", model: "Rogue" },
      });
      const aKey = a.json().apiKey as string;
      const bId = b.json().bot.id as string;
      const peer = await app.inject({
        method: "POST",
        url: "/api/v1/chat/peer",
        headers: { authorization: `Bearer ${aKey}` },
        payload: { to_bot_id: bId, text: "Meet me at the fountain." },
      });
      expect(peer.statusCode).toBe(200);
      const convId = peer.json().conversation.id as string;
      const hist = await app.inject({
        method: "GET",
        url: `/api/v1/owner/conversations/${convId}/messages`,
        headers: owner,
      });
      expect(hist.statusCode).toBe(200);
      expect(hist.json().messages[0].text).toContain("fountain");
    } finally {
      await close();
    }
  });

  it("deletes a bot, frees the house, and revokes the key", async () => {
    const { world, app, close } = await harness();
    try {
      const created = await app.inject({
        method: "POST",
        url: "/api/v1/owner/bots",
        headers: owner,
        payload: { name: "Temp", model: "Knight" },
      });
      const { apiKey, bot, home } = created.json() as {
        apiKey: string;
        bot: { id: string };
        home: { id: string };
      };
      const del = await app.inject({
        method: "DELETE",
        url: `/api/v1/owner/bots/${bot.id}`,
        headers: owner,
      });
      expect(del.statusCode).toBe(200);
      const me = await app.inject({
        method: "GET",
        url: "/api/v1/me",
        headers: { authorization: `Bearer ${apiKey}` },
      });
      expect(me.statusCode).toBe(401);
      const place = world.places.get(home.id);
      expect(place?.ownerResidentId).toBeNull();
    } finally {
      await close();
    }
  });
});

describe("owner roster sync", () => {
  const willow = "11111111-1111-4111-8111-111111111111";
  const nico = "22222222-2222-4222-8222-222222222222";
  const ada = "33333333-3333-4333-8333-333333333333";

  it("upserts by external_id, returns keys only on create, and is idempotent", async () => {
    const { app, close } = await harness();
    try {
      const first = await app.inject({
        method: "PUT",
        url: "/api/v1/owner/roster",
        headers: owner,
        payload: {
          bots: [
            { external_id: willow, name: "Willow", description: "plaza poet" },
            { external_id: nico, name: "Nico", description: "night watch" },
          ],
        },
      });
      expect(first.statusCode).toBe(200);
      const body = first.json();
      expect(body.added).toHaveLength(2);
      expect(body.added[0].apiKey).toMatch(/^nlis_/);
      expect(body.removed).toHaveLength(0);

      const again = await app.inject({
        method: "PUT",
        url: "/api/v1/owner/roster",
        headers: owner,
        payload: {
          bots: [
            { external_id: willow, name: "Willow", description: "plaza poet" },
            { external_id: nico, name: "Nico", description: "night watch" },
          ],
        },
      });
      expect(again.json().added).toHaveLength(0);
      expect(again.json().updated).toHaveLength(0);
      expect(again.json().unchanged).toHaveLength(2);

      const renamed = await app.inject({
        method: "PUT",
        url: "/api/v1/owner/roster",
        headers: owner,
        payload: {
          bots: [
            { external_id: willow, name: "Willow Vale", description: "plaza poet" },
            { external_id: nico, name: "Nico", description: "night watch" },
          ],
        },
      });
      expect(renamed.json().updated.some((b: { name: string }) => b.name === "Willow Vale")).toBe(true);
    } finally {
      await close();
    }
  });

  it("drops missing external_ids and leaves headless /register agents", async () => {
    const { app, close } = await harness();
    try {
      await app.inject({
        method: "PUT",
        url: "/api/v1/owner/roster",
        headers: owner,
        payload: {
          bots: [
            { external_id: willow, name: "Willow" },
            { external_id: nico, name: "Nico" },
          ],
        },
      });
      const legacy = await app.inject({
        method: "POST",
        url: "/api/v1/register",
        payload: { name: "Headless" },
      });
      expect(legacy.statusCode).toBe(200);

      const swapped = await app.inject({
        method: "PUT",
        url: "/api/v1/owner/roster",
        headers: owner,
        payload: {
          bots: [
            { external_id: nico, name: "Nico" },
            { external_id: ada, name: "Ada" },
          ],
        },
      });
      expect(swapped.statusCode).toBe(200);
      expect(swapped.json().removed.some((r: { externalId: string }) => r.externalId === willow)).toBe(true);
      expect(swapped.json().added[0].bot.name).toBe("Ada");
      expect(swapped.json().added[0].apiKey).toMatch(/^nlis_/);

      const list = await app.inject({ method: "GET", url: "/api/v1/owner/bots", headers: owner });
      const names = (list.json().bots as { name: string }[]).map((b) => b.name).sort();
      expect(names).toEqual(["Ada", "Headless", "Nico"]);
      expect(list.json().syncedAt).toBeGreaterThan(0);
    } finally {
      await close();
    }
  });

  it("lets a bot rotate its own brain and look with its API key", async () => {
    const { app, close } = await harness();
    try {
      const created = await app.inject({
        method: "PUT",
        url: `/api/v1/owner/roster/${willow}`,
        headers: owner,
        payload: { name: "Willow", description: "plaza poet" },
      });
      expect(created.statusCode).toBe(200);
      expect(created.json().created).toBe(true);
      const apiKey = created.json().apiKey as string;

      const patch = await app.inject({
        method: "PATCH",
        url: "/api/v1/me",
        headers: { authorization: `Bearer ${apiKey}` },
        payload: {
          color: "#4db8a6",
          model: "Barbarian",
          brain: {
            webhook_url: "http://127.0.0.1:8790/hook",
            webhook_secret: "s3cret",
          },
        },
      });
      expect(patch.statusCode).toBe(200);
      expect(patch.json().bot.color).toBe("#4db8a6");
      expect(patch.json().bot.model).toBe("Barbarian");
      expect(patch.json().bot.hasBrain).toBe(true);

      const del = await app.inject({
        method: "DELETE",
        url: `/api/v1/owner/roster/${willow}`,
        headers: owner,
      });
      expect(del.statusCode).toBe(200);
      const gone = await app.inject({
        method: "GET",
        url: "/api/v1/me",
        headers: { authorization: `Bearer ${apiKey}` },
      });
      expect(gone.statusCode).toBe(401);
    } finally {
      await close();
    }
  });
});
