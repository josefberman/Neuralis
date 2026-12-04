import { existsSync, readFileSync, statSync } from "node:fs";
import { extname, join, normalize } from "node:path";
import Fastify from "fastify";
import cors from "@fastify/cors";
import websocket from "@fastify/websocket";
import {
  TICK_MS,
  type BotAction,
  type BotClientMessage,
  type CreateBotRequest,
  type RegisterRequest,
  type RosterEntry,
  type Resident,
} from "@neuralis/shared";
import { applyAction } from "./actions.js";
import {
  createAgent,
  deleteAgent,
  findByExternalId,
  keyFor,
  parseBrain,
  parseExternalId,
  parseModel,
  publicBot,
  restoreDemos,
  sanitizeColor,
  syncRoster,
  upsertByExternalId,
} from "./bots.js";
import { ChatStore, type ImportMessage } from "./chatStore.js";
import { observe } from "./observe.js";
import { buildWebhookPayload, deliverWebhook } from "./webhooks.js";
import type { World } from "./world.js";

export interface ServerOptions {
  ownerToken: string;
  chat: ChatStore;
  publicBase: string;
  webRoot?: string;
  onPersist?: () => void;
}

type Client = { send: (s: string) => void };

export async function buildServer(world: World, opts?: ServerOptions) {
  const ownerToken = opts?.ownerToken ?? process.env.NEURALIS_OWNER_TOKEN ?? "";
  const chat = opts?.chat ?? new ChatStore(":memory:");
  const publicBase = (opts?.publicBase ?? process.env.NEURALIS_PUBLIC_BASE ?? "http://127.0.0.1:8787").replace(
    /\/$/,
    "",
  );
  const webRoot = opts?.webRoot ?? process.env.NEURALIS_WEB_ROOT;

  const app = Fastify({ logger: false });
  await app.register(cors, { origin: true });
  await app.register(websocket);

  const viewers = new Set<Client>();
  const bots = new Map<string, Set<Client>>();

  function emit(obj: unknown): void {
    const payload = JSON.stringify(obj);
    for (const v of viewers) v.send(payload);
  }

  function emitBot(residentId: string, obj: unknown): boolean {
    const set = bots.get(residentId);
    if (!set || set.size === 0) return false;
    const payload = JSON.stringify(obj);
    for (const c of set) c.send(payload);
    return true;
  }

  function touch(resident: Resident): void {
    const profile = world.botProfiles.get(resident.id);
    if (!profile) return;
    profile.lastSeenAt = Date.now();
  }

  function persist(): void {
    opts?.onPersist?.();
  }

  function emitDisplaced(rows: { id: string; name?: string }[]): void {
    for (const row of rows) emit({ type: "bot_removed", botId: row.id });
  }

  app.get("/health", async () => ({ ok: true, tick: world.tick, clock: world.clock() }));

  app.get("/api/v1/world", async () => world.snapshot());

  app.post("/api/v1/register", async (req, reply) => {
    const body = (req.body ?? {}) as RegisterRequest;
    try {
      const created = createAgent(world, { name: body.name, color: body.color });
      emit({ type: "bot_upsert", bot: publicBot(world, created.resident, created.profile) });
      persist();
      return { apiKey: created.apiKey, resident: created.resident, home: created.home };
    } catch (err) {
      const status = (err as { statusCode?: number }).statusCode ?? 400;
      return reply.code(status).send({ error: err instanceof Error ? err.message : "register failed" });
    }
  });

  app.get("/api/v1/me", async (req, reply) => {
    const resident = auth(world, req.headers.authorization);
    if (!resident) return reply.code(401).send({ error: "Invalid or missing API key" });
    touch(resident);
    return observe(world, resident);
  });

  app.patch("/api/v1/me", async (req, reply) => {
    const resident = auth(world, req.headers.authorization);
    if (!resident) return reply.code(401).send({ error: "Invalid or missing API key" });
    const profile = world.botProfiles.get(resident.id);
    if (!profile) return reply.code(404).send({ error: "Bot profile missing" });
    const body = (req.body ?? {}) as CreateBotRequest & {
      webhook_url?: string;
      webhook_secret?: string;
      signature_header?: string;
    };
    const brainRaw =
      body.brain !== undefined
        ? body.brain
        : body.webhook_url || body.webhook_secret
          ? {
              webhook_url: body.webhook_url ?? "",
              webhook_secret: body.webhook_secret ?? "",
              signature_header: body.signature_header,
            }
          : undefined;
    if (brainRaw !== undefined) profile.brain = parseBrain(brainRaw);
    const color = sanitizeColor(body.color);
    if (color) resident.color = color;
    if (body.model) {
      profile.model = parseModel(body.model);
      resident.model = profile.model;
    }
    touch(resident);
    emit({ type: "bot_upsert", bot: publicBot(world, resident, profile) });
    return { ok: true, bot: publicBot(world, resident, profile), you: resident };
  });

  app.post("/api/v1/actions", async (req, reply) => {
    const resident = auth(world, req.headers.authorization);
    if (!resident) return reply.code(401).send({ error: "Invalid or missing API key" });
    const action = req.body as BotAction;
    if (!action || typeof action !== "object" || !("type" in action)) {
      return reply.code(400).send({ error: "Action body required" });
    }
    const result = applyAction(world, resident, action);
    if (!result.ok) return reply.code(400).send(result);
    touch(resident);
    return { ...result, you: resident };
  });

  // --- owner ---

  app.get("/api/v1/owner/me", async (req, reply) => {
    if (!requireOwner(req, reply, ownerToken)) return;
    return { ok: true, publicBase, syncedAt: world.lastRosterSyncAt || null };
  });

  app.get("/api/v1/owner/bots", async (req, reply) => {
    if (!requireOwner(req, reply, ownerToken)) return;
    return {
      syncedAt: world.lastRosterSyncAt || null,
      bots: [...world.residents.values()]
        .filter((r) => r.kind === "agent")
        .map((r) => {
          const p = world.botProfiles.get(r.id);
          return p ? publicBot(world, r, p) : null;
        })
        .filter(Boolean),
    };
  });

  app.put("/api/v1/owner/roster", async (req, reply) => {
    if (!requireOwner(req, reply, ownerToken)) return;
    const body = (req.body ?? {}) as { bots?: RosterEntry[] };
    const items = Array.isArray(body.bots) ? body.bots : Array.isArray(req.body) ? (req.body as RosterEntry[]) : [];
    try {
      const result = syncRoster(world, items);
      for (const row of result.removed) {
        chat.purgeBot(row.id);
        emit({ type: "bot_removed", botId: row.id });
      }
      emitDisplaced(result.displaced);
      for (const row of result.added) emit({ type: "bot_upsert", bot: row.bot });
      for (const bot of result.updated) emit({ type: "bot_upsert", bot });
      emit({ type: "roster_sync", syncedAt: world.lastRosterSyncAt });
      persist();
      const bodyOut = {
        syncedAt: world.lastRosterSyncAt,
        added: result.added.map((r) => ({ bot: r.bot, apiKey: r.apiKey })),
        updated: result.updated,
        removed: result.removed,
        unchanged: result.unchanged,
        skipped: result.skipped,
      };
      if (result.skipped.length) {
        return reply.code(409).send({
          error: `No vacant houses left in town; ${result.skipped.length} bot(s) did not fit`,
          external_ids: result.skipped.map((s) => s.external_id),
          ...bodyOut,
        });
      }
      return bodyOut;
    } catch (err) {
      const status = (err as { statusCode?: number }).statusCode ?? 400;
      return reply.code(status).send({ error: err instanceof Error ? err.message : "sync failed" });
    }
  });

  app.put("/api/v1/owner/roster/:externalId", async (req, reply) => {
    if (!requireOwner(req, reply, ownerToken)) return;
    const { externalId } = req.params as { externalId: string };
    const body = (req.body ?? {}) as RosterEntry;
    try {
      const result = upsertByExternalId(world, {
        external_id: body.external_id || externalId,
        name: body.name,
        description: body.description,
      });
      if (result.displaced) emitDisplaced([{ id: result.displaced.id }]);
      emit({ type: "bot_upsert", bot: result.bot });
      emit({ type: "roster_sync", syncedAt: world.lastRosterSyncAt });
      persist();
      return {
        syncedAt: world.lastRosterSyncAt,
        created: result.created,
        apiKey: result.apiKey,
        bot: result.bot,
      };
    } catch (err) {
      const status = (err as { statusCode?: number }).statusCode ?? 400;
      return reply.code(status).send({ error: err instanceof Error ? err.message : "upsert failed" });
    }
  });

  app.delete("/api/v1/owner/roster/:externalId", async (req, reply) => {
    if (!requireOwner(req, reply, ownerToken)) return;
    const { externalId } = req.params as { externalId: string };
    try {
      const found = findByExternalId(world, parseExternalId(externalId));
      if (!found) return reply.code(404).send({ error: "Bot not found" });
      const id = found.resident.id;
      const name = found.resident.name;
      deleteAgent(world, id);
      chat.purgeBot(id);
      restoreDemos(world);
      world.lastRosterSyncAt = Date.now();
      emit({ type: "bot_removed", botId: id });
      emit({ type: "roster_sync", syncedAt: world.lastRosterSyncAt });
      persist();
      return { ok: true, removed: { id, externalId: parseExternalId(externalId), name } };
    } catch (err) {
      const status = (err as { statusCode?: number }).statusCode ?? 400;
      return reply.code(status).send({ error: err instanceof Error ? err.message : "delete failed" });
    }
  });

  app.post("/api/v1/owner/bots", async (req, reply) => {
    if (!requireOwner(req, reply, ownerToken)) return;
    const body = (req.body ?? {}) as CreateBotRequest;
    try {
      const created = createAgent(world, {
        name: body.name,
        title: body.title,
        color: body.color,
        model: body.model,
        externalId: body.external_id,
        brain: parseBrain(body.brain),
      });
      if (created.displaced) emitDisplaced([{ id: created.displaced.id }]);
      emit({ type: "bot_upsert", bot: publicBot(world, created.resident, created.profile) });
      persist();
      return {
        apiKey: created.apiKey,
        bot: publicBot(world, created.resident, created.profile),
        resident: created.resident,
        home: created.home,
      };
    } catch (err) {
      const status = (err as { statusCode?: number }).statusCode ?? 400;
      return reply.code(status).send({ error: err instanceof Error ? err.message : "create failed" });
    }
  });

  app.patch("/api/v1/owner/bots/:id", async (req, reply) => {
    if (!requireOwner(req, reply, ownerToken)) return;
    const { id } = req.params as { id: string };
    const resident = world.residents.get(id);
    const profile = world.botProfiles.get(id);
    if (!resident || !profile) return reply.code(404).send({ error: "Bot not found" });
    const body = (req.body ?? {}) as CreateBotRequest;
    if (body.name?.trim()) resident.name = body.name.trim();
    if (body.title !== undefined) {
      profile.title = body.title.trim();
      resident.title = profile.title;
    }
    if (body.color && /^#[0-9a-fA-F]{6}$/.test(body.color)) resident.color = body.color;
    if (body.model) {
      profile.model = parseModel(body.model);
      resident.model = profile.model;
    }
    if (body.brain) profile.brain = parseBrain(body.brain);
    emit({ type: "bot_upsert", bot: publicBot(world, resident, profile) });
    return { bot: publicBot(world, resident, profile) };
  });

  app.delete("/api/v1/owner/bots/:id", async (req, reply) => {
    if (!requireOwner(req, reply, ownerToken)) return;
    const { id } = req.params as { id: string };
    if (!deleteAgent(world, id)) return reply.code(404).send({ error: "Bot not found" });
    chat.purgeBot(id);
    restoreDemos(world);
    emit({ type: "bot_removed", botId: id });
    persist();
    return { ok: true };
  });

  app.get("/api/v1/owner/conversations", async (req, reply) => {
    if (!requireOwner(req, reply, ownerToken)) return;
    return { conversations: chat.listConversations() };
  });

  app.get("/api/v1/owner/conversations/:id/messages", async (req, reply) => {
    if (!requireOwner(req, reply, ownerToken)) return;
    const { id } = req.params as { id: string };
    const q = req.query as { before?: string; limit?: string };
    const conv = chat.getConversation(id);
    if (!conv) return reply.code(404).send({ error: "Conversation not found" });
    return {
      conversation: conv,
      messages: chat.history(id, {
        before: q.before ? Number(q.before) : undefined,
        limit: q.limit ? Number(q.limit) : 80,
      }),
    };
  });

  app.get("/api/v1/owner/bots/:id/messages", async (req, reply) => {
    if (!requireOwner(req, reply, ownerToken)) return;
    const { id } = req.params as { id: string };
    const resident = world.residents.get(id);
    if (!resident || resident.kind !== "agent") return reply.code(404).send({ error: "Bot not found" });
    const q = req.query as { before?: string; limit?: string };
    const conv = chat.ownerConversation(id);
    return {
      conversation: conv,
      messages: chat.history(conv.id, {
        before: q.before ? Number(q.before) : undefined,
        limit: q.limit ? Number(q.limit) : 80,
      }),
    };
  });

  app.post("/api/v1/owner/bots/:id/messages", async (req, reply) => {
    if (!requireOwner(req, reply, ownerToken)) return;
    const { id } = req.params as { id: string };
    const resident = world.residents.get(id);
    const profile = world.botProfiles.get(id);
    if (!resident || !profile) return reply.code(404).send({ error: "Bot not found" });
    const text = String((req.body as { text?: string })?.text ?? "").trim();
    if (!text) return reply.code(400).send({ error: "text is required" });
    const conv = chat.ownerConversation(id);
    const message = chat.addMessage({
      conversationId: conv.id,
      senderId: "owner",
      senderKind: "owner",
      senderName: "Josef",
      text,
    });
    const history = chat.history(conv.id, { limit: 24 });
    emit({ type: "chat_message", conversationId: conv.id, message });
    const home = world.places.get(resident.homePlaceId);
    if (home && !resident.insidePlaceId) {
      const path = world.pathToPlace(resident.position, home);
      if (path.length) world.beginWalk(resident, path);
    }
    world.remember(resident, `Josef wrote: “${text.slice(0, 80)}”`);
    profile.thinking = true;
    profile.thinkingStatus = "A letter arrived…";
    profile.thinkingConversationId = conv.id;
    emit({
      type: "typing",
      botId: id,
      conversationId: conv.id,
      active: true,
      status: profile.thinkingStatus,
    });

    const wsOk = emitBot(id, {
      type: "village_message",
      payload: buildWebhookPayload({
        botId: id,
        conversationId: conv.id,
        message,
        history,
        publicBase,
        apiKey: keyFor(world, id) ?? profile.apiKey,
        botName: resident.name,
        title: profile.title,
      }),
    });
    chat.recordDelivery({
      messageId: message.id,
      channel: "ws",
      status: wsOk ? "delivered" : "failed",
      attempts: 1,
      lastError: wsOk ? "" : "bot socket not connected",
    });
    if (profile.brain) {
      void deliverWebhook({
        chat,
        profile,
        messageId: message.id,
        payload: buildWebhookPayload({
          botId: id,
          conversationId: conv.id,
          message,
          history,
          publicBase,
          apiKey: keyFor(world, id) ?? profile.apiKey,
          botName: resident.name,
          title: profile.title,
        }),
      });
    }
    return { conversation: conv, message };
  });

  app.post("/api/v1/owner/bots/:id/import", async (req, reply) => {
    if (!requireOwner(req, reply, ownerToken)) return;
    const { id } = req.params as { id: string };
    const resident = world.residents.get(id);
    if (!resident || resident.kind !== "agent") return reply.code(404).send({ error: "Bot not found" });
    const body = (req.body ?? {}) as { messages?: unknown };
    if (!Array.isArray(body.messages)) return reply.code(400).send({ error: "messages is required" });
    if (body.messages.length > 500) {
      return reply.code(400).send({ error: "at most 500 messages per call" });
    }
    const conv = chat.ownerConversation(id);
    const { inserted, skipped } = chat.importAppMessages(conv.id, body.messages as ImportMessage[], {
      botId: id,
      botName: resident.name,
    });
    for (const message of inserted) {
      emit({ type: "chat_message", conversationId: conv.id, message });
    }
    return { conversation: conv, inserted: inserted.length, skipped };
  });

  app.get("/api/v1/owner/bots/:id/sync-state", async (req, reply) => {
    if (!requireOwner(req, reply, ownerToken)) return;
    const { id } = req.params as { id: string };
    const resident = world.residents.get(id);
    if (!resident || resident.kind !== "agent") return reply.code(404).send({ error: "Bot not found" });
    const conv = chat.ownerConversation(id);
    const latest = chat.latestAppImport(conv.id);
    return {
      conversation_id: conv.id,
      created_at: latest?.createdAt ?? null,
      external_id: latest?.externalId ?? null,
    };
  });

  // --- bot chat ---

  app.post("/api/v1/chat/reply", async (req, reply) => {
    const resident = auth(world, req.headers.authorization);
    if (!resident) return reply.code(401).send({ error: "Invalid or missing API key" });
    const body = (req.body ?? {}) as {
      conversation_id?: string;
      text?: string;
      images?: string[];
    };
    const text = String(body.text ?? "").trim();
    if (!text) return reply.code(400).send({ error: "text is required" });
    const convId = body.conversation_id ?? chat.ownerConversation(resident.id).id;
    const conv = chat.getConversation(convId);
    if (!conv) return reply.code(404).send({ error: "Conversation not found" });
    if (conv.kind === "owner_bot" && conv.botId !== resident.id) {
      return reply.code(403).send({ error: "Not your conversation" });
    }
    if (conv.kind === "bot_bot" && conv.botId !== resident.id && conv.peerBotId !== resident.id) {
      return reply.code(403).send({ error: "Not your conversation" });
    }
    const images = Array.isArray(body.images)
      ? body.images.filter((u) => typeof u === "string").slice(0, 8)
      : [];
    const message = chat.addMessage({
      conversationId: conv.id,
      senderId: resident.id,
      senderKind: "bot",
      senderName: resident.name,
      text,
      images,
    });
    const profile = world.botProfiles.get(resident.id);
    if (profile) {
      profile.thinking = false;
      profile.thinkingStatus = "";
      profile.lastSeenAt = Date.now();
    }
    world.remember(resident, `Replied: “${text.slice(0, 80)}”`);
    resident.activity = "chatting";
    emit({ type: "chat_message", conversationId: conv.id, message });
    emit({ type: "typing", botId: resident.id, conversationId: conv.id, active: false });
    return { ok: true, message };
  });

  app.post("/api/v1/chat/thinking", async (req, reply) => {
    const resident = auth(world, req.headers.authorization);
    if (!resident) return reply.code(401).send({ error: "Invalid or missing API key" });
    const body = (req.body ?? {}) as {
      conversation_id?: string;
      active?: boolean;
      status?: string;
    };
    const profile = world.botProfiles.get(resident.id);
    if (!profile) return reply.code(404).send({ error: "Bot profile missing" });
    profile.thinking = body.active !== false;
    profile.thinkingStatus = String(body.status ?? (profile.thinking ? "Thinking…" : ""));
    profile.thinkingConversationId = body.conversation_id ?? profile.thinkingConversationId;
    profile.lastSeenAt = Date.now();
    emit({
      type: "typing",
      botId: resident.id,
      conversationId: profile.thinkingConversationId,
      active: profile.thinking,
      status: profile.thinkingStatus,
    });
    return { ok: true, thinking: profile.thinking, status: profile.thinkingStatus };
  });

  app.get("/api/v1/chat/history", async (req, reply) => {
    const resident = auth(world, req.headers.authorization);
    if (!resident) return reply.code(401).send({ error: "Invalid or missing API key" });
    const q = req.query as { conversation_id?: string; before?: string; limit?: string };
    const convId = q.conversation_id ?? chat.ownerConversation(resident.id).id;
    const conv = chat.getConversation(convId);
    if (!conv) return reply.code(404).send({ error: "Conversation not found" });
    if (conv.kind === "owner_bot" && conv.botId !== resident.id) {
      return reply.code(403).send({ error: "Not your conversation" });
    }
    if (conv.kind === "bot_bot" && conv.botId !== resident.id && conv.peerBotId !== resident.id) {
      return reply.code(403).send({ error: "Not your conversation" });
    }
    return {
      conversation: conv,
      messages: chat.history(convId, {
        before: q.before ? Number(q.before) : undefined,
        limit: q.limit ? Number(q.limit) : 80,
      }),
    };
  });

  app.post("/api/v1/chat/peer", async (req, reply) => {
    const resident = auth(world, req.headers.authorization);
    if (!resident) return reply.code(401).send({ error: "Invalid or missing API key" });
    const body = (req.body ?? {}) as { to_bot_id?: string; text?: string };
    const toId = String(body.to_bot_id ?? "").trim();
    const text = String(body.text ?? "").trim();
    if (!toId || !text) return reply.code(400).send({ error: "to_bot_id and text are required" });
    const peer = world.residents.get(toId);
    if (!peer || peer.kind !== "agent") return reply.code(404).send({ error: "Peer bot not found" });
    const conv = chat.peerConversation(resident.id, toId);
    const message = chat.addMessage({
      conversationId: conv.id,
      senderId: resident.id,
      senderKind: "bot",
      senderName: resident.name,
      text,
      peerBotId: toId,
    });
    world.remember(resident, `Wrote to ${peer.name}: “${text.slice(0, 80)}”`);
    world.remember(peer, `${resident.name} wrote: “${text.slice(0, 80)}”`);
    emit({ type: "chat_message", conversationId: conv.id, message });
    const peerProfile = world.botProfiles.get(toId);
    if (peerProfile?.brain) {
      void deliverWebhook({
        chat,
        profile: peerProfile,
        messageId: message.id,
        payload: buildWebhookPayload({
          botId: toId,
          conversationId: conv.id,
          message,
          history: chat.history(conv.id, { limit: 24 }),
          publicBase,
          apiKey: keyFor(world, toId) ?? peerProfile.apiKey,
          botName: peer.name,
          title: peerProfile.title,
        }),
      });
    }
    emitBot(toId, {
      type: "village_message",
      payload: buildWebhookPayload({
        botId: toId,
        conversationId: conv.id,
        message,
        history: chat.history(conv.id, { limit: 24 }),
        publicBase,
        apiKey: keyFor(world, toId) ?? peerProfile?.apiKey ?? "",
        botName: peer.name,
        title: peerProfile?.title ?? "",
      }),
    });
    return { conversation: conv, message };
  });

  app.get("/ws", { websocket: true }, (socket) => {
    const client: Client = {
      send: (s: string) => {
        try {
          socket.send(s);
        } catch {
          /* closed */
        }
      },
    };
    viewers.add(client);
    client.send(JSON.stringify({ type: "snapshot", world: world.snapshot() }));
    socket.on("close", () => viewers.delete(client));
    socket.on("message", (raw: Buffer | string) => {
      const text = raw.toString();
      if (text === "ping" || text.includes("ping")) {
        client.send(JSON.stringify({ type: "pong", t: world.tick }));
      }
    });
  });

  app.get("/ws/bot", { websocket: true }, (socket, req) => {
    const url = new URL(req.url, "http://localhost");
    const key = url.searchParams.get("key") ?? bearer(req.headers.authorization);
    const residentId = key ? world.apiKeys.get(key) : undefined;
    const resident = residentId ? world.residents.get(residentId) : undefined;
    if (!resident) {
      socket.send(JSON.stringify({ type: "error", error: "Invalid API key" }));
      socket.close();
      return;
    }
    const client: Client = {
      send: (s: string) => {
        try {
          socket.send(s);
        } catch {
          /* closed */
        }
      },
    };
    let set = bots.get(resident.id);
    if (!set) {
      set = new Set();
      bots.set(resident.id, set);
    }
    set.add(client);
    touch(resident);
    client.send(JSON.stringify({ type: "observe", observe: observe(world, resident) }));
    socket.on("close", () => {
      set.delete(client);
    });
    socket.on("message", (raw: Buffer | string) => {
      let msg: BotClientMessage;
      try {
        msg = JSON.parse(raw.toString()) as BotClientMessage;
      } catch {
        client.send(JSON.stringify({ type: "error", error: "Invalid JSON" }));
        return;
      }
      if (msg.type === "ping") {
        touch(resident);
        client.send(JSON.stringify({ type: "observe", observe: observe(world, resident) }));
        return;
      }
      if (msg.type === "action") {
        const result = applyAction(world, resident, msg.action);
        if (!result.ok) {
          client.send(JSON.stringify({ type: "error", error: result.error }));
          return;
        }
        touch(resident);
        client.send(
          JSON.stringify({
            type: "event",
            text: result.message,
            t: world.worldMinutes(),
          }),
        );
        client.send(JSON.stringify({ type: "observe", observe: observe(world, resident) }));
      }
    });
  });

  if (webRoot && existsSync(webRoot)) {
    app.setNotFoundHandler((req, reply) => {
      const raw = req.raw.url ?? "/";
      if (raw.startsWith("/api") || raw.startsWith("/ws")) {
        return reply.code(404).send({ error: "not found" });
      }
      const served = serveWeb(webRoot, raw, reply);
      if (!served) return reply.code(404).send({ error: "not found" });
    });
  }

  const timer = setInterval(() => {
    world.step();
    const payload = JSON.stringify({ type: "snapshot", world: world.snapshot() });
    for (const v of viewers) v.send(payload);
  }, TICK_MS);

  app.addHook("onClose", async () => {
    clearInterval(timer);
  });

  return app;
}

function requireOwner(
  req: { headers: Record<string, unknown> },
  reply: { code: (n: number) => { send: (b: unknown) => unknown } },
  ownerToken: string,
): boolean {
  if (!ownerToken) {
    reply.code(503).send({ error: "Owner token is not configured" });
    return false;
  }
  const header = req.headers.authorization ?? req.headers["x-neuralis-owner-token"];
  const got = bearer(header as string | string[] | undefined);
  if (got !== ownerToken) {
    reply.code(401).send({ error: "Invalid or missing owner token" });
    return false;
  }
  return true;
}

function auth(world: World, header: string | string[] | undefined): Resident | null {
  const key = bearer(header);
  if (!key) return null;
  const id = world.apiKeys.get(key);
  if (!id) return null;
  return world.residents.get(id) ?? null;
}

function bearer(header: string | string[] | undefined): string | null {
  const h = Array.isArray(header) ? header[0] : header;
  if (!h) return null;
  if (h.startsWith("Bearer ")) return h.slice(7);
  return h;
}

const MIME: Record<string, string> = {
  ".html": "text/html; charset=utf-8",
  ".js": "text/javascript; charset=utf-8",
  ".css": "text/css; charset=utf-8",
  ".json": "application/json",
  ".wasm": "application/wasm",
  ".png": "image/png",
  ".jpg": "image/jpeg",
  ".svg": "image/svg+xml",
  ".ico": "image/x-icon",
  ".data": "application/octet-stream",
  ".bundle": "application/octet-stream",
};

function mimeFor(filePath: string): string {
  const ext = extname(filePath).toLowerCase();
  if (ext === ".br" || ext === ".gz" || ext === ".unityweb") {
    return MIME[extname(filePath.slice(0, -ext.length)).toLowerCase()] ?? "application/octet-stream";
  }
  return MIME[ext] ?? "application/octet-stream";
}

function contentEncodingFor(ext: string): string | null {
  if (ext === ".br" || ext === ".unityweb") return "br";
  if (ext === ".gz") return "gzip";
  return null;
}

function serveWeb(
  root: string,
  urlPath: string,
  reply: {
    type: (t: string) => unknown;
    header: (k: string, v: string) => unknown;
    send: (b: unknown) => unknown;
  },
): boolean {
  const clean = decodeURIComponent(urlPath.split("?")[0] ?? "/");
  const rel = clean === "/" ? "index.html" : clean.replace(/^\/+/, "");
  let abs = normalize(join(root, rel));
  if (!abs.startsWith(normalize(root))) return false;
  if (!existsSync(abs) || statSync(abs).isDirectory()) {
    abs = join(root, "index.html");
    if (!existsSync(abs)) return false;
  }
  const buf = readFileSync(abs);
  const ext = extname(abs).toLowerCase();
  const encoding = contentEncodingFor(ext);
  reply.type(mimeFor(abs));
  if (encoding) {
    reply.header("Content-Encoding", encoding);
    reply.header("Vary", "Accept-Encoding");
  }
  reply.send(buf);
  return true;
}
