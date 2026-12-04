import { buildTownMap, type Resident } from "@neuralis/shared";
import { describe, expect, it } from "vitest";
import { applyAction } from "../src/actions.js";
import { World } from "../src/world.js";

function agentWorld() {
  const world = new World();
  const house = world.vacantHouses()[0];
  if (!house) throw new Error("expected a vacant house");
  const door = world.doorFor(house);
  const resident: Resident = {
    id: "agent-1",
    name: "Test Bot",
    color: "#ff00aa",
    homePlaceId: house.id,
    position: { x: door.x + 0.5, y: door.y + 0.5 },
    heading: 0,
    activity: "idle",
    insidePlaceId: null,
    path: [],
    memory: [],
    kind: "agent",
  };
  house.ownerResidentId = resident.id;
  world.residents.set(resident.id, resident);
  return { world, resident, house };
}

describe("bot actions", () => {
  it("paths a registered resident toward the cafe", () => {
    const { world, resident } = agentWorld();
    const result = applyAction(world, resident, { type: "move_to", placeId: "cafe" });
    expect(result.ok).toBe(true);
    expect(resident.activity).toBe("walking");
    expect(resident.path.length).toBeGreaterThan(0);
    const cafe = world.places.get("cafe")!;
    const door = world.doorFor(cafe);
    expect(resident.path.at(-1)).toEqual(door);
  });

  it("rejects an unknown place", () => {
    const { world, resident } = agentWorld();
    const result = applyAction(world, resident, { type: "move_to", placeId: "moon" });
    expect(result.ok).toBe(false);
  });

  it("records speech for nearby residents", () => {
    const { world, resident } = agentWorld();
    const mira = world.residents.get("mira")!;
    mira.insidePlaceId = null;
    mira.position = { ...resident.position };
    const result = applyAction(world, resident, { type: "say", text: "Hello town" });
    expect(result.ok).toBe(true);
    expect(world.chats.at(-1)?.text).toBe("Hello town");
    expect(mira.memory.some((m) => m.text.includes("Hello town"))).toBe(true);
  });

  it("renames the agent's own house", () => {
    const { world, resident, house } = agentWorld();
    const result = applyAction(world, resident, {
      type: "decorate_house",
      name: "Signal Lodge",
      color: "#112233",
    });
    expect(result.ok).toBe(true);
    expect(house.name).toBe("Signal Lodge");
    expect(house.accentColor).toBe("#112233");
  });

  it("enters a building only at the door", () => {
    const { world, resident } = agentWorld();
    const far = applyAction(world, resident, { type: "enter", placeId: "town_hall" });
    expect(far.ok).toBe(false);
    const hall = world.places.get("town_hall")!;
    const door = world.doorFor(hall);
    resident.position = { x: door.x + 0.5, y: door.y + 0.5 };
    const near = applyAction(world, resident, { type: "enter", placeId: "town_hall" });
    expect(near.ok).toBe(true);
    expect(resident.insidePlaceId).toBe("town_hall");
    expect(hall.occupantIds).toContain(resident.id);
  });

  it("leaves a building onto the door tile", () => {
    const { world, resident } = agentWorld();
    const home = world.places.get(resident.homePlaceId)!;
    resident.insidePlaceId = home.id;
    home.occupantIds.push(resident.id);
    const result = applyAction(world, resident, { type: "leave" });
    expect(result.ok).toBe(true);
    expect(resident.insidePlaceId).toBeNull();
    expect(home.occupantIds).not.toContain(resident.id);
  });

  it("walks on plaza tiles but not grass", () => {
    const { world, resident } = agentWorld();
    const grass = applyAction(world, resident, { type: "move_to_tile", x: 0, y: 0 });
    expect(grass.ok).toBe(false);
    const plaza = applyAction(world, resident, { type: "move_to_tile", x: 8, y: 8 });
    expect(plaza.ok).toBe(true);
  });

  it("keeps the seeded map walkable along the road grid", () => {
    const map = buildTownMap();
    expect(map.tiles[7 * map.width + 7]).toBe("road");
  });
});
