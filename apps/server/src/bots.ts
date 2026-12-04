import { AGENT_COLORS, DEMO_RESIDENTS, type DemoSeed } from "./seed.js";
import type { Presence, PublicBot, Resident } from "@neuralis/shared";
import { NAME_MAX_LEN, tileCenter, type Place } from "@neuralis/shared";
import type { World } from "./world.js";

/** Restore evicted demos only while fewer than this many roster bots live in town. */
export const DEMO_FILL_CAP = DEMO_RESIDENTS.length;

export const MODELS = ["Mage", "Barbarian", "Rogue", "Knight"] as const;

export interface BotBrain {
  webhookUrl: string;
  webhookSecret: string;
  signatureHeader: string;
}

export interface BotProfile {
  residentId: string;
  externalId: string;
  title: string;
  model: string;
  brain: BotBrain | null;
  apiKey: string;
  lastSeenAt: number;
  thinking: boolean;
  thinkingStatus: string;
  thinkingConversationId: string;
}

const ONLINE_MS = 90_000;
const IDLE_MS = 15 * 60_000;

export function presenceOf(profile: BotProfile | undefined, now = Date.now()): Presence {
  if (!profile) return "offline";
  if (profile.thinking) return "idle";
  const dt = now - (profile.lastSeenAt || 0);
  if (dt < ONLINE_MS || Boolean(profile.brain?.webhookUrl)) return "online";
  if (dt < IDLE_MS) return "idle";
  return "offline";
}

export function publicBot(_world: World, resident: Resident, profile: BotProfile): PublicBot {
  return {
    id: resident.id,
    externalId: profile.externalId || resident.id,
    name: resident.name,
    title: profile.title,
    color: resident.color,
    model: profile.model,
    homePlaceId: resident.homePlaceId,
    presence: presenceOf(profile),
    thinking: profile.thinking,
    thinkingStatus: profile.thinkingStatus,
    hasBrain: Boolean(profile.brain?.webhookUrl),
  };
}

export function decorateResident(resident: Resident, profile: BotProfile | undefined): Resident {
  if (!profile) return resident;
  return {
    ...resident,
    title: profile.title,
    model: profile.model,
    presence: presenceOf(profile),
    thinking: profile.thinking,
    thinkingStatus: profile.thinkingStatus,
    lastSeenAt: profile.lastSeenAt,
  };
}

export function parseBrain(raw: unknown): BotBrain | null {
  if (!raw || typeof raw !== "object") return null;
  const b = raw as {
    webhook_url?: string;
    webhook_secret?: string;
    signature_header?: string;
    webhookUrl?: string;
    webhookSecret?: string;
    signatureHeader?: string;
  };
  const url = (b.webhook_url ?? b.webhookUrl ?? "").trim();
  const secret = (b.webhook_secret ?? b.webhookSecret ?? "").trim();
  if (!url || !secret) return null;
  try {
    const parsed = new URL(url);
    if (parsed.protocol !== "http:" && parsed.protocol !== "https:") return null;
  } catch {
    return null;
  }
  return {
    webhookUrl: url,
    webhookSecret: secret,
    signatureHeader: (b.signature_header ?? b.signatureHeader ?? "X-Neuralis-Signature").trim(),
  };
}

export function parseModel(raw: string | undefined): string {
  if (!raw) return "Mage";
  const hit = MODELS.find((m) => m.toLowerCase() === raw.toLowerCase());
  return hit ?? "Mage";
}

export function parseExternalId(raw: string | undefined): string {
  const id = (raw ?? "").trim();
  if (!id) throw Object.assign(new Error("external_id is required"), { statusCode: 400 });
  if (!/^[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}$/i.test(id)) {
    throw Object.assign(new Error("external_id must be a UUID"), { statusCode: 400 });
  }
  return id.toLowerCase();
}

export function findByExternalId(
  world: World,
  externalId: string,
): { resident: Resident; profile: BotProfile } | null {
  const want = externalId.toLowerCase();
  for (const [id, profile] of world.botProfiles) {
    const got = (profile.externalId || id).toLowerCase();
    if (got !== want && id.toLowerCase() !== want) continue;
    const resident = world.residents.get(id);
    if (resident) return { resident, profile };
  }
  return null;
}

export function rosterBotCount(world: World): number {
  let n = 0;
  for (const r of world.residents.values()) {
    if (r.kind !== "agent") continue;
    if (world.botProfiles.get(r.id)?.externalId) n++;
  }
  return n;
}

export function removeDemo(world: World, resident: Resident): boolean {
  if (resident.kind !== "demo") return false;
  if (resident.insidePlaceId) world.leavePlace(resident);
  const home = world.places.get(resident.homePlaceId);
  if (home && home.ownerResidentId === resident.id) home.ownerResidentId = null;
  for (const place of world.places.values()) {
    place.occupantIds = place.occupantIds.filter((id) => id !== resident.id);
  }
  world.residents.delete(resident.id);
  return true;
}

export function evictOneDemo(world: World): Resident | null {
  for (const seed of DEMO_RESIDENTS) {
    const resident = world.residents.get(seed.id);
    if (!resident || resident.kind !== "demo") continue;
    removeDemo(world, resident);
    return resident;
  }
  return null;
}

export function restoreDemos(world: World): Resident[] {
  if (rosterBotCount(world) >= DEMO_FILL_CAP) return [];
  const restored: Resident[] = [];
  for (const seed of DEMO_RESIDENTS) {
    if (rosterBotCount(world) >= DEMO_FILL_CAP) break;
    if (world.residents.has(seed.id)) continue;
    const house = world.places.get(seed.homePlaceId);
    if (!house || house.kind !== "house" || house.ownerResidentId) continue;
    restored.push(spawnDemo(world, seed, house));
  }
  return restored;
}

function spawnDemo(world: World, seed: DemoSeed, house: Place): Resident {
  house.ownerResidentId = seed.id;
  const resident: Resident = {
    id: seed.id,
    name: seed.name,
    color: seed.color,
    homePlaceId: seed.homePlaceId,
    position: tileCenter(house.tile),
    heading: 0,
    activity: "idle",
    insidePlaceId: null,
    path: [],
    memory: [{ t: world.worldMinutes(), text: `Returned to ${house.name}.` }],
    kind: "demo",
  };
  world.residents.set(seed.id, resident);
  return resident;
}

function claimHouse(world: World, displaceDemos: boolean): { house: Place; displaced: Resident | null } | null {
  const vacant = world.vacantHouses()[0];
  if (vacant) return { house: vacant, displaced: null };
  if (!displaceDemos) return null;
  const displaced = evictOneDemo(world);
  const house = world.vacantHouses()[0];
  if (!house) return null;
  return { house, displaced };
}

export function createAgent(world: World, input: {
  name: string;
  title?: string;
  color?: string;
  model?: string;
  brain?: BotBrain | null;
  externalId?: string;
}): { resident: Resident; home: Place; apiKey: string; profile: BotProfile; displaced: Resident | null } {
  const name = input.name.trim();
  if (!name) throw Object.assign(new Error("name is required"), { statusCode: 400 });
  if (name.length > NAME_MAX_LEN) {
    throw Object.assign(new Error(`name exceeds ${NAME_MAX_LEN} characters`), { statusCode: 400 });
  }
  const externalId = input.externalId ? parseExternalId(input.externalId) : "";
  if (externalId && findByExternalId(world, externalId)) {
    throw Object.assign(new Error("A bot with that external_id already lives here"), { statusCode: 409 });
  }
  const claimed = claimHouse(world, Boolean(externalId));
  const house = claimed?.house;
  const displaced = claimed?.displaced ?? null;
  if (!house) throw Object.assign(new Error("No vacant houses left in town"), { statusCode: 409 });
  const agents = [...world.residents.values()].filter((r) => r.kind === "agent").length;
  const id = externalId || crypto.randomUUID();
  if (world.residents.has(id)) {
    throw Object.assign(new Error("id already in use"), { statusCode: 409 });
  }
  const color = sanitizeColor(input.color) ?? AGENT_COLORS[agents % AGENT_COLORS.length]!;
  const model = input.model ? parseModel(input.model) : MODELS[agents % MODELS.length]!;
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
    title: (input.title ?? "").trim(),
    model,
  };
  house.ownerResidentId = id;
  world.residents.set(id, resident);
  const apiKey = `nlis_${crypto.randomUUID().replaceAll("-", "")}`;
  world.apiKeys.set(apiKey, id);
  world.remember(resident, "Registered as a resident.");
  const profile: BotProfile = {
    residentId: id,
    externalId,
    title: (input.title ?? "").trim(),
    model,
    brain: input.brain ?? null,
    apiKey,
    lastSeenAt: Date.now(),
    thinking: false,
    thinkingStatus: "",
    thinkingConversationId: "",
  };
  world.botProfiles.set(id, profile);
  return { resident, home: house, apiKey, profile, displaced };
}

export interface RosterItem {
  external_id: string;
  name: string;
  description?: string;
}

export function syncRoster(
  world: World,
  items: RosterItem[],
): {
  added: { bot: PublicBot; apiKey: string }[];
  updated: PublicBot[];
  removed: { id: string; externalId: string; name: string }[];
  unchanged: PublicBot[];
  skipped: { external_id: string; name: string }[];
  displaced: { id: string; name: string }[];
} {
  const wanted = new Map<string, RosterItem>();
  for (const raw of items) {
    const externalId = parseExternalId(raw.external_id);
    const name = (raw.name ?? "").trim();
    if (!name) throw Object.assign(new Error("name is required"), { statusCode: 400 });
    wanted.set(externalId, { external_id: externalId, name, description: (raw.description ?? "").trim() });
  }

  const removed: { id: string; externalId: string; name: string }[] = [];
  for (const [id, profile] of [...world.botProfiles]) {
    const ext = (profile.externalId || "").toLowerCase();
    if (!ext) continue;
    if (wanted.has(ext)) continue;
    const resident = world.residents.get(id);
    removed.push({ id, externalId: ext, name: resident?.name ?? "" });
    deleteAgent(world, id);
  }

  const added: { bot: PublicBot; apiKey: string }[] = [];
  const updated: PublicBot[] = [];
  const unchanged: PublicBot[] = [];
  const skipped: { external_id: string; name: string }[] = [];
  const displaced: { id: string; name: string }[] = [];
  for (const item of wanted.values()) {
    const existing = findByExternalId(world, item.external_id);
    if (!existing) {
      try {
        const created = createAgent(world, {
          name: item.name,
          title: item.description,
          externalId: item.external_id,
        });
        added.push({ bot: publicBot(world, created.resident, created.profile), apiKey: created.apiKey });
        if (created.displaced) displaced.push({ id: created.displaced.id, name: created.displaced.name });
      } catch (err) {
        if ((err as { statusCode?: number }).statusCode === 409) {
          skipped.push({ external_id: item.external_id, name: item.name });
          continue;
        }
        throw err;
      }
      continue;
    }
    const { resident, profile } = existing;
    const title = item.description ?? "";
    const nameChanged = resident.name !== item.name;
    const titleChanged = profile.title !== title;
    if (nameChanged || titleChanged) {
      resident.name = item.name;
      profile.title = title;
      resident.title = title;
      updated.push(publicBot(world, resident, profile));
    } else {
      unchanged.push(publicBot(world, resident, profile));
    }
  }

  restoreDemos(world);
  world.lastRosterSyncAt = Date.now();
  return { added, updated, removed, unchanged, skipped, displaced };
}

export function upsertByExternalId(
  world: World,
  item: RosterItem,
): { created: boolean; apiKey?: string; bot: PublicBot; displaced?: Resident | null } {
  const externalId = parseExternalId(item.external_id);
  const existing = findByExternalId(world, externalId);
  if (!existing) {
    const created = createAgent(world, {
      name: item.name,
      title: item.description,
      externalId,
    });
    restoreDemos(world);
    world.lastRosterSyncAt = Date.now();
    return {
      created: true,
      apiKey: created.apiKey,
      bot: publicBot(world, created.resident, created.profile),
      displaced: created.displaced,
    };
  }
  const name = (item.name ?? existing.resident.name).trim();
  if (!name) throw Object.assign(new Error("name is required"), { statusCode: 400 });
  const title = item.description !== undefined ? item.description.trim() : existing.profile.title;
  existing.resident.name = name;
  existing.profile.title = title;
  existing.resident.title = title;
  world.lastRosterSyncAt = Date.now();
  return { created: false, bot: publicBot(world, existing.resident, existing.profile) };
}

export function deleteAgent(world: World, id: string): boolean {
  const resident = world.residents.get(id);
  if (!resident || resident.kind !== "agent") return false;
  if (resident.insidePlaceId) world.leavePlace(resident);
  const home = world.places.get(resident.homePlaceId);
  if (home && home.ownerResidentId === id) home.ownerResidentId = null;
  for (const [key, rid] of world.apiKeys) {
    if (rid === id) world.apiKeys.delete(key);
  }
  world.botProfiles.delete(id);
  world.residents.delete(id);
  return true;
}

export function keyFor(world: World, residentId: string): string | null {
  const profile = world.botProfiles.get(residentId);
  if (profile?.apiKey) return profile.apiKey;
  for (const [key, id] of world.apiKeys) {
    if (id === residentId) return key;
  }
  return null;
}

export function sanitizeColor(color: string | undefined): string | null {
  if (!color) return null;
  return /^#[0-9a-fA-F]{6}$/.test(color) ? color : null;
}
