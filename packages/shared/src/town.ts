import type { Place, Terrain, TownMap, Vec2 } from "./types.js";

export const TILE_SIZE = 4;
export const MAP_WIDTH = 19;
export const MAP_HEIGHT = 19;
export const TICK_MS = 100;
export const MINUTES_PER_TICK = 1;
export const MINUTES_PER_DAY = 24 * 60;
export const WALK_SPEED = 0.14;
export const VIEW_RADIUS = 4;
export const MEMORY_CAP = 24;
export const CHAT_CAP = 40;
export const SAY_MAX_LEN = 200;
export const NAME_MAX_LEN = 40;

export const ROAD_AXES = [3, 7, 11, 15] as const;

export function tileIndex(x: number, y: number, width = MAP_WIDTH): number {
  return y * width + x;
}

export function inBounds(x: number, y: number, map: TownMap = EMPTY_MAP): boolean {
  return x >= 0 && y >= 0 && x < map.width && y < map.height;
}

export function terrainAt(map: TownMap, x: number, y: number): Terrain | null {
  if (!inBounds(x, y, map)) return null;
  return map.tiles[tileIndex(x, y, map.width)] ?? null;
}

export function isWalkableTerrain(t: Terrain): boolean {
  return t === "road" || t === "plaza";
}

export function isWalkable(map: TownMap, x: number, y: number): boolean {
  const t = terrainAt(map, x, y);
  return t !== null && isWalkableTerrain(t);
}

export function tileCenter(tile: Vec2): Vec2 {
  return { x: tile.x + 0.5, y: tile.y + 0.5 };
}

export function worldFromTile(tile: Vec2): { x: number; z: number } {
  return { x: (tile.x + 0.5) * TILE_SIZE, z: (tile.y + 0.5) * TILE_SIZE };
}

export function snapTile(pos: Vec2): Vec2 {
  return { x: Math.floor(pos.x), y: Math.floor(pos.y) };
}

export function dist2(a: Vec2, b: Vec2): number {
  const dx = a.x - b.x;
  const dy = a.y - b.y;
  return dx * dx + dy * dy;
}

export function dist(a: Vec2, b: Vec2): number {
  return Math.sqrt(dist2(a, b));
}

export function clockFromMinutes(timeOfDay: number): { hour: number; minute: number } {
  const wrapped = ((timeOfDay % MINUTES_PER_DAY) + MINUTES_PER_DAY) % MINUTES_PER_DAY;
  return { hour: Math.floor(wrapped / 60), minute: wrapped % 60 };
}

export function formatClock(timeOfDay: number): string {
  const { hour, minute } = clockFromMinutes(timeOfDay);
  return `${String(hour).padStart(2, "0")}:${String(minute).padStart(2, "0")}`;
}

const EMPTY_MAP: TownMap = { width: MAP_WIDTH, height: MAP_HEIGHT, tiles: [] };

export function buildTownMap(): TownMap {
  const tiles: Terrain[] = Array.from({ length: MAP_WIDTH * MAP_HEIGHT }, () => "grass");
  const set = (x: number, y: number, t: Terrain) => {
    if (x < 0 || y < 0 || x >= MAP_WIDTH || y >= MAP_HEIGHT) return;
    tiles[tileIndex(x, y)] = t;
  };

  for (const axis of ROAD_AXES) {
    for (let i = 3; i <= 15; i++) {
      set(i, axis, "road");
      set(axis, i, "road");
    }
  }

  for (let x = 8; x <= 10; x++) {
    for (let y = 8; y <= 10; y++) {
      set(x, y, "plaza");
    }
  }

  set(9, 9, "water");
  return { width: MAP_WIDTH, height: MAP_HEIGHT, tiles };
}

export interface PlaceSeed {
  id: string;
  name: string;
  kind: Place["kind"];
  tile: Vec2;
  description: string;
  accentColor: string;
}

export const PLACE_SEEDS: readonly PlaceSeed[] = [
  {
    id: "town_hall",
    name: "Town Hall",
    kind: "town_hall",
    tile: { x: 9, y: 4 },
    description: "The clock-tower civic hall. Notices, meetings, and the mayor's desk.",
    accentColor: "#c4a574",
  },
  {
    id: "library",
    name: "North Library",
    kind: "library",
    tile: { x: 13, y: 4 },
    description: "Stacks, quiet tables, and a window that catches morning light.",
    accentColor: "#3d5a80",
  },
  {
    id: "cafe",
    name: "Lantern Cafe",
    kind: "cafe",
    tile: { x: 13, y: 8 },
    description: "Coffee, gossip, and a striped awning over two small tables.",
    accentColor: "#d97746",
  },
  {
    id: "workshop",
    name: "Moss Workshop",
    kind: "workshop",
    tile: { x: 5, y: 8 },
    description: "Tools, timber, and the smell of hot metal.",
    accentColor: "#6b7280",
  },
  {
    id: "park",
    name: "Plaza Park",
    kind: "park",
    tile: { x: 9, y: 9 },
    description: "A fountain square with benches, pines, and room to loiter.",
    accentColor: "#3f7d4e",
  },
  {
    id: "house_cedar",
    name: "Cedar Cottage",
    kind: "house",
    tile: { x: 4, y: 4 },
    description: "A small house with a cedar-stained roof.",
    accentColor: "#b5654a",
  },
  {
    id: "house_maple",
    name: "Maple House",
    kind: "house",
    tile: { x: 6, y: 4 },
    description: "Warm clapboard facing the north road.",
    accentColor: "#c08457",
  },
  {
    id: "house_blue",
    name: "Blue Door",
    kind: "house",
    tile: { x: 4, y: 6 },
    description: "A squat home with a painted door.",
    accentColor: "#4a6fa5",
  },
  {
    id: "house_hill",
    name: "Hillside",
    kind: "house",
    tile: { x: 6, y: 6 },
    description: "Tucked against the inner block, close to town hall.",
    accentColor: "#7b5ea7",
  },
  {
    id: "house_river",
    name: "Riverview",
    kind: "house",
    tile: { x: 12, y: 6 },
    description: "Looks toward the library stacks.",
    accentColor: "#5b8e7d",
  },
  {
    id: "house_lantern",
    name: "Lantern House",
    kind: "house",
    tile: { x: 14, y: 6 },
    description: "A narrow house beside the cafe street.",
    accentColor: "#d4a017",
  },
  {
    id: "house_forge",
    name: "Forge-side",
    kind: "house",
    tile: { x: 4, y: 10 },
    description: "Lives with the clang of the workshop.",
    accentColor: "#8a6a4f",
  },
  {
    id: "house_south",
    name: "Southgate",
    kind: "house",
    tile: { x: 6, y: 12 },
    description: "A quiet southern lot.",
    accentColor: "#6a8d73",
  },
  {
    id: "house_plaza",
    name: "Plaza View",
    kind: "house",
    tile: { x: 10, y: 12 },
    description: "Faces the park fountain from the south.",
    accentColor: "#c27c7c",
  },
  {
    id: "house_east",
    name: "Eastend",
    kind: "house",
    tile: { x: 14, y: 12 },
    description: "Last house before the eastern grass.",
    accentColor: "#5c7aea",
  },
  {
    id: "house_willow",
    name: "Willow",
    kind: "house",
    tile: { x: 4, y: 14 },
    description: "A vacant southern cottage, waiting for a resident.",
    accentColor: "#7a9e7e",
  },
  {
    id: "house_corner",
    name: "Cornerstone",
    kind: "house",
    tile: { x: 14, y: 14 },
    description: "A vacant corner lot at the south-east.",
    accentColor: "#9a7b4f",
  },
] as const;

const ORTHO: Vec2[] = [
  { x: 1, y: 0 },
  { x: -1, y: 0 },
  { x: 0, y: 1 },
  { x: 0, y: -1 },
];

export function neighbors4(tile: Vec2): Vec2[] {
  return ORTHO.map((d) => ({ x: tile.x + d.x, y: tile.y + d.y }));
}

export function doorTile(map: TownMap, placeTile: Vec2): Vec2 {
  if (isWalkable(map, placeTile.x, placeTile.y)) return { ...placeTile };
  let best: Vec2 | null = null;
  let bestScore = Infinity;
  for (let y = 0; y < map.height; y++) {
    for (let x = 0; x < map.width; x++) {
      if (!isWalkable(map, x, y)) continue;
      const score = dist2({ x, y }, placeTile);
      if (score < bestScore) {
        bestScore = score;
        best = { x, y };
      }
    }
  }
  return best ?? { ...placeTile };
}

export function nearestWalkable(map: TownMap, pos: Vec2): Vec2 {
  const sx = Math.floor(pos.x);
  const sy = Math.floor(pos.y);
  if (isWalkable(map, sx, sy)) return { x: sx, y: sy };
  let best: Vec2 = { x: sx, y: sy };
  let bestScore = Infinity;
  for (let y = 0; y < map.height; y++) {
    for (let x = 0; x < map.width; x++) {
      if (!isWalkable(map, x, y)) continue;
      const score = dist2({ x: x + 0.5, y: y + 0.5 }, pos);
      if (score < bestScore) {
        bestScore = score;
        best = { x, y };
      }
    }
  }
  return best;
}

export function occupiedTiles(places: readonly { tile: Vec2 }[]): Set<string> {
  const s = new Set<string>();
  for (const p of places) s.add(`${p.tile.x},${p.tile.y}`);
  return s;
}

export function intersections(): Vec2[] {
  const out: Vec2[] = [];
  for (const x of ROAD_AXES) {
    for (const y of ROAD_AXES) out.push({ x, y });
  }
  return out;
}
