import Fastify from "fastify";
import cors from "@fastify/cors";
import websocket from "@fastify/websocket";
import {
  NAME_MAX_LEN,
  TICK_MS,
  tileCenter,
  type BotAction,
  type BotClientMessage,
  type RegisterRequest,
  type Resident,
} from "@neuralis/shared";
import { applyAction } from "./actions.js";
import { observe } from "./observe.js";
import { AGENT_COLORS } from "./seed.js";
import type { World } from "./world.js";

export async function buildServer(world: World) {
  const app = Fastify({ logger: false });
  await app.register(cors, { origin: true });
  await app.register(websocket);

  const viewers = new Set<{ send: (s: string) => void }>();
  const bots = new Map<string, Set<{ send: (s: string) => void }>>();

  app.get("/health", async () => ({ ok: true, tick: world.tick, clock: world.clock() }));

  app.get("/api/v1/world", async () => world.snapshot());

  app.post("/api/v1/register", async (req, reply) => {
    const body = (req.body ?? {}) as RegisterRequest;
    const name = (body.name ?? "").trim();
    if (!name) {
      return reply.code(400).send({ error: "name is required" });
    }
    if (name.length > NAME_MAX_LEN) {
      return reply.code(400).send({ error: `name exceeds ${NAME_MAX_LEN} characters` });
    }
    const house = world.vacantHouses()[0];
    if (!house) {
      return reply.code(409).send({ error: "No vacant houses left in town" });
    }
    const id = crypto.randomUUID();
    const color = sanitizeColor(body.color) ?? AGENT_COLORS[world.residents.size % AGENT_COLORS.length]!;
    const door = world.doorFor(house);
    const resident: Resident = {
      id,
      name,
      color,
      homePlaceId: house.id,
      position: tileCenter(door),
      heading: 0,
      activity: "idle",
      insidePlaceId: null,
      path: [],
      memory: [{ t: world.worldMinutes(), text: `Arrived in Neuralis. Home is ${house.name}.` }],
      kind: "agent",
    };
    house.ownerResidentId = id;
    world.residents.set(id, resident);
    const apiKey = `nlis_${crypto.randomUUID().replaceAll("-", "")}`;
    world.apiKeys.set(apiKey, id);
    world.remember(resident, "Registered as a resident.");
    return { apiKey, resident, home: house };
  });

  app.get("/api/v1/me", async (req, reply) => {
    const resident = auth(world, req.headers.authorization);
    if (!resident) return reply.code(401).send({ error: "Invalid or missing API key" });
    return observe(world, resident);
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
    return { ...result, you: resident };
  });

  app.get("/ws", { websocket: true }, (socket) => {
    const client = {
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
    const client = {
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
        client.send(JSON.stringify({ type: "observe", observe: observe(world, resident) }));
        return;
      }
      if (msg.type === "action") {
        const result = applyAction(world, resident, msg.action);
        if (!result.ok) {
          client.send(JSON.stringify({ type: "error", error: result.error }));
          return;
        }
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

function sanitizeColor(color: string | undefined): string | null {
  if (!color) return null;
  return /^#[0-9a-fA-F]{6}$/.test(color) ? color : null;
}
