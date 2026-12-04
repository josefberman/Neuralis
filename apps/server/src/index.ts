import { randomBytes } from "node:crypto";
import { fileURLToPath } from "node:url";
import { dirname, join } from "node:path";
import { Store } from "./db.js";
import { buildServer } from "./http.js";
import { ChatStore } from "./chatStore.js";
import { World } from "./world.js";

const PORT = Number(process.env.PORT ?? 8787);
const HOST = process.env.HOST ?? "0.0.0.0";
const ROOT = dirname(fileURLToPath(import.meta.url));
const DATA = process.env.NEURALIS_DB ?? join(ROOT, "../data/world.sqlite");
const CHAT_DB = process.env.NEURALIS_CHAT_DB ?? join(ROOT, "../data/chat.sqlite");
const WEB_ROOT = process.env.NEURALIS_WEB_ROOT ?? join(ROOT, "../public");
const PUBLIC_BASE = process.env.NEURALIS_PUBLIC_BASE ?? `http://127.0.0.1:${PORT}`;

const world = new World();
const store = new Store(DATA);
const loaded = store.load();
if (loaded) {
  world.load(loaded.world, loaded.keys);
  console.log(`Loaded town from ${DATA} — day ${world.day}, ${world.clock()}`);
} else {
  for (let i = 0; i < 140; i++) world.step();
  console.log(`Seeded a new town at ${world.clock()}.`);
}

for (const p of store.loadBots()) {
  if (!p.externalId) p.externalId = "";
  world.botProfiles.set(p.residentId, p);
}
for (const [key, id] of world.apiKeys) {
  const r = world.residents.get(id);
  if (!r || r.kind !== "agent") continue;
  if (world.botProfiles.has(id)) {
    const p = world.botProfiles.get(id)!;
    if (!p.apiKey) p.apiKey = key;
    if (!p.externalId) p.externalId = "";
    continue;
  }
  world.botProfiles.set(id, {
    residentId: id,
    externalId: "",
    title: r.title ?? "",
    model: r.model ?? "Mage",
    brain: null,
    apiKey: key,
    lastSeenAt: 0,
    thinking: false,
    thinkingStatus: "",
    thinkingConversationId: "",
  });
}

const ownerToken = ensureOwnerToken(store);
const chat = new ChatStore(CHAT_DB);
const app = await buildServer(world, {
  ownerToken,
  chat,
  publicBase: PUBLIC_BASE,
  webRoot: WEB_ROOT,
  onPersist: () => store.save(world),
});

setInterval(() => {
  try {
    store.save(world);
  } catch (err) {
    console.error("persist failed", err);
  }
}, 5_000);

const shutdown = async () => {
  store.save(world);
  await app.close();
  process.exit(0);
};
process.on("SIGINT", shutdown);
process.on("SIGTERM", shutdown);

await app.listen({ port: PORT, host: HOST });
console.log(`Neuralis server on http://localhost:${PORT}`);
console.log(`Viewer WS  ws://localhost:${PORT}/ws`);
console.log(`Bot API    http://localhost:${PORT}/api/v1`);
console.log(`Owner API  http://localhost:${PORT}/api/v1/owner/*`);

function ensureOwnerToken(s: Store): string {
  if (process.env.NEURALIS_OWNER_TOKEN?.trim()) return process.env.NEURALIS_OWNER_TOKEN.trim();
  const existing = s.get("owner_token");
  if (existing) {
    console.log("Owner token loaded from the database (set NEURALIS_OWNER_TOKEN to override).");
    return existing;
  }
  const token = `nlis_own_${randomBytes(24).toString("hex")}`;
  s.set("owner_token", token);
  console.log("");
  console.log("=== Neuralis owner token (save this; it is shown once) ===");
  console.log(token);
  console.log("Set NEURALIS_OWNER_TOKEN to reuse it, and paste it into the Unity Settings panel.");
  console.log("");
  return token;
}
