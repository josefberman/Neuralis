import { createRequire } from "node:module";
import { mkdirSync } from "node:fs";
import { dirname } from "node:path";

const { DatabaseSync } = createRequire(import.meta.url)("node:sqlite") as typeof import("node:sqlite");
import type { PersistedWorld, World } from "./world.js";

export class Store {
  private db: InstanceType<typeof DatabaseSync>;

  constructor(path: string) {
    mkdirSync(dirname(path), { recursive: true });
    this.db = new DatabaseSync(path);
    this.db.exec(`
      CREATE TABLE IF NOT EXISTS kv (
        k TEXT PRIMARY KEY,
        v TEXT NOT NULL
      );
    `);
  }

  get(k: string): string | null {
    const row = this.db.prepare("SELECT v FROM kv WHERE k = ?").get(k) as { v: string } | undefined;
    return row?.v ?? null;
  }

  set(k: string, v: string): void {
    this.db
      .prepare("INSERT INTO kv (k, v) VALUES (?, ?) ON CONFLICT(k) DO UPDATE SET v = excluded.v")
      .run(k, v);
  }

  load(): { world: PersistedWorld; keys: Record<string, string> } | null {
    const worldRow = this.db.prepare("SELECT v FROM kv WHERE k = ?").get("world") as
      | { v: string }
      | undefined;
    if (!worldRow) return null;
    const keysRow = this.db.prepare("SELECT v FROM kv WHERE k = ?").get("keys") as
      | { v: string }
      | undefined;
    try {
      const world = JSON.parse(worldRow.v) as PersistedWorld;
      const keys = keysRow ? (JSON.parse(keysRow.v) as Record<string, string>) : {};
      return { world, keys };
    } catch {
      return null;
    }
  }

  save(world: World): void {
    const { world: data, keys } = world.persist();
    const upsert = this.db.prepare(
      "INSERT INTO kv (k, v) VALUES (?, ?) ON CONFLICT(k) DO UPDATE SET v = excluded.v",
    );
    upsert.run("world", JSON.stringify(data));
    upsert.run("keys", JSON.stringify(keys));
    upsert.run("bots", JSON.stringify([...world.botProfiles.values()]));
  }

  loadBots(): import("./bots.js").BotProfile[] {
    const row = this.get("bots");
    if (!row) return [];
    try {
      return JSON.parse(row) as import("./bots.js").BotProfile[];
    } catch {
      return [];
    }
  }
}
