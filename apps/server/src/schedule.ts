import type { Activity, Place, Resident } from "@neuralis/shared";
import { clockFromMinutes } from "@neuralis/shared";

export interface Role {
  id: string;
  workPlaceId: string;
  lunchPlaceId: string;
  eveningPlaceId: string;
  outdoor?: boolean;
}

export const DEMO_ROLES: Record<string, Role> = {
  mira: { id: "mira", workPlaceId: "town_hall", lunchPlaceId: "cafe", eveningPlaceId: "park" },
  jun: { id: "jun", workPlaceId: "library", lunchPlaceId: "cafe", eveningPlaceId: "library" },
  sable: { id: "sable", workPlaceId: "cafe", lunchPlaceId: "cafe", eveningPlaceId: "cafe" },
  henrik: { id: "henrik", workPlaceId: "workshop", lunchPlaceId: "cafe", eveningPlaceId: "workshop" },
  willa: { id: "willa", workPlaceId: "park", lunchPlaceId: "cafe", eveningPlaceId: "park" },
  theo: { id: "theo", workPlaceId: "town_hall", lunchPlaceId: "cafe", eveningPlaceId: "park", outdoor: true },
  ada: { id: "ada", workPlaceId: "library", lunchPlaceId: "cafe", eveningPlaceId: "park" },
  nico: { id: "nico", workPlaceId: "park", lunchPlaceId: "cafe", eveningPlaceId: "cafe" },
};

export interface DesiredState {
  placeId: string;
  activity: Activity;
  enter: boolean;
}

export function desiredState(
  resident: Pick<Resident, "id" | "homePlaceId">,
  timeOfDay: number,
  role: Role | undefined,
): DesiredState {
  const { hour } = clockFromMinutes(timeOfDay);
  const work = role?.workPlaceId ?? resident.homePlaceId;
  const lunch = role?.lunchPlaceId ?? "cafe";
  const evening = role?.eveningPlaceId ?? "park";

  if (hour < 7) {
    return { placeId: resident.homePlaceId, activity: "sleeping", enter: true };
  }
  if (hour < 8) {
    return { placeId: resident.homePlaceId, activity: "idle", enter: true };
  }
  if (hour < 12) {
    return { placeId: work, activity: activityForPlace(work), enter: work !== "park" && !role?.outdoor };
  }
  if (hour < 13) {
    return { placeId: lunch, activity: "eating", enter: !role?.outdoor };
  }
  if (hour < 17) {
    const errand = role?.outdoor ? (hour % 2 === 0 ? "library" : "workshop") : work;
    return { placeId: errand, activity: activityForPlace(errand), enter: errand !== "park" && !role?.outdoor };
  }
  if (hour < 20) {
    return { placeId: evening, activity: evening === "cafe" ? "chatting" : "relaxing", enter: evening !== "park" };
  }
  if (hour < 22) {
    return { placeId: resident.homePlaceId, activity: "idle", enter: true };
  }
  return { placeId: resident.homePlaceId, activity: "sleeping", enter: true };
}

export function activityForPlace(placeId: string): Activity {
  switch (placeId) {
    case "library":
      return "reading";
    case "cafe":
      return "chatting";
    case "workshop":
    case "town_hall":
      return "working";
    case "park":
      return "relaxing";
    default:
      return "idle";
  }
}

export function activityForKind(kind: Place["kind"]): Activity {
  switch (kind) {
    case "library":
      return "reading";
    case "cafe":
      return "eating";
    case "workshop":
    case "town_hall":
      return "working";
    case "park":
      return "relaxing";
    case "house":
      return "idle";
    default:
      return "idle";
  }
}
