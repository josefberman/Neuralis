import {
  ACTIVITIES,
  NAME_MAX_LEN,
  SAY_MAX_LEN,
  isWalkable,
  type BotAction,
  type Resident,
} from "@neuralis/shared";
import { activityForKind } from "./schedule.js";
import type { World } from "./world.js";

export interface ActionResult {
  ok: true;
  message: string;
}

export interface ActionFail {
  ok: false;
  error: string;
}

export function applyAction(world: World, resident: Resident, action: BotAction): ActionResult | ActionFail {
  switch (action.type) {
    case "move_to":
      return moveToPlace(world, resident, action.placeId);
    case "move_to_tile":
      return moveToTile(world, resident, action.x, action.y);
    case "enter":
      return enter(world, resident, action.placeId);
    case "leave":
      return leave(world, resident);
    case "say":
      return say(world, resident, action.text);
    case "set_activity":
      return setActivity(resident, action.activity);
    case "decorate_house":
      return decorate(world, resident, action.name, action.color);
    default:
      return { ok: false, error: "Unknown action" };
  }
}

function moveToPlace(world: World, resident: Resident, placeId: string): ActionResult | ActionFail {
  const place = world.places.get(placeId);
  if (!place) return { ok: false, error: `Unknown place: ${placeId}` };
  if (resident.insidePlaceId) world.leavePlace(resident);
  const path = world.pathToPlace(resident.position, place);
  const door = world.doorFor(place);
  const atDoor =
    Math.hypot(resident.position.x - (door.x + 0.5), resident.position.y - (door.y + 0.5)) < 1.2;
  if (path.length === 0 && !atDoor) {
    return { ok: false, error: `No road path to ${place.name}` };
  }
  world.beginWalk(resident, path);
  world.remember(resident, `Decided to go to ${place.name}.`);
  return { ok: true, message: `Walking to ${place.name}` };
}

function moveToTile(world: World, resident: Resident, x: number, y: number): ActionResult | ActionFail {
  const tx = Math.floor(x);
  const ty = Math.floor(y);
  if (!isWalkable(world.map, tx, ty)) {
    return { ok: false, error: "Tile is not a road or plaza" };
  }
  if (resident.insidePlaceId) world.leavePlace(resident);
  const path = world.pathToTile(resident.position, { x: tx, y: ty });
  world.beginWalk(resident, path);
  world.remember(resident, `Walking to tile ${tx},${ty}.`);
  return { ok: true, message: `Walking to ${tx},${ty}` };
}

function enter(world: World, resident: Resident, placeId?: string): ActionResult | ActionFail {
  const place = placeId
    ? world.places.get(placeId)
    : nearestPlaceAtDoor(world, resident);
  if (!place) return { ok: false, error: "No building to enter" };
  if (!world.enterPlace(resident, place)) {
    return { ok: false, error: `Too far from the door of ${place.name}` };
  }
  resident.activity = activityForKind(place.kind);
  return { ok: true, message: `Entered ${place.name}` };
}

function leave(world: World, resident: Resident): ActionResult | ActionFail {
  if (!resident.insidePlaceId) return { ok: false, error: "Already outside" };
  world.leavePlace(resident);
  resident.activity = "idle";
  return { ok: true, message: "Left the building" };
}

function say(world: World, resident: Resident, text: string): ActionResult | ActionFail {
  const trimmed = text.trim();
  if (!trimmed) return { ok: false, error: "Empty speech" };
  if (trimmed.length > SAY_MAX_LEN) return { ok: false, error: `Speech exceeds ${SAY_MAX_LEN} characters` };
  world.say(resident, trimmed);
  if (resident.activity !== "walking") resident.activity = "chatting";
  return { ok: true, message: "Said it" };
}

function setActivity(resident: Resident, activity: string): ActionResult | ActionFail {
  if (!ACTIVITIES.includes(activity as (typeof ACTIVITIES)[number])) {
    return { ok: false, error: `Unknown activity: ${activity}` };
  }
  if (activity === "walking") {
    return { ok: false, error: "Use move_to to walk" };
  }
  resident.activity = activity as Resident["activity"];
  return { ok: true, message: `Activity set to ${activity}` };
}

function decorate(
  world: World,
  resident: Resident,
  name?: string,
  color?: string,
): ActionResult | ActionFail {
  const home = world.places.get(resident.homePlaceId);
  if (!home) return { ok: false, error: "No home assigned" };
  if (home.ownerResidentId !== resident.id) {
    return { ok: false, error: "You do not own this house" };
  }
  if (name !== undefined) {
    const n = name.trim();
    if (!n) return { ok: false, error: "Name cannot be empty" };
    if (n.length > NAME_MAX_LEN) return { ok: false, error: `Name exceeds ${NAME_MAX_LEN} characters` };
    home.name = n;
  }
  if (color !== undefined) {
    if (!/^#[0-9a-fA-F]{6}$/.test(color)) {
      return { ok: false, error: "Color must be a #RRGGBB hex" };
    }
    home.accentColor = color;
  }
  world.remember(resident, `Touched up ${home.name}.`);
  return { ok: true, message: `House is now ${home.name}` };
}

function nearestPlaceAtDoor(world: World, resident: Resident): ReturnType<World["places"]["get"]> {
  let best: ReturnType<World["places"]["get"]> = undefined;
  let bestD = Infinity;
  for (const place of world.places.values()) {
    const door = world.doorFor(place);
    const d = Math.hypot(resident.position.x - (door.x + 0.5), resident.position.y - (door.y + 0.5));
    if (d < 1.4 && d < bestD) {
      bestD = d;
      best = place;
    }
  }
  return best;
}
