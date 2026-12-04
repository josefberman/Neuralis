import * as THREE from "three";
import { TILE_SIZE, terrainAt, type Place, type TownMap } from "@neuralis/shared";
import {
  archWindow,
  bannerAt,
  chimney,
  dormer,
  flowerBox,
  hash,
  merlons,
  mesh,
  pitchedRoof,
  plinth,
  pot,
  quoins,
  roofColor,
  setKitWindows,
  timber,
  woodDoor,
} from "./kit.js";
import { P, lamb } from "./palette.js";

export function buildPlace(place: Place, _atlas: unknown, map: TownMap): THREE.Group {
  const g = new THREE.Group();
  g.position.set((place.tile.x + 0.5) * TILE_SIZE, 0, (place.tile.y + 0.5) * TILE_SIZE);
  g.rotation.y = faceRoad(map, place.tile.x, place.tile.y);
  g.userData = { type: "place", id: place.id };
  switch (place.kind) {
    case "house": {
      const h = villageHouse(hash(place.tile.x * 17 + place.tile.y * 9), pastelWall(place.accentColor).getHex(), 2 + (hash(place.id.length) > 0.45 ? 1 : 0));
      g.add(h);
      g.userData.bodyMat = h.userData.bodyMat;
      break;
    }
    case "town_hall":
      g.add(townHall());
      break;
    case "library":
      g.add(library());
      break;
    case "cafe":
      g.add(cafe());
      break;
    case "workshop":
      g.add(workshop());
      break;
    case "park":
      g.add(parkExtras());
      break;
  }
  tagMeshes(g, place.id);
  return g;
}

export function setWindows(night: boolean): void {
  setKitWindows(night);
}

export function pastelWall(hex: string): THREE.Color {
  const c = new THREE.Color(hex);
  c.lerp(new THREE.Color(P.tan), 0.55);
  c.offsetHSL(0, -0.06, 0.1);
  return c;
}

export function villageHouse(seed: number, wallHex: number, storeys: number): THREE.Group {
  const g = new THREE.Group();
  const wall = lamb(wallHex);
  g.userData.bodyMat = wall;
  const roofMat = lamb(roofColor(seed));
  const wide = 3.82 + seed * 0.12;
  const deep = 3.42 + hash(seed * 9) * 0.18;
  const floorH = 1.52;
  const bodyH = floorH * storeys;
  g.add(plinth(wide, deep));
  const body = mesh(new THREE.BoxGeometry(wide, bodyH, deep), wall);
  body.position.y = 0.3 + bodyH / 2;
  g.add(body);
  g.add(quoins(wide, deep, bodyH, 0.3, lamb(P.peach)));
  for (let s = 1; s < storeys; s++) g.add(timber(wide, 0.3 + s * floorH, deep));
  const roofY = 0.3 + bodyH;
  g.add(pitchedRoof(wide, deep, 1.95, roofY, roofMat));
  if (seed > 0.34) g.add(dormer(wide * 0.18, roofY + 0.42, deep * 0.18, wall, roofMat));
  g.add(chimney(wide * 0.34, roofY + 1.55, -deep * 0.14));
  const faceZ = deep / 2 + 0.05;
  g.add(woodDoor(0, 0.92, faceZ + 0.02));
  const steps = mesh(new THREE.BoxGeometry(1.2, 0.2, 0.5), lamb(P.cream));
  steps.position.set(0, 0.12, faceZ + 0.22);
  g.add(steps);
  for (let s = 0; s < storeys; s++) {
    const wy = 1.02 + s * floorH;
    g.add(archWindow(-wide * 0.3, wy, faceZ));
    g.add(archWindow(wide * 0.3, wy, faceZ));
    if (storeys > 2 || s === 0) {
      g.add(archWindow(-wide * 0.24, wy, -deep / 2 - 0.02, true));
      g.add(archWindow(wide * 0.24, wy, -deep / 2 - 0.02, true));
    }
  }
  g.add(flowerBox(wide * 0.4, 0.3, faceZ + 0.2));
  g.add(pot(-wide * 0.42, 0.2, faceZ + 0.28, seed));
  if (seed > 0.28) g.add(bannerAt(-wide * 0.46, 1.75, faceZ + 0.03, seed > 0.6 ? P.teal : P.banner));
  return g;
}

function townHall(): THREE.Group {
  const g = new THREE.Group();
  const wall = lamb(P.tan);
  const roof = lamb(P.coral);
  const w = 4.55;
  const d = 3.85;
  g.add(plinth(w, d));
  const base = mesh(new THREE.BoxGeometry(w, 3.55, d), wall);
  base.position.y = 1.92;
  g.add(base);
  g.add(quoins(w, d, 3.55, 0.3));
  g.add(timber(w, 1.75, d));
  g.add(timber(w, 3.25, d));
  g.add(pitchedRoof(w, d, 1.7, 3.7, roof));
  const wing = mesh(new THREE.BoxGeometry(1.7, 2.6, 2.2), lamb(P.peach));
  wing.position.set(-2.6, 1.5, 0.2);
  g.add(wing);
  const wingRoof = pitchedRoof(1.85, 2.35, 1.1, 2.8, lamb(P.teal));
  wingRoof.position.set(-2.6, 0, 0.2);
  g.add(wingRoof);
  const tower = mesh(new THREE.BoxGeometry(1.85, 4.1, 1.85), lamb(P.peach));
  tower.position.set(0, 5.35, 0);
  g.add(tower);
  const band = mesh(new THREE.BoxGeometry(2.05, 0.16, 2.05), lamb(P.cream));
  band.position.set(0, 6.9, 0);
  g.add(band);
  g.add(merlons(7.35, 0.85, lamb(P.peach), 0.42));
  g.add(pitchedRoof(2.05, 2.05, 1.2, 7.55, lamb(P.teal)));
  g.add(woodDoor(0, 1.05, d / 2 + 0.05, 0.78, 1.5));
  const steps = mesh(new THREE.BoxGeometry(2.6, 0.24, 1.0), lamb(P.cream));
  steps.position.set(0, 0.14, d / 2 + 0.45);
  g.add(steps);
  g.add(bannerAt(1.85, 2.4, d / 2 + 0.05, P.banner));
  g.add(bannerAt(-1.85, 2.4, d / 2 + 0.05, P.teal));
  for (const x of [-1.4, 1.4]) {
    g.add(archWindow(x, 1.4, d / 2 + 0.04, false, 0.46, 0.75));
    g.add(archWindow(x, 2.85, d / 2 + 0.04, false, 0.46, 0.7));
  }
  g.add(archWindow(0, 2.85, d / 2 + 0.04, false, 0.5, 0.7));
  return g;
}

function library(): THREE.Group {
  const g = new THREE.Group();
  const wall = lamb(P.peach);
  const w = 4.15;
  const d = 3.55;
  g.add(plinth(w, d));
  const body = mesh(new THREE.BoxGeometry(w, 3.7, d), wall);
  body.position.y = 2.0;
  g.add(body);
  g.add(quoins(w, d, 3.7, 0.3));
  g.add(timber(w, 1.95, d));
  g.add(pitchedRoof(w, d, 1.85, 3.85, lamb(P.teal)));
  g.add(woodDoor(0, 1.0, d / 2 + 0.05, 0.66, 1.32));
  const sign = mesh(new THREE.BoxGeometry(1.7, 0.42, 0.1), lamb(P.coral));
  sign.position.set(0, 2.7, d / 2 + 0.08);
  g.add(sign);
  g.add(archWindow(-1.25, 1.35, d / 2 + 0.04, false, 0.42, 0.9));
  g.add(archWindow(1.25, 1.35, d / 2 + 0.04, false, 0.42, 0.9));
  g.add(archWindow(-1.25, 2.7, d / 2 + 0.04, false, 0.42, 0.58));
  g.add(archWindow(1.25, 2.7, d / 2 + 0.04, false, 0.42, 0.58));
  g.add(chimney(w * 0.32, 5.1, -0.25));
  g.add(bannerAt(-1.85, 2.15, d / 2 + 0.05, P.teal));
  g.add(dormer(0.8, 4.35, 0.2, wall, lamb(P.teal)));
  return g;
}

function cafe(): THREE.Group {
  const g = new THREE.Group();
  const wall = lamb(P.tan);
  const w = 3.85;
  const d = 3.35;
  g.add(plinth(w, d));
  const body = mesh(new THREE.BoxGeometry(w, 2.85, d), wall);
  body.position.y = 1.58;
  g.add(body);
  g.add(quoins(w, d, 2.85, 0.3));
  g.add(timber(w, 1.65, d));
  g.add(pitchedRoof(w, d, 1.75, 3.0, lamb(P.coral)));
  const awning = mesh(new THREE.BoxGeometry(3.35, 0.12, 1.25), lamb(P.coralDeep));
  awning.position.set(0, 1.95, d / 2 + 0.5);
  awning.rotation.x = -0.28;
  const stripe = mesh(new THREE.BoxGeometry(3.35, 0.05, 1.25), lamb(P.cream));
  stripe.position.copy(awning.position);
  stripe.position.y += 0.06;
  stripe.rotation.x = -0.28;
  g.add(awning, stripe);
  g.add(woodDoor(-0.75, 0.9, d / 2 + 0.05));
  g.add(archWindow(0.7, 1.3, d / 2 + 0.04, false, 0.72, 0.7));
  g.add(archWindow(-0.75, 2.3, d / 2 + 0.04, false, 0.42, 0.48));
  g.add(archWindow(0.7, 2.3, d / 2 + 0.04, false, 0.42, 0.48));
  const table = mesh(new THREE.CylinderGeometry(0.38, 0.38, 0.08, 10), lamb(P.wood));
  table.position.set(-1.9, 0.54, d / 2 + 0.58);
  g.add(table);
  g.add(flowerBox(1.45, 0.28, d / 2 + 0.24));
  g.add(pot(-1.55, 0.18, d / 2 + 0.55, 0.2));
  g.add(dormer(0.4, 3.45, 0.15, wall, lamb(P.coral)));
  return g;
}

function workshop(): THREE.Group {
  const g = new THREE.Group();
  const wall = lamb(P.peach);
  const w = 4.1;
  const d = 3.45;
  g.add(plinth(w, d));
  const body = mesh(new THREE.BoxGeometry(w, 3.1, d), wall);
  body.position.y = 1.7;
  g.add(body);
  g.add(quoins(w, d, 3.1, 0.3));
  g.add(timber(w, 1.7, d));
  g.add(pitchedRoof(w, d, 1.55, 3.25, lamb(P.tealDeep)));
  const door = mesh(new THREE.BoxGeometry(1.45, 1.55, 0.1), lamb(P.wood));
  door.position.set(0, 0.95, d / 2 + 0.05);
  g.add(door);
  const stripe = mesh(new THREE.BoxGeometry(1.45, 0.14, 0.06), lamb(P.coral));
  stripe.position.set(0, 1.65, d / 2 + 0.1);
  g.add(stripe);
  g.add(archWindow(-1.35, 2.35, d / 2 + 0.04, false, 0.4, 0.5));
  g.add(archWindow(1.35, 2.35, d / 2 + 0.04, false, 0.4, 0.5));
  g.add(chimney(1.3, 4.45, -0.4));
  g.add(bannerAt(-1.9, 2.0, d / 2 + 0.05, P.coral));
  return g;
}

function parkExtras(): THREE.Group {
  const g = new THREE.Group();
  const wood = lamb(P.wood);
  for (const [x, z, rot] of [
    [-2.9, 0.5, 0],
    [2.9, -0.15, 0],
    [0.25, -2.9, Math.PI / 2],
  ] as const) {
    const seat = mesh(new THREE.BoxGeometry(1.65, 0.14, 0.45), wood);
    seat.position.set(x, 0.44, z);
    seat.rotation.y = rot;
    const back = mesh(new THREE.BoxGeometry(1.65, 0.44, 0.09), wood);
    back.position.set(x, 0.7, z + (rot ? 0 : -0.18));
    back.rotation.y = rot;
    g.add(seat, back);
  }
  g.add(flowerBox(-2.3, 0.16, 2.35));
  g.add(flowerBox(2.15, 0.16, 2.05));
  g.add(pot(-1.4, 0.14, 2.4, 0.3));
  g.add(pot(1.2, 0.14, 2.2, 0.8));
  return g;
}

export function faceRoad(map: TownMap, tx: number, ty: number): number {
  const paved = (x: number, y: number) => {
    const t = terrainAt(map, x, y);
    return t === "road" || t === "plaza";
  };
  if (paved(tx, ty + 1)) return 0;
  if (paved(tx, ty - 1)) return Math.PI;
  if (paved(tx + 1, ty)) return -Math.PI / 2;
  if (paved(tx - 1, ty)) return Math.PI / 2;
  return 0;
}

function tagMeshes(root: THREE.Object3D, id: string): void {
  const bodyMat = root.userData.bodyMat;
  root.traverse((obj) => {
    if ((obj as THREE.Mesh).isMesh) obj.userData = { type: "place", id };
  });
  root.userData.bodyMat = bodyMat;
}

export function houseBodyMaterial(root: THREE.Object3D): THREE.MeshLambertMaterial | null {
  return (root.userData.bodyMat as THREE.MeshLambertMaterial | undefined) ?? null;
}
