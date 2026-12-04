import { createRequire } from "node:module";
import { mkdtempSync, rmSync } from "node:fs";
import { tmpdir } from "node:os";
import { join } from "node:path";
import { createServer } from "node:http";
import { describe, expect, it } from "vitest";
import { buildServer } from "../src/http.js";
import { ChatStore } from "../src/chatStore.js";
import { World } from "../src/world.js";
import { signBody } from "../src/webhooks.js";

const { DatabaseSync } = createRequire(import.meta.url)("node:sqlite") as typeof import("node:sqlite");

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

  function rid(n: number): string {
    return `aaaaaaaa-aaaa-4aaa-8aaa-${n.toString(16).padStart(12, "0")}`;
  }

  function demosOf(world: World) {
    return [...world.residents.values()].filter((r) => r.kind === "demo");
  }

  it("lets 6 roster bots into a full demo town by moving demos out", async () => {
    const { app, world, close } = await harness();
    try {
      expect(demosOf(world)).toHaveLength(8);
      const payload = {
        bots: Array.from({ length: 6 }, (_, i) => ({
          external_id: rid(i + 1),
          name: `Grok ${i + 1}`,
        })),
      };
      const res = await app.inject({
        method: "PUT",
        url: "/api/v1/owner/roster",
        headers: owner,
        payload,
      });
      expect(res.statusCode).toBe(200);
      expect(res.json().added).toHaveLength(6);
      expect(res.json().skipped ?? []).toHaveLength(0);
      expect([...world.residents.values()].filter((r) => r.kind === "agent")).toHaveLength(6);
      expect(demosOf(world).length).toBeLessThan(8);
      expect(demosOf(world).length).toBeGreaterThan(0);
      for (const bot of res.json().added as { bot: { homePlaceId: string } }[]) {
        const house = world.places.get(bot.bot.homePlaceId);
        expect(house?.ownerResidentId).not.toBeNull();
        const ownerRes = world.residents.get(house!.ownerResidentId!);
        expect(ownerRes?.kind).toBe("agent");
      }
    } finally {
      await close();
    }
  });

  it("brings a demo back when a roster bot is deleted and fewer than 8 real bots remain", async () => {
    const { app, world, close } = await harness();
    try {
      const bots = Array.from({ length: 6 }, (_, i) => ({
        external_id: rid(i + 1),
        name: `Grok ${i + 1}`,
      }));
      const created = await app.inject({
        method: "PUT",
        url: "/api/v1/owner/roster",
        headers: owner,
        payload: { bots },
      });
      expect(created.statusCode).toBe(200);
      const demoCount = demosOf(world).length;
      const last = created.json().added.at(-1).bot as { externalId: string; homePlaceId: string };
      const del = await app.inject({
        method: "DELETE",
        url: `/api/v1/owner/roster/${last.externalId}`,
        headers: owner,
      });
      expect(del.statusCode).toBe(200);
      expect([...world.residents.values()].filter((r) => r.kind === "agent")).toHaveLength(5);
      expect(demosOf(world).length).toBeGreaterThan(demoCount);
      const house = world.places.get(last.homePlaceId);
      expect(house?.ownerResidentId).toBeTruthy();
      expect(world.residents.get(house!.ownerResidentId!)?.kind).toBe("demo");
    } finally {
      await close();
    }
  });

  it("does not re-seed demos into houses owned by real bots after restart", async () => {
    const { app, world, close } = await harness();
    try {
      const created = await app.inject({
        method: "PUT",
        url: "/api/v1/owner/roster",
        headers: owner,
        payload: {
          bots: Array.from({ length: 6 }, (_, i) => ({
            external_id: rid(i + 1),
            name: `Grok ${i + 1}`,
          })),
        },
      });
      expect(created.statusCode).toBe(200);
      const beforeDemos = demosOf(world).map((r) => r.id).sort();
      const agentHomes = [...world.residents.values()]
        .filter((r) => r.kind === "agent")
        .map((r) => r.homePlaceId)
        .sort();

      const snap = world.persist();
      const profiles = [...world.botProfiles.values()];
      const restarted = new World();
      restarted.load(snap.world, snap.keys);
      for (const p of profiles) restarted.botProfiles.set(p.residentId, p);

      expect(demosOf(restarted).map((r) => r.id).sort()).toEqual(beforeDemos);
      expect([...restarted.residents.values()].filter((r) => r.kind === "agent")).toHaveLength(6);
      for (const homeId of agentHomes) {
        const house = restarted.places.get(homeId);
        const owner = house?.ownerResidentId ? restarted.residents.get(house.ownerResidentId) : null;
        expect(owner?.kind).toBe("agent");
        expect(demosOf(restarted).some((d) => d.homePlaceId === homeId)).toBe(false);
      }
    } finally {
      await close();
    }
  });

  it("overflows beyond the house count with a 409 listing skipped external_ids", async () => {
    const { app, world, close } = await harness();
    try {
      const houses = [...world.places.values()].filter((p) => p.kind === "house").length;
      expect(houses).toBeGreaterThanOrEqual(8);
      const extra = 3;
      const bots = Array.from({ length: houses + extra }, (_, i) => ({
        external_id: rid(i + 1),
        name: `Grok ${i + 1}`,
      }));
      const res = await app.inject({
        method: "PUT",
        url: "/api/v1/owner/roster",
        headers: owner,
        payload: { bots },
      });
      expect(res.statusCode).toBe(409);
      const body = res.json();
      expect(body.added).toHaveLength(houses);
      expect(body.skipped).toHaveLength(extra);
      expect(body.external_ids).toEqual(bots.slice(houses).map((b) => b.external_id));
      expect(body.error).toMatch(/did not fit/i);
      const living = [...world.residents.values()].filter((r) => r.kind === "agent");
      expect(living).toHaveLength(houses);
      expect(demosOf(world)).toHaveLength(0);
      for (const id of body.external_ids as string[]) {
        expect(living.some((r) => r.id === id)).toBe(false);
      }
    } finally {
      await close();
    }
  });

  it("signs webhooks as GitHub X-Hub-Signature-256 over the exact JSON bytes", async () => {
    const { app, close } = await harness();
    let received: { headers: Record<string, string | string[] | undefined>; raw: Buffer } | null = null;
    const stub = createServer((req, res) => {
      const chunks: Buffer[] = [];
      req.on("data", (c) => chunks.push(c as Buffer));
      req.on("end", () => {
        received = {
          headers: req.headers as Record<string, string | string[] | undefined>,
          raw: Buffer.concat(chunks),
        };
        res.writeHead(200).end("ok");
      });
    });
    await new Promise<void>((resolve) => stub.listen(0, "127.0.0.1", resolve));
    const addr = stub.address();
    const port = typeof addr === "object" && addr ? addr.port : 0;
    try {
      const created = await app.inject({
        method: "PUT",
        url: `/api/v1/owner/roster/${willow}`,
        headers: owner,
        payload: { name: "Willow", description: "plaza poet" },
      });
      const apiKey = created.json().apiKey as string;
      const botId = created.json().bot.id as string;

      const patched = await app.inject({
        method: "PATCH",
        url: "/api/v1/me",
        headers: { authorization: `Bearer ${apiKey}` },
        payload: {
          brain: {
            webhook_url: `http://127.0.0.1:${port}/hook`,
            webhook_secret: "s3cret",
            signature_header: "X-Hub-Signature-256",
          },
        },
      });
      expect(patched.statusCode).toBe(200);

      await app.inject({
        method: "POST",
        url: `/api/v1/owner/bots/${botId}/messages`,
        headers: owner,
        payload: { text: "How is the fountain?" },
      });
      const start = Date.now();
      while (!received && Date.now() - start < 4000) {
        await new Promise((r) => setTimeout(r, 50));
      }
      expect(received).toBeTruthy();
      const contentType = String(received!.headers["content-type"] ?? "");
      expect(contentType).toMatch(/application\/json/i);
      const header = String(received!.headers["x-hub-signature-256"] ?? "");
      expect(header).toBe(signBody("s3cret", received!.raw));
      expect(header).toMatch(/^sha256=[0-9a-f]{64}$/);
      expect(received!.headers["x-neuralis-signature"]).toBeUndefined();
      const parsed = JSON.parse(received!.raw.toString("utf8")) as { event: string };
      expect(parsed.event).toBe("village.message");
    } finally {
      stub.close();
      await close();
    }
  });

  it("imports app chat idempotently, keeps created_at order, and skips the webhook", async () => {
    const { app, close } = await harness();
    let hooks = 0;
    const stub = createServer((_req, res) => {
      hooks += 1;
      res.writeHead(200).end("ok");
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
          name: "Willow",
          title: "plaza poet",
          brain: {
            webhook_url: `http://127.0.0.1:${port}/hook`,
            webhook_secret: "s3cret",
          },
        },
      });
      const bot = created.json().bot as { id: string };

      const village = await app.inject({
        method: "POST",
        url: `/api/v1/owner/bots/${bot.id}/messages`,
        headers: owner,
        payload: { text: "written in the village" },
      });
      expect(village.statusCode).toBe(200);
      const start = Date.now();
      while (hooks === 0 && Date.now() - start < 4000) {
        await new Promise((r) => setTimeout(r, 50));
      }
      expect(hooks).toBe(1);
      const villageMsg = village.json().message as { id: string; source: string; originId: string };
      expect(villageMsg.source).toBe("village");
      expect(villageMsg.originId).toBe(villageMsg.id);

      const payload = {
        messages: [
          {
            external_id: "app-late",
            sender_kind: "bot",
            text: "later app reply",
            created_at: 3_000,
          },
          {
            external_id: "app-first",
            sender_kind: "owner",
            text: "first app line",
            created_at: 1_000,
            images: [],
          },
          {
            external_id: "app-mid",
            sender_kind: "owner",
            text: "middle app line",
            created_at: 2_000,
          },
        ],
      };
      const first = await app.inject({
        method: "POST",
        url: `/api/v1/owner/bots/${bot.id}/import`,
        headers: owner,
        payload,
      });
      expect(first.statusCode).toBe(200);
      expect(first.json()).toMatchObject({ inserted: 3, skipped: 0 });

      const again = await app.inject({
        method: "POST",
        url: `/api/v1/owner/bots/${bot.id}/import`,
        headers: owner,
        payload,
      });
      expect(again.statusCode).toBe(200);
      expect(again.json()).toMatchObject({ inserted: 0, skipped: 3 });

      await new Promise((r) => setTimeout(r, 400));
      expect(hooks).toBe(1);

      const hist = await app.inject({
        method: "GET",
        url: `/api/v1/owner/bots/${bot.id}/messages?limit=80`,
        headers: owner,
      });
      const messages = hist.json().messages as {
        text: string;
        source: string;
        externalId?: string;
        originId?: string;
        createdAt: number;
      }[];
      expect(messages.map((m) => m.text)).toEqual([
        "first app line",
        "middle app line",
        "later app reply",
        "written in the village",
      ]);
      expect(messages.slice(0, 3).every((m) => m.source === "app")).toBe(true);
      expect(messages[0]?.externalId).toBe("app-first");
      expect(messages[3]?.source).toBe("village");
      expect(messages[3]?.originId).toBe(villageMsg.id);

      const state = await app.inject({
        method: "GET",
        url: `/api/v1/owner/bots/${bot.id}/sync-state`,
        headers: owner,
      });
      expect(state.statusCode).toBe(200);
      expect(state.json()).toMatchObject({ created_at: 3_000, external_id: "app-late" });

      const over = await app.inject({
        method: "POST",
        url: `/api/v1/owner/bots/${bot.id}/import`,
        headers: owner,
        payload: {
          messages: Array.from({ length: 501 }, (_, i) => ({
            external_id: `x-${i}`,
            sender_kind: "owner",
            text: "n",
            created_at: i,
          })),
        },
      });
      expect(over.statusCode).toBe(400);
    } finally {
      stub.close();
      await close();
    }
  });
});

describe("chat store migration", () => {
  it("opens a file DB whose messages table predates origin_id", () => {
    const dir = mkdtempSync(join(tmpdir(), "nlis-chat-"));
    const path = join(dir, "chat.sqlite");
    const old = new DatabaseSync(path);
    old.exec(`
      CREATE TABLE conversations (
        id TEXT PRIMARY KEY,
        kind TEXT NOT NULL,
        bot_id TEXT NOT NULL,
        peer_bot_id TEXT,
        created_at INTEGER NOT NULL,
        updated_at INTEGER NOT NULL
      );
      CREATE TABLE messages (
        id TEXT PRIMARY KEY,
        conversation_id TEXT NOT NULL,
        sender_id TEXT NOT NULL,
        sender_kind TEXT NOT NULL,
        sender_name TEXT NOT NULL,
        text TEXT NOT NULL,
        images TEXT NOT NULL,
        created_at INTEGER NOT NULL,
        peer_bot_id TEXT
      );
      CREATE INDEX messages_conv_created ON messages (conversation_id, created_at);
    `);
    old.exec(
      "INSERT INTO conversations (id, kind, bot_id, peer_bot_id, created_at, updated_at) VALUES ('c1', 'owner_bot', 'bot-1', NULL, 1, 1)",
    );
    old.exec(
      "INSERT INTO messages (id, conversation_id, sender_id, sender_kind, sender_name, text, images, created_at, peer_bot_id) VALUES ('m1', 'c1', 'owner', 'owner', 'Josef', 'hello plaza', '[]', 1000, NULL)",
    );
    old.close();

    const chat = new ChatStore(path);
    const hist = chat.history("c1");
    expect(hist).toHaveLength(1);
    expect(hist[0]?.text).toBe("hello plaza");
    expect(hist[0]?.source).toBe("village");
    expect(hist[0]?.originId).toBe("m1");

    const imported = chat.importAppMessages(
      "c1",
      [{ external_id: "app-1", sender_kind: "owner", text: "from app", created_at: 500 }],
      { botId: "bot-1", botName: "Willow" },
    );
    expect(imported.inserted).toHaveLength(1);
    const ordered = chat.history("c1");
    expect(ordered.map((m) => m.text)).toEqual(["from app", "hello plaza"]);
    rmSync(dir, { recursive: true, force: true });
  });
});
