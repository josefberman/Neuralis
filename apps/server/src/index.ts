import { fileURLToPath } from "node:url";
import { dirname, join } from "node:path";
import { Store } from "./db.js";
import { buildServer } from "./http.js";
import { World } from "./world.js";

const PORT = Number(process.env.PORT ?? 8787);
const HOST = process.env.HOST ?? "0.0.0.0";
const DATA = process.env.NEURALIS_DB ?? join(dirname(fileURLToPath(import.meta.url)), "../data/world.sqlite");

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

const app = await buildServer(world);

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
