import type { Resident } from "@neuralis/shared";
import type { World } from "./world.js";
import { activityForPlace } from "./schedule.js";

const LINES: Record<string, string[]> = {
  town_hall: [
    "The notice board needs a new tack.",
    "Council can wait until after lunch.",
    "Neuralis is quiet this hour.",
  ],
  library: [
    "This chapter keeps folding back on itself.",
    "Shhh — the stacks are listening.",
    "I should reshelve the garden books.",
  ],
  cafe: [
    "One more pour and the morning is honest.",
    "The foam's holding. That's rare.",
    "Sit, the kettle's on.",
  ],
  workshop: [
    "The joint is true enough.",
    "Hand me that smaller bit.",
    "Metal remembers every strike.",
  ],
  park: [
    "Fountain's loud today. I like it.",
    "Pines keep their own time.",
    "A good square for doing nothing.",
  ],
  house: ["Home is the right size.", "The window faces the road. That's enough."],
};

export function stepDemoAi(world: World, resident: Resident): void {
  if (resident.kind !== "demo") return;
  if (resident.path.length > 0) return;

  const desired = world.demoDesired(resident);

  const place = world.places.get(desired.placeId);
  if (!place) return;
  const door = world.doorFor(place);
  const nearDoor =
    Math.hypot(resident.position.x - (door.x + 0.5), resident.position.y - (door.y + 0.5)) < 1.6;
  const arrived = resident.insidePlaceId === desired.placeId || (!desired.enter && nearDoor);

  if (arrived) {
    if (resident.activity !== desired.activity) resident.activity = desired.activity;
    maybeTalk(world, resident, desired.placeId);
    return;
  }

  if (resident.insidePlaceId && resident.insidePlaceId !== desired.placeId) {
    world.leavePlace(resident);
    return;
  }

  if (nearDoor && desired.enter) {
    if (world.enterPlace(resident, place)) {
      resident.activity = desired.activity;
    }
    return;
  }

  const path = world.pathToPlace(resident.position, place);
  if (path.length === 0) {
    resident.activity = activityForPlace(desired.placeId);
    return;
  }
  world.beginWalk(resident, path);
  world.remember(resident, `Heading to ${place.name}.`);
}

function maybeTalk(world: World, resident: Resident, placeId: string): void {
  if (resident.activity === "sleeping") return;
  const cadence = 220 + (hash(resident.id) % 80);
  if (world.tick % cadence !== 0) return;
  if (world.tick < 30) return;
  const place = world.places.get(placeId);
  const kind = place?.kind === "house" ? "house" : placeId;
  const pool = LINES[kind] ?? LINES.park ?? ["Hm."];
  const line = pool[Math.abs(hash(resident.id + String(world.day) + String(world.hour()))) % pool.length];
  if (line) world.say(resident, line);
}

function hash(s: string): number {
  let h = 0;
  for (let i = 0; i < s.length; i++) h = (h * 31 + s.charCodeAt(i)) | 0;
  return Math.abs(h);
}
