import { createRequire } from "node:module";
import { mkdirSync } from "node:fs";
import { dirname } from "node:path";

const { DatabaseSync } = createRequire(import.meta.url)("node:sqlite") as typeof import("node:sqlite");
import type { ChatMessage } from "@neuralis/shared";

export type ConversationKind = "owner_bot" | "bot_bot";

export interface ImportMessage {
  external_id?: string;
  sender_kind?: string;
  text?: string;
  created_at?: number;
  images?: unknown[];
}

export interface Conversation {
  id: string;
  kind: ConversationKind;
  botId: string;
  peerBotId: string | null;
  createdAt: number;
  updatedAt: number;
}

export interface Delivery {
  id: string;
  messageId: string;
  channel: "ws" | "webhook";
  status: "pending" | "delivered" | "failed";
  attempts: number;
  lastError: string;
  updatedAt: number;
}

export class ChatStore {
  private db: InstanceType<typeof DatabaseSync>;

  constructor(path: string) {
    if (path !== ":memory:") mkdirSync(dirname(path), { recursive: true });
    this.db = new DatabaseSync(path);
    this.db.exec(`
      CREATE TABLE IF NOT EXISTS conversations (
        id TEXT PRIMARY KEY,
        kind TEXT NOT NULL,
        bot_id TEXT NOT NULL,
        peer_bot_id TEXT,
        created_at INTEGER NOT NULL,
        updated_at INTEGER NOT NULL
      );
      CREATE TABLE IF NOT EXISTS messages (
        id TEXT PRIMARY KEY,
        conversation_id TEXT NOT NULL,
        sender_id TEXT NOT NULL,
        sender_kind TEXT NOT NULL,
        sender_name TEXT NOT NULL,
        text TEXT NOT NULL,
        images TEXT NOT NULL,
        created_at INTEGER NOT NULL,
        peer_bot_id TEXT,
        source TEXT NOT NULL DEFAULT 'village',
        external_id TEXT,
        origin_id TEXT
      );
      CREATE INDEX IF NOT EXISTS messages_conv_created ON messages (conversation_id, created_at);
      CREATE TABLE IF NOT EXISTS deliveries (
        id TEXT PRIMARY KEY,
        message_id TEXT NOT NULL,
        channel TEXT NOT NULL,
        status TEXT NOT NULL,
        attempts INTEGER NOT NULL,
        last_error TEXT NOT NULL,
        updated_at INTEGER NOT NULL
      );
    `);
    this.migrateMessages();
  }

  private migrateMessages(): void {
    const cols = this.db.prepare("PRAGMA table_info(messages)").all() as { name: string }[];
    const names = new Set(cols.map((c) => c.name));
    if (!names.has("source")) this.db.exec("ALTER TABLE messages ADD COLUMN source TEXT NOT NULL DEFAULT 'village'");
    if (!names.has("external_id")) this.db.exec("ALTER TABLE messages ADD COLUMN external_id TEXT");
    if (!names.has("origin_id")) this.db.exec("ALTER TABLE messages ADD COLUMN origin_id TEXT");
    this.db.exec(
      "CREATE UNIQUE INDEX IF NOT EXISTS messages_conv_external ON messages (conversation_id, external_id) WHERE external_id IS NOT NULL AND external_id != ''",
    );
    this.db.exec("CREATE INDEX IF NOT EXISTS messages_conv_origin ON messages (conversation_id, origin_id)");
    this.db.exec("UPDATE messages SET origin_id = id WHERE origin_id IS NULL OR origin_id = ''");
  }

  ownerConversation(botId: string): Conversation {
    const row = this.db
      .prepare("SELECT * FROM conversations WHERE kind = 'owner_bot' AND bot_id = ?")
      .get(botId) as RawConv | undefined;
    if (row) return fromConv(row);
    const now = Date.now();
    const id = crypto.randomUUID();
    this.db
      .prepare(
        "INSERT INTO conversations (id, kind, bot_id, peer_bot_id, created_at, updated_at) VALUES (?, ?, ?, ?, ?, ?)",
      )
      .run(id, "owner_bot", botId, null, now, now);
    return { id, kind: "owner_bot", botId, peerBotId: null, createdAt: now, updatedAt: now };
  }

  peerConversation(a: string, b: string): Conversation {
    const [x, y] = a < b ? [a, b] : [b, a];
    const row = this.db
      .prepare(
        "SELECT * FROM conversations WHERE kind = 'bot_bot' AND bot_id = ? AND peer_bot_id = ?",
      )
      .get(x, y) as RawConv | undefined;
    if (row) return fromConv(row);
    const now = Date.now();
    const id = crypto.randomUUID();
    this.db
      .prepare(
        "INSERT INTO conversations (id, kind, bot_id, peer_bot_id, created_at, updated_at) VALUES (?, ?, ?, ?, ?, ?)",
      )
      .run(id, "bot_bot", x, y, now, now);
    return { id, kind: "bot_bot", botId: x, peerBotId: y, createdAt: now, updatedAt: now };
  }

  getConversation(id: string): Conversation | null {
    const row = this.db.prepare("SELECT * FROM conversations WHERE id = ?").get(id) as
      | RawConv
      | undefined;
    return row ? fromConv(row) : null;
  }

  listConversations(): Conversation[] {
    const rows = this.db.prepare("SELECT * FROM conversations ORDER BY updated_at DESC").all() as unknown as RawConv[];
    return rows.map(fromConv);
  }

  addMessage(input: {
    conversationId: string;
    senderId: string;
    senderKind: "owner" | "bot";
    senderName: string;
    text: string;
    images?: string[];
    peerBotId?: string;
    createdAt?: number;
    source?: ChatMessage["source"];
    externalId?: string;
    originId?: string;
  }): ChatMessage {
    const now = Date.now();
    const id = crypto.randomUUID();
    const source = input.source === "app" ? "app" : "village";
    const msg: ChatMessage = {
      id,
      conversationId: input.conversationId,
      senderId: input.senderId,
      senderKind: input.senderKind,
      senderName: input.senderName,
      text: input.text,
      images: input.images ?? [],
      createdAt: input.createdAt ?? now,
      peerBotId: input.peerBotId,
      source,
      externalId: input.externalId,
      originId: source === "village" ? (input.originId ?? id) : input.originId,
    };
    this.insertMessage(msg);
    this.db
      .prepare("UPDATE conversations SET updated_at = ? WHERE id = ?")
      .run(Math.max(now, msg.createdAt), input.conversationId);
    return msg;
  }

  importAppMessages(
    conversationId: string,
    items: ImportMessage[],
    ctx: { botId: string; botName: string },
  ): { inserted: ChatMessage[]; skipped: number } {
    const inserted: ChatMessage[] = [];
    let skipped = 0;
    const exists = this.db.prepare(
      "SELECT id FROM messages WHERE conversation_id = ? AND external_id = ?",
    );
    let latest = Date.now();
    for (const item of items) {
      const externalId = String(item.external_id ?? "").trim();
      const senderKind = item.sender_kind;
      const createdAt = Number(item.created_at);
      if (!externalId || (senderKind !== "owner" && senderKind !== "bot") || !Number.isFinite(createdAt)) {
        skipped += 1;
        continue;
      }
      if (exists.get(conversationId, externalId)) {
        skipped += 1;
        continue;
      }
      const images = Array.isArray(item.images)
        ? item.images.filter((u): u is string => typeof u === "string").slice(0, 8)
        : [];
      const msg: ChatMessage = {
        id: crypto.randomUUID(),
        conversationId,
        senderId: senderKind === "bot" ? ctx.botId : "owner",
        senderKind,
        senderName: senderKind === "bot" ? ctx.botName : "Josef",
        text: String(item.text ?? ""),
        images,
        createdAt,
        source: "app",
        externalId,
      };
      try {
        this.insertMessage(msg);
        inserted.push(msg);
        if (createdAt > latest) latest = createdAt;
      } catch (err) {
        const text = err instanceof Error ? err.message : String(err);
        if (text.includes("UNIQUE") || text.includes("unique")) skipped += 1;
        else throw err;
      }
    }
    if (inserted.length) {
      this.db.prepare("UPDATE conversations SET updated_at = ? WHERE id = ?").run(latest, conversationId);
    }
    return { inserted, skipped };
  }

  latestAppImport(conversationId: string): { createdAt: number; externalId: string } | null {
    const row = this.db
      .prepare(
        "SELECT created_at, external_id FROM messages WHERE conversation_id = ? AND source = 'app' AND external_id IS NOT NULL AND external_id != '' ORDER BY created_at DESC LIMIT 1",
      )
      .get(conversationId) as { created_at: number; external_id: string } | undefined;
    if (!row) return null;
    return { createdAt: row.created_at, externalId: row.external_id };
  }

  private insertMessage(msg: ChatMessage): void {
    this.db
      .prepare(
        "INSERT INTO messages (id, conversation_id, sender_id, sender_kind, sender_name, text, images, created_at, peer_bot_id, source, external_id, origin_id) VALUES (?, ?, ?, ?, ?, ?, ?, ?, ?, ?, ?, ?)",
      )
      .run(
        msg.id,
        msg.conversationId,
        msg.senderId,
        msg.senderKind,
        msg.senderName,
        msg.text,
        JSON.stringify(msg.images),
        msg.createdAt,
        msg.peerBotId ?? null,
        msg.source ?? "village",
        msg.externalId ?? null,
        msg.originId ?? null,
      );
  }

  history(conversationId: string, opts: { before?: number; limit?: number } = {}): ChatMessage[] {
    const limit = Math.min(Math.max(opts.limit ?? 80, 1), 200);
    const before = opts.before ?? Number.MAX_SAFE_INTEGER;
    const rows = this.db
      .prepare(
        "SELECT * FROM messages WHERE conversation_id = ? AND created_at < ? ORDER BY created_at DESC LIMIT ?",
      )
      .all(conversationId, before, limit) as unknown as RawMsg[];
    return rows.map(fromMsg).reverse();
  }

  purgeBot(botId: string): void {
    const convs = this.db
      .prepare("SELECT id FROM conversations WHERE bot_id = ? OR peer_bot_id = ?")
      .all(botId, botId) as { id: string }[];
    const ids = convs.map((c) => c.id);
    for (const id of ids) {
      const msgs = this.db
        .prepare("SELECT id FROM messages WHERE conversation_id = ?")
        .all(id) as { id: string }[];
      for (const m of msgs) {
        this.db.prepare("DELETE FROM deliveries WHERE message_id = ?").run(m.id);
      }
      this.db.prepare("DELETE FROM messages WHERE conversation_id = ?").run(id);
      this.db.prepare("DELETE FROM conversations WHERE id = ?").run(id);
    }
  }

  recordDelivery(input: {
    messageId: string;
    channel: "ws" | "webhook";
    status: Delivery["status"];
    attempts: number;
    lastError?: string;
  }): void {
    const now = Date.now();
    const existing = this.db
      .prepare("SELECT id FROM deliveries WHERE message_id = ? AND channel = ?")
      .get(input.messageId, input.channel) as { id: string } | undefined;
    if (existing) {
      this.db
        .prepare(
          "UPDATE deliveries SET status = ?, attempts = ?, last_error = ?, updated_at = ? WHERE id = ?",
        )
        .run(input.status, input.attempts, input.lastError ?? "", now, existing.id);
      return;
    }
    this.db
      .prepare(
        "INSERT INTO deliveries (id, message_id, channel, status, attempts, last_error, updated_at) VALUES (?, ?, ?, ?, ?, ?, ?)",
      )
      .run(
        crypto.randomUUID(),
        input.messageId,
        input.channel,
        input.status,
        input.attempts,
        input.lastError ?? "",
        now,
      );
  }

  deliveriesFor(messageId: string): Delivery[] {
    const rows = this.db
      .prepare("SELECT * FROM deliveries WHERE message_id = ?")
      .all(messageId) as unknown as RawDel[];
    return rows.map((r) => ({
      id: r.id,
      messageId: r.message_id,
      channel: r.channel as Delivery["channel"],
      status: r.status as Delivery["status"],
      attempts: r.attempts,
      lastError: r.last_error,
      updatedAt: r.updated_at,
    }));
  }
}

interface RawConv {
  id: string;
  kind: ConversationKind;
  bot_id: string;
  peer_bot_id: string | null;
  created_at: number;
  updated_at: number;
}

interface RawMsg {
  id: string;
  conversation_id: string;
  sender_id: string;
  sender_kind: "owner" | "bot";
  sender_name: string;
  text: string;
  images: string;
  created_at: number;
  peer_bot_id: string | null;
  source?: string | null;
  external_id?: string | null;
  origin_id?: string | null;
}

interface RawDel {
  id: string;
  message_id: string;
  channel: string;
  status: string;
  attempts: number;
  last_error: string;
  updated_at: number;
}

function fromConv(r: RawConv): Conversation {
  return {
    id: r.id,
    kind: r.kind,
    botId: r.bot_id,
    peerBotId: r.peer_bot_id,
    createdAt: r.created_at,
    updatedAt: r.updated_at,
  };
}

function fromMsg(r: RawMsg): ChatMessage {
  let images: string[] = [];
  try {
    images = JSON.parse(r.images) as string[];
  } catch {
    images = [];
  }
  return {
    id: r.id,
    conversationId: r.conversation_id,
    senderId: r.sender_id,
    senderKind: r.sender_kind,
    senderName: r.sender_name,
    text: r.text,
    images,
    createdAt: r.created_at,
    peerBotId: r.peer_bot_id ?? undefined,
    source: r.source === "app" ? "app" : "village",
    externalId: r.external_id || undefined,
    originId: r.origin_id || undefined,
  };
}
