import type { Place, Resident } from "@neuralis/shared";
import { PLACE_SEEDS, tileCenter } from "@neuralis/shared";

export interface DemoSeed {
  id: string;
  name: string;
  color: string;
  homePlaceId: string;
}

export const DEMO_RESIDENTS: readonly DemoSeed[] = [
  { id: "mira", name: "Mira Vale", color: "#b42318", homePlaceId: "house_cedar" },
  { id: "jun", name: "Jun Park", color: "#1d4e89", homePlaceId: "house_maple" },
  { id: "sable", name: "Sable Crowe", color: "#c2410c", homePlaceId: "house_blue" },
  { id: "henrik", name: "Henrik Moss", color: "#57534e", homePlaceId: "house_hill" },
  { id: "willa", name: "Willa Green", color: "#3f6212", homePlaceId: "house_river" },
  { id: "theo", name: "Theo Finch", color: "#ca8a04", homePlaceId: "house_lantern" },
  { id: "ada", name: "Ada Quill", color: "#6d28d9", homePlaceId: "house_forge" },
  { id: "nico", name: "Nico Bell", color: "#0f766e", homePlaceId: "house_south" },
];

export function seedPlaces(): Place[] {
  return PLACE_SEEDS.map((s) => ({
    id: s.id,
    name: s.name,
    kind: s.kind,
    tile: { ...s.tile },
    occupantIds: [],
    ownerResidentId: null,
    description: s.description,
    accentColor: s.accentColor,
  }));
}

export function seedDemoResidents(places: Place[]): Resident[] {
  const residents: Resident[] = [];
  for (const d of DEMO_RESIDENTS) {
    const home = places.find((p) => p.id === d.homePlaceId);
    if (!home) continue;
    home.ownerResidentId = d.id;
    residents.push({
      id: d.id,
      name: d.name,
      color: d.color,
      homePlaceId: d.homePlaceId,
      position: tileCenter(home.tile),
      heading: 0,
      activity: "sleeping",
      insidePlaceId: home.id,
      path: [],
      memory: [{ t: 0, text: `Woke up as a resident of ${home.name}.` }],
      kind: "demo",
    });
    home.occupantIds.push(d.id);
  }
  return residents;
}

export const AGENT_COLORS = [
  "#e11d48",
  "#2563eb",
  "#16a34a",
  "#d97706",
  "#7c3aed",
  "#0891b2",
  "#db2777",
  "#65a30d",
];
