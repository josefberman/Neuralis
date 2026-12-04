import { clockFromMinutes, type ObserveResponse, type Resident } from "@neuralis/shared";
import type { World } from "./world.js";

export function observe(world: World, resident: Resident): ObserveResponse {
  const { hour, minute } = clockFromMinutes(world.timeOfDay);
  const inside = resident.insidePlaceId ? (world.places.get(resident.insidePlaceId) ?? null) : null;
  const home = world.places.get(resident.homePlaceId);
  if (!home) throw new Error("Resident has no home");
  return {
    you: resident,
    timeOfDay: world.timeOfDay,
    day: world.day,
    hour,
    minute,
    inside,
    home,
    nearbyResidents: world.nearbyResidents(resident),
    nearbyPlaces: world.nearbyPlaces(resident),
    recentChats: world.chats
      .filter((c) => {
        if (c.residentId === resident.id) return true;
        const speaker = world.residents.get(c.residentId);
        if (speaker) return world.canHear(resident, speaker, c.tile);
        return (
          Math.abs(c.tile.x - resident.position.x) + Math.abs(c.tile.y - resident.position.y) <= 3
        );
      })
      .slice(-12),
    reachablePlaces: [...world.places.values()].map((p) => ({
      id: p.id,
      name: p.name,
      kind: p.kind,
    })),
  };
}
