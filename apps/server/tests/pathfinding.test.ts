import { buildTownMap, doorTile, nearestWalkable, PLACE_SEEDS } from "@neuralis/shared";
import { describe, expect, it } from "vitest";
import { findPath } from "../src/pathfinding.js";

const map = buildTownMap();

describe("findPath", () => {
  it("returns empty path when start equals goal", () => {
    expect(findPath(map, { x: 3, y: 3 }, { x: 3, y: 3 })).toEqual([]);
  });

  it("paths along roads between two intersections", () => {
    const path = findPath(map, { x: 3, y: 3 }, { x: 15, y: 15 });
    expect(path.length).toBeGreaterThan(0);
    expect(path.at(-1)).toEqual({ x: 15, y: 15 });
    for (const step of path) {
      const t = map.tiles[step.y * map.width + step.x];
      expect(t === "road" || t === "plaza").toBe(true);
    }
  });

  it("refuses a grass tile as a goal", () => {
    expect(findPath(map, { x: 3, y: 3 }, { x: 0, y: 0 })).toEqual([]);
  });

  it("reaches every public building door from the north-west intersection", () => {
    const start = { x: 3, y: 3 };
    for (const seed of PLACE_SEEDS.filter((p) => p.kind !== "house")) {
      const door = doorTile(map, seed.tile);
      const path = findPath(map, start, door);
      const alreadyThere = start.x === door.x && start.y === door.y;
      expect(alreadyThere || path.length > 0).toBe(true);
    }
  });

  it("snaps a house lot to a nearby road", () => {
    const house = PLACE_SEEDS.find((p) => p.id === "house_cedar");
    expect(house).toBeTruthy();
    const snapped = nearestWalkable(map, house!.tile);
    expect(map.tiles[snapped.y * map.width + snapped.x]).toBe("road");
  });
});
