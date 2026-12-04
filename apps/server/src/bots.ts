import { AGENT_COLORS } from "./seed.js";
import type { Presence, PublicBot, Resident } from "@neuralis/shared";
import { NAME_MAX_LEN, tileCenter, type Place } from "@neuralis/shared";
import type { World } from "./world.js";

export const MODELS = ["Mage", "Barbarian", "Rogue", "Knight"] as const;

export interface BotBrain {
  webhookUrl: string;
  webhookSecret: string;
  signatureHeader: string;
}

export interface BotProfile {
  residentId: string;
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
  const dt = now - profile.lastSeenAt;
  if (dt < ONLINE_MS) return "online";
  if (dt < IDLE_MS) return "idle";
  return "offline";
}

export function publicBot(_world: World, resident: Resident, profile: BotProfile): PublicBot {
  return {
    id: resident.id,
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

export function createAgent(world: World, input: {
  name: string;
  title?: string;
  color?: string;
  model?: string;
  brain?: BotBrain | null;
}): { resident: Resident; home: Place; apiKey: string; profile: BotProfile } {
  const name = input.name.trim();
  if (!name) throw Object.assign(new Error("name is required"), { statusCode: 400 });
  if (name.length > NAME_MAX_LEN) {
    throw Object.assign(new Error(`name exceeds ${NAME_MAX_LEN} characters`), { statusCode: 400 });
  }
  const house = world.vacantHouses()[0];
  if (!house) throw Object.assign(new Error("No vacant houses left in town"), { statusCode: 409 });
  const id = crypto.randomUUID();
  const color = sanitizeColor(input.color) ?? AGENT_COLORS[world.residents.size % AGENT_COLORS.length]!;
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
    model: parseModel(input.model),
  };
  house.ownerResidentId = id;
  world.residents.set(id, resident);
  const apiKey = `nlis_${crypto.randomUUID().replaceAll("-", "")}`;
  world.apiKeys.set(apiKey, id);
  world.remember(resident, "Registered as a resident.");
  const profile: BotProfile = {
    residentId: id,
    title: (input.title ?? "").trim(),
    model: parseModel(input.model),
    brain: input.brain ?? null,
    apiKey,
    lastSeenAt: Date.now(),
    thinking: false,
    thinkingStatus: "",
    thinkingConversationId: "",
  };
  world.botProfiles.set(id, profile);
  return { resident, home: house, apiKey, profile };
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

function sanitizeColor(color: string | undefined): string | null {
  if (!color) return null;
  return /^#[0-9a-fA-F]{6}$/.test(color) ? color : null;
}
