import {
  CHAT_CAP,
  MEMORY_CAP,
  MINUTES_PER_DAY,
  MINUTES_PER_TICK,
  WALK_SPEED,
  buildTownMap,
  calendarDaysBetween,
  clockFromMinutes,
  doorTile,
  envNow,
  formatClock,
  jerusalemLocal,
  nearestWalkable,
  resolveClockMode,
  sunriseSunsetMinutes,
  tileCenter,
  type ChatLine,
  type ClockMode,
  type Place,
  type Resident,
  type TownMap,
  type Vec2,
  type WorldSnapshot,
} from "@neuralis/shared";
import { findPath } from "./pathfinding.js";
import { DEMO_ROLES, desiredState } from "./schedule.js";
import { seedDemoResidents, seedPlaces } from "./seed.js";
import { stepDemoAi } from "./demoAi.js";
import { decorateResident, type BotProfile } from "./bots.js";

export interface PersistedWorld {
  tick: number;
  timeOfDay: number;
  day: number;
  date?: string;
  foundedAt?: string;
  residents: Resident[];
  places: Place[];
  chats: ChatLine[];
  lastRosterSyncAt?: number;
}

export interface WorldOptions {
  clock?: ClockMode;
  now?: () => Date;
  foundedAt?: string;
}

export class World {
  tick = 0;
  timeOfDay = 7 * 60;
  day = 1;
  date = "";
  foundedAt = "";
  sunrise = 6 * 60;
  sunset = 18 * 60;
  readonly clockMode: ClockMode;
  now: () => Date;
  readonly map: TownMap;
  residents = new Map<string, Resident>();
  places = new Map<string, Place>();
  chats: ChatLine[] = [];
  apiKeys = new Map<string, string>();
  botProfiles = new Map<string, BotProfile>();
  lastRosterSyncAt = 0;
  listeners = new Set<(snap: WorldSnapshot) => void>();

  constructor(opts: WorldOptions = {}) {
    this.clockMode = opts.clock ?? resolveClockMode(process.env.NEURALIS_CLOCK);
    this.now = opts.now ?? (() => envNow(process.env.NEURALIS_NOW));
    this.foundedAt = opts.foundedAt ?? "";
    this.map = buildTownMap();
    this.resetSeed();
  }

  resetSeed(): void {
    this.places.clear();
    this.residents.clear();
    const places = seedPlaces();
    const residents = seedDemoResidents(places);
    for (const p of places) this.places.set(p.id, p);
    for (const r of residents) this.residents.set(r.id, r);
    this.chats = [];
    this.tick = 0;
    if (this.clockMode === "israel") {
      const local = jerusalemLocal(this.now());
      this.foundedAt = this.foundedAt || local.date;
      this.syncWallClock();
    } else {
      this.timeOfDay = 7 * 60;
      this.day = 1;
      this.date = this.foundedAt || "";
      this.refreshSun();
    }
  }

  load(data: PersistedWorld, keys: Record<string, string>): void {
    this.tick = data.tick;
    this.timeOfDay = data.timeOfDay;
    this.day = data.day;
    this.foundedAt = data.foundedAt ?? this.foundedAt;
    this.date = data.date ?? this.date;
    this.places.clear();
    this.residents.clear();
    for (const p of data.places) this.places.set(p.id, p);
    for (const r of data.residents) this.residents.set(r.id, r);
    this.chats = data.chats ?? [];
    this.apiKeys.clear();
    this.botProfiles.clear();
    this.lastRosterSyncAt = data.lastRosterSyncAt ?? 0;
    for (const [k, v] of Object.entries(keys)) this.apiKeys.set(k, v);
    for (const d of seedPlaces()) {
      if (!this.places.has(d.id)) this.places.set(d.id, d);
    }
    // Real bots keep their houses across restart; never re-seed a demo into one.
    for (const r of this.residents.values()) {
      if (r.kind !== "agent") continue;
      const home = this.places.get(r.homePlaceId);
      if (home) home.ownerResidentId = r.id;
    }
    for (const r of [...this.residents.values()]) {
      if (r.kind !== "demo") continue;
      const home = this.places.get(r.homePlaceId);
      if (!home || !home.ownerResidentId || home.ownerResidentId === r.id) continue;
      this.residents.delete(r.id);
      home.occupantIds = home.occupantIds.filter((id) => id !== r.id);
    }
    if (this.clockMode === "israel") this.syncWallClock();
    else this.refreshSun();
  }

  persist(): { world: PersistedWorld; keys: Record<string, string> } {
    return {
      world: {
        tick: this.tick,
        timeOfDay: this.timeOfDay,
        day: this.day,
        date: this.date,
        foundedAt: this.foundedAt,
        residents: [...this.residents.values()],
        places: [...this.places.values()],
        chats: this.chats,
        lastRosterSyncAt: this.lastRosterSyncAt,
      },
      keys: Object.fromEntries(this.apiKeys),
    };
  }

  snapshot(): WorldSnapshot {
    return {
      tick: this.tick,
      timeOfDay: this.timeOfDay,
      day: this.day,
      date: this.date,
      sunrise: this.sunrise,
      sunset: this.sunset,
      residents: [...this.residents.values()].map((r) =>
        decorateResident(cloneResident(r), this.botProfiles.get(r.id)),
      ),
      places: [...this.places.values()].map(clonePlace),
      map: this.map,
      chats: this.chats.slice(-20),
    };
  }

  step(): void {
    this.tick += 1;
    if (this.clockMode === "israel") {
      this.syncWallClock();
    } else {
      this.timeOfDay += MINUTES_PER_TICK;
      if (this.timeOfDay >= MINUTES_PER_DAY) {
        this.timeOfDay -= MINUTES_PER_DAY;
        this.day += 1;
        for (const r of this.residents.values()) {
          this.remember(r, `A new day in Neuralis — day ${this.day}.`);
        }
      }
      this.refreshSun();
    }

    for (const r of this.residents.values()) {
      this.advanceMovement(r);
      if (r.kind === "demo") stepDemoAi(this, r);
    }
  }

  syncWallClock(): void {
    const local = jerusalemLocal(this.now());
    if (!this.foundedAt) this.foundedAt = local.date;
    const prev = this.date;
    this.date = local.date;
    this.timeOfDay = local.minutes;
    this.day = Math.max(1, calendarDaysBetween(this.foundedAt, local.date) + 1);
    this.refreshSun();
    if (prev && prev !== local.date) {
      for (const r of this.residents.values()) {
        this.remember(r, `A new day in Neuralis — ${local.date}.`);
      }
    }
  }

  refreshSun(): void {
    const at = this.clockMode === "israel" ? this.now() : this.simDate();
    const sun = sunriseSunsetMinutes(at);
    this.sunrise = sun.sunrise;
    this.sunset = sun.sunset;
  }

  private simDate(): Date {
    const base = this.foundedAt || jerusalemLocal(this.now()).date;
    const [y, m, d] = base.split("-").map(Number);
    const minutes = ((this.timeOfDay % MINUTES_PER_DAY) + MINUTES_PER_DAY) % MINUTES_PER_DAY;
    return new Date(Date.UTC(y ?? 2026, (m ?? 1) - 1, (d ?? 1) + (this.day - 1), 0, minutes));
  }

  remember(resident: Resident, text: string): void {
    resident.memory.push({ t: this.worldMinutes(), text });
    if (resident.memory.length > MEMORY_CAP) {
      resident.memory.splice(0, resident.memory.length - MEMORY_CAP);
    }
  }

  worldMinutes(): number {
    return (this.day - 1) * MINUTES_PER_DAY + this.timeOfDay;
  }

  clock(): string {
    return formatClock(this.timeOfDay);
  }

  hour(): number {
    return clockFromMinutes(this.timeOfDay).hour;
  }

  vacantHouses(): Place[] {
    return [...this.places.values()].filter((p) => p.kind === "house" && !p.ownerResidentId);
  }

  doorFor(place: Place): Vec2 {
    return doorTile(this.map, place.tile);
  }

  pathToPlace(from: Vec2, place: Place): Vec2[] {
    const start = nearestWalkable(this.map, from);
    const goal = this.doorFor(place);
    return findPath(this.map, start, goal);
  }

  pathToTile(from: Vec2, tile: Vec2): Vec2[] {
    const start = nearestWalkable(this.map, from);
    const goal = nearestWalkable(this.map, tile);
    return findPath(this.map, start, goal);
  }

  leavePlace(resident: Resident): boolean {
    if (!resident.insidePlaceId) return false;
    const place = this.places.get(resident.insidePlaceId);
    if (place) {
      place.occupantIds = place.occupantIds.filter((id) => id !== resident.id);
      const door = this.doorFor(place);
      resident.position = tileCenter(door);
    }
    this.remember(resident, `Left ${place?.name ?? "a building"}.`);
    resident.insidePlaceId = null;
    if (resident.activity === "sleeping") resident.activity = "idle";
    return true;
  }

  enterPlace(resident: Resident, place: Place): boolean {
    if (resident.insidePlaceId === place.id) return true;
    if (resident.insidePlaceId) this.leavePlace(resident);
    const door = this.doorFor(place);
    if (Math.hypot(resident.position.x - (door.x + 0.5), resident.position.y - (door.y + 0.5)) > 1.6) {
      return false;
    }
    resident.insidePlaceId = place.id;
    resident.path = [];
    resident.position = tileCenter(place.tile);
    if (!place.occupantIds.includes(resident.id)) place.occupantIds.push(resident.id);
    this.remember(resident, `Entered ${place.name}.`);
    return true;
  }

  beginWalk(resident: Resident, path: Vec2[]): void {
    resident.path = path;
    if (path.length > 0) resident.activity = "walking";
  }

  say(resident: Resident, text: string): ChatLine {
    const tile = resident.insidePlaceId
      ? (this.places.get(resident.insidePlaceId)?.tile ?? snap(resident.position))
      : snap(resident.position);
    const line: ChatLine = {
      id: crypto.randomUUID(),
      residentId: resident.id,
      name: resident.name,
      text,
      t: this.worldMinutes(),
      tile,
    };
    this.chats.push(line);
    if (this.chats.length > CHAT_CAP) this.chats.splice(0, this.chats.length - CHAT_CAP);
    this.remember(resident, `Said: “${text}”`);
    for (const other of this.residents.values()) {
      if (other.id === resident.id) continue;
      if (this.canHear(other, resident, tile)) {
        this.remember(other, `${resident.name} said: “${text}”`);
      }
    }
    return line;
  }

  canHear(listener: Resident, speaker: Resident, origin: Vec2): boolean {
    if (listener.insidePlaceId && listener.insidePlaceId === speaker.insidePlaceId) return true;
    if (listener.insidePlaceId || speaker.insidePlaceId) return false;
    const lp = snap(listener.position);
    return Math.abs(lp.x - origin.x) + Math.abs(lp.y - origin.y) <= 3;
  }

  nearbyResidents(resident: Resident): Resident[] {
    return [...this.residents.values()].filter((other) => {
      if (other.id === resident.id) return false;
      if (resident.insidePlaceId) return other.insidePlaceId === resident.insidePlaceId;
      if (other.insidePlaceId) return false;
      return (
        Math.abs(other.position.x - resident.position.x) +
          Math.abs(other.position.y - resident.position.y) <=
        4
      );
    });
  }

  nearbyPlaces(resident: Resident): Place[] {
    return [...this.places.values()].filter((p) => {
      const d = Math.abs(p.tile.x - resident.position.x) + Math.abs(p.tile.y - resident.position.y);
      return d <= 5;
    });
  }

  demoDesired(resident: Resident) {
    return desiredState(resident, this.timeOfDay, DEMO_ROLES[resident.id]);
  }

  private advanceMovement(resident: Resident): void {
    if (resident.path.length === 0) {
      if (resident.activity === "walking") resident.activity = "idle";
      return;
    }
    if (resident.insidePlaceId) this.leavePlace(resident);

    const next = resident.path[0];
    if (!next) return;
    const target = tileCenter(next);
    const dx = target.x - resident.position.x;
    const dy = target.y - resident.position.y;
    const d = Math.hypot(dx, dy);
    if (d < 0.05) {
      resident.position = target;
      resident.path.shift();
      return;
    }
    const step = Math.min(WALK_SPEED, d);
    resident.position = {
      x: resident.position.x + (dx / d) * step,
      y: resident.position.y + (dy / d) * step,
    };
    resident.heading = Math.atan2(dx, dy);
    resident.activity = "walking";
  }
}

function snap(pos: Vec2): Vec2 {
  return { x: Math.floor(pos.x), y: Math.floor(pos.y) };
}

function cloneResident(r: Resident): Resident {
  return {
    ...r,
    position: { ...r.position },
    path: r.path.map((p) => ({ ...p })),
    memory: r.memory.map((m) => ({ ...m })),
  };
}

function clonePlace(p: Place): Place {
  return {
    ...p,
    tile: { ...p.tile },
    occupantIds: [...p.occupantIds],
  };
}
