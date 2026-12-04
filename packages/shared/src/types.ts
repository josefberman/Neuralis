export type Activity =
  | "idle"
  | "walking"
  | "sleeping"
  | "working"
  | "chatting"
  | "reading"
  | "eating"
  | "relaxing";

export type PlaceKind = "house" | "town_hall" | "library" | "cafe" | "park" | "workshop";

export type Terrain = "grass" | "road" | "plaza" | "water";

export type ResidentKind = "demo" | "agent";

export type Presence = "online" | "idle" | "offline";

export type BotModel = "Mage" | "Barbarian" | "Rogue" | "Knight";

export interface Vec2 {
  x: number;
  y: number;
}

export interface MemoryEntry {
  t: number;
  text: string;
}

export interface Resident {
  id: string;
  name: string;
  color: string;
  homePlaceId: string;
  position: Vec2;
  heading: number;
  activity: Activity;
  insidePlaceId: string | null;
  path: Vec2[];
  memory: MemoryEntry[];
  kind: ResidentKind;
  title?: string;
  model?: string;
  presence?: Presence;
  thinking?: boolean;
  thinkingStatus?: string;
  lastSeenAt?: number;
}

export interface Place {
  id: string;
  name: string;
  kind: PlaceKind;
  tile: Vec2;
  occupantIds: string[];
  ownerResidentId: string | null;
  description: string;
  accentColor: string;
}

export interface ChatLine {
  id: string;
  residentId: string;
  name: string;
  text: string;
  t: number;
  tile: Vec2;
}

export interface TownMap {
  width: number;
  height: number;
  tiles: Terrain[];
}

export interface WorldSnapshot {
  tick: number;
  timeOfDay: number;
  day: number;
  date?: string;
  sunrise?: number;
  sunset?: number;
  residents: Resident[];
  places: Place[];
  map: TownMap;
  chats: ChatLine[];
}

export const ACTIVITIES: readonly Activity[] = [
  "idle",
  "walking",
  "sleeping",
  "working",
  "chatting",
  "reading",
  "eating",
  "relaxing",
] as const;
