import * as THREE from "three";
import { TILE_SIZE, type Place } from "@neuralis/shared";
import { P, lamb } from "./palette.js";
import type { Atlas } from "./textures.js";

const windowNight = lamb(P.window, { emissive: 0xffc14a, emissiveIntensity: 0 });
const trim = lamb(P.purple);

export function buildPlace(place: Place, _atlas: Atlas): THREE.Group {
  const g = new THREE.Group();
  g.position.set((place.tile.x + 0.5) * TILE_SIZE, 0, (place.tile.y + 0.5) * TILE_SIZE);
  g.userData = { type: "place", id: place.id };
  switch (place.kind) {
    case "house": {
      const h = house(place);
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
  windowNight.emissiveIntensity = night ? 1.6 : 0;
}

function pastelWall(hex: string): THREE.Color {
  const c = new THREE.Color(hex);
  c.lerp(new THREE.Color(P.tan), 0.62);
  c.offsetHSL(0, -0.08, 0.14);
  return c;
}

function house(place: Place): THREE.Group {
  const g = new THREE.Group();
  const seed = hash(place.tile.x * 17 + place.tile.y * 9);
  const wall = lamb(pastelWall(place.accentColor).getHex());
  g.userData.bodyMat = wall;
  const roofCol = seed > 0.45 ? P.coral : P.teal;
  const roof = lamb(roofCol);
  const wide = 2.4 + seed * 0.4;
  const deep = 2.15 + hash(place.id.length) * 0.25;
  const bodyH = 1.55 + seed * 0.25;

  const plinth = mesh(new THREE.BoxGeometry(wide + 0.22, 0.22, deep + 0.22), lamb(P.cream));
  plinth.position.y = 0.11;
  const body = mesh(new THREE.BoxGeometry(wide, bodyH, deep), wall);
  body.position.y = 0.22 + bodyH / 2;
  const roofMesh = mesh(new THREE.ConeGeometry(wide * 0.82, 1.85, 4), roof);
  roofMesh.rotation.y = Math.PI / 4;
  roofMesh.position.y = 0.22 + bodyH + 0.85;
  const eave = mesh(new THREE.BoxGeometry(wide + 0.4, 0.08, deep + 0.4), roof);
  eave.position.y = 0.22 + bodyH + 0.02;

  const chimney = mesh(new THREE.BoxGeometry(0.34, 0.95, 0.34), lamb(P.peach));
  chimney.position.set(wide * 0.28, 0.22 + bodyH + 1.15, -deep * 0.15);
  const cap = mesh(new THREE.BoxGeometry(0.42, 0.1, 0.42), lamb(P.coralDeep));
  cap.position.copy(chimney.position);
  cap.position.y += 0.5;

  const stoop = mesh(new THREE.BoxGeometry(0.9, 0.16, 0.42), lamb(P.cream));
  stoop.position.set(0, 0.1, deep / 2 + 0.16);
  const door = mesh(new THREE.BoxGeometry(0.42, 0.85, 0.08), lamb(P.navy));
  door.position.set(0, 0.58, deep / 2 + 0.04);
  const arch = mesh(new THREE.CylinderGeometry(0.22, 0.22, 0.08, 10, 1, false, 0, Math.PI), lamb(P.navy));
  arch.rotation.z = Math.PI / 2;
  arch.rotation.y = Math.PI / 2;
  arch.position.set(0, 1.02, deep / 2 + 0.04);

  g.add(plinth, body, roofMesh, eave, chimney, cap, stoop, door, arch);
  g.add(archWindow(-wide * 0.28, 1.05, deep / 2 + 0.02));
  g.add(archWindow(wide * 0.28, 1.05, deep / 2 + 0.02));
  g.add(archWindow(-wide * 0.2, 1.05, -deep / 2 - 0.02, true));

  const box = mesh(new THREE.BoxGeometry(0.55, 0.22, 0.28), lamb(P.cream));
  box.position.set(wide * 0.32, 0.28, deep / 2 + 0.2);
  const flower = mesh(new THREE.BoxGeometry(0.18, 0.18, 0.18), lamb(P.flower));
  flower.position.set(wide * 0.32, 0.48, deep / 2 + 0.2);
  g.add(box, flower);
  return g;
}

function townHall(): THREE.Group {
  const g = new THREE.Group();
  const wall = lamb(P.tan);
  const roof = lamb(P.coral);
  const base = mesh(new THREE.BoxGeometry(3.8, 2.1, 3.2), wall);
  base.position.y = 1.15;
  const plinth = mesh(new THREE.BoxGeometry(4.1, 0.28, 3.45), lamb(P.cream));
  plinth.position.y = 0.14;
  const roofSlab = mesh(new THREE.BoxGeometry(4.05, 0.16, 3.4), roof);
  roofSlab.position.y = 2.28;
  const tower = mesh(new THREE.BoxGeometry(1.45, 2.4, 1.45), lamb(P.peach));
  tower.position.y = 3.35;
  const towerRoof = mesh(new THREE.ConeGeometry(1.2, 1.35, 4), lamb(P.teal));
  towerRoof.rotation.y = Math.PI / 4;
  towerRoof.position.y = 5.2;
  for (const [x, z] of [
    [-0.55, -0.55],
    [0.55, -0.55],
    [-0.55, 0.55],
    [0.55, 0.55],
  ] as const) {
    const merlon = mesh(new THREE.BoxGeometry(0.28, 0.32, 0.28), lamb(P.peach));
    merlon.position.set(x, 4.58, z);
    g.add(merlon);
  }
  const steps = mesh(new THREE.BoxGeometry(2.2, 0.2, 0.85), lamb(P.cream));
  steps.position.set(0, 0.12, 1.95);
  const door = mesh(new THREE.BoxGeometry(0.7, 1.2, 0.1), lamb(P.navy));
  door.position.set(0, 0.9, 1.65);
  const arch = mesh(new THREE.CylinderGeometry(0.36, 0.36, 0.1, 12, 1, false, 0, Math.PI), lamb(P.navy));
  arch.rotation.z = Math.PI / 2;
  arch.rotation.y = Math.PI / 2;
  arch.position.set(0, 1.5, 1.65);
  const banner = mesh(new THREE.BoxGeometry(0.55, 1.1, 0.04), lamb(P.banner));
  banner.position.set(1.55, 1.8, 1.64);
  const pole = mesh(new THREE.BoxGeometry(0.06, 1.4, 0.06), lamb(P.wood));
  pole.position.set(1.55, 1.7, 1.62);
  g.add(base, plinth, roofSlab, tower, towerRoof, steps, door, arch, banner, pole);
  g.add(archWindow(-1.15, 1.35, 1.64, false, 0.38, 0.55));
  g.add(archWindow(1.15, 1.35, 1.64, false, 0.38, 0.55));
  g.add(archWindow(-1.2, 1.35, -1.64, true, 0.38, 0.55));
  g.add(archWindow(1.2, 1.35, -1.64, true, 0.38, 0.55));
  return g;
}

function library(): THREE.Group {
  const g = new THREE.Group();
  const body = mesh(new THREE.BoxGeometry(3.3, 2.35, 2.6), lamb(P.peach));
  body.position.y = 1.28;
  const base = mesh(new THREE.BoxGeometry(3.5, 0.28, 2.8), lamb(P.cream));
  base.position.y = 0.14;
  const roof = mesh(new THREE.ConeGeometry(2.35, 1.7, 4), lamb(P.teal));
  roof.rotation.y = Math.PI / 4;
  roof.position.y = 3.2;
  const door = mesh(new THREE.BoxGeometry(0.58, 1.15, 0.08), lamb(P.navy));
  door.position.set(0, 0.82, 1.34);
  const sign = mesh(new THREE.BoxGeometry(1.35, 0.32, 0.08), lamb(P.coral));
  sign.position.set(0, 2.15, 1.36);
  const steps = mesh(new THREE.BoxGeometry(1.5, 0.16, 0.5), lamb(P.cream));
  steps.position.set(0, 0.1, 1.6);
  g.add(body, base, roof, door, sign, steps);
  g.add(archWindow(-1.05, 1.25, 1.34, false, 0.36, 0.7));
  g.add(archWindow(1.05, 1.25, 1.34, false, 0.36, 0.7));
  g.add(archWindow(-1.05, 1.25, -1.34, true, 0.36, 0.7));
  g.add(archWindow(1.05, 1.25, -1.34, true, 0.36, 0.7));
  return g;
}

function cafe(): THREE.Group {
  const g = new THREE.Group();
  const body = mesh(new THREE.BoxGeometry(2.85, 1.7, 2.4), lamb(P.tan));
  body.position.y = 0.98;
  const base = mesh(new THREE.BoxGeometry(3.0, 0.18, 2.55), lamb(P.cream));
  base.position.y = 0.09;
  const roof = mesh(new THREE.ConeGeometry(2.05, 1.35, 4), lamb(P.coral));
  roof.rotation.y = Math.PI / 4;
  roof.position.y = 2.45;
  const awning = mesh(new THREE.BoxGeometry(2.5, 0.08, 1.05), lamb(P.coralDeep));
  awning.position.set(0, 1.48, 1.5);
  awning.rotation.x = -0.32;
  const stripe = mesh(new THREE.BoxGeometry(2.5, 0.03, 1.05), lamb(P.cream));
  stripe.position.set(0, 1.52, 1.5);
  stripe.rotation.x = -0.32;
  const door = mesh(new THREE.BoxGeometry(0.48, 0.95, 0.08), lamb(P.navy));
  door.position.set(-0.7, 0.64, 1.24);
  const sign = mesh(new THREE.BoxGeometry(1.2, 0.32, 0.08), lamb(P.teal));
  sign.position.set(0, 1.95, 1.05);
  g.add(body, base, roof, awning, stripe, door, sign);
  g.add(archWindow(0.55, 1.05, 1.24, false, 0.62, 0.55));
  const table = mesh(new THREE.CylinderGeometry(0.34, 0.34, 0.08, 10), lamb(P.wood));
  table.position.set(-1.7, 0.52, 1.5);
  const leg = mesh(new THREE.CylinderGeometry(0.05, 0.06, 0.48, 8), lamb(P.wood));
  leg.position.set(-1.7, 0.26, 1.5);
  const chair = mesh(new THREE.BoxGeometry(0.3, 0.08, 0.3), lamb(P.teal));
  chair.position.set(-2.08, 0.38, 1.5);
  const planter = mesh(new THREE.BoxGeometry(0.42, 0.28, 0.42), lamb(P.cream));
  planter.position.set(1.65, 0.18, 1.45);
  const bloom = mesh(new THREE.BoxGeometry(0.28, 0.22, 0.28), lamb(P.flower));
  bloom.position.set(1.65, 0.42, 1.45);
  g.add(table, leg, chair, planter, bloom);
  return g;
}

function workshop(): THREE.Group {
  const g = new THREE.Group();
  const body = mesh(new THREE.BoxGeometry(3.35, 1.95, 2.7), lamb(P.peach));
  body.position.y = 1.08;
  const roof = mesh(new THREE.ConeGeometry(2.45, 1.45, 4), lamb(P.tealDeep));
  roof.rotation.y = Math.PI / 4;
  roof.position.y = 2.7;
  const door = mesh(new THREE.BoxGeometry(1.2, 1.25, 0.08), lamb(P.wood));
  door.position.set(0, 0.75, 1.39);
  const stripe = mesh(new THREE.BoxGeometry(1.2, 0.12, 0.05), lamb(P.coral));
  stripe.position.set(0, 1.32, 1.44);
  const stack = mesh(new THREE.BoxGeometry(0.28, 1.2, 0.28), lamb(P.tan));
  stack.position.set(1.1, 2.85, -0.45);
  const pallet = mesh(new THREE.BoxGeometry(0.85, 0.12, 0.65), lamb(P.wood));
  pallet.position.set(1.8, 0.1, 1.15);
  g.add(body, roof, door, stripe, stack, pallet);
  return g;
}

function parkExtras(): THREE.Group {
  const g = new THREE.Group();
  const wood = lamb(P.wood);
  for (const [x, z, rot] of [
    [-2.5, 0.3, 0],
    [2.5, -0.2, 0],
    [0.15, -2.5, Math.PI / 2],
  ] as const) {
    const seat = mesh(new THREE.BoxGeometry(1.45, 0.12, 0.4), wood);
    seat.position.set(x, 0.4, z);
    seat.rotation.y = rot;
    const back = mesh(new THREE.BoxGeometry(1.45, 0.38, 0.08), wood);
    back.position.set(x, 0.64, z + (rot ? 0 : -0.16));
    back.rotation.y = rot;
    g.add(seat, back);
  }
  const bed = mesh(new THREE.BoxGeometry(1.1, 0.22, 0.7), lamb(P.cream));
  bed.position.set(-2.1, 0.14, 2.1);
  const red = mesh(new THREE.BoxGeometry(0.7, 0.2, 0.4), lamb(P.flower));
  red.position.set(-2.1, 0.32, 2.1);
  g.add(bed, red);
  return g;
}

function archWindow(x: number, y: number, z: number, flip = false, w = 0.4, h = 0.48): THREE.Group {
  const g = new THREE.Group();
  const zOff = flip ? -0.03 : 0.03;
  const frame = mesh(new THREE.BoxGeometry(w + 0.1, h + 0.1, 0.06), trim);
  frame.position.set(x, y, z + zOff);
  const pane = new THREE.Mesh(new THREE.BoxGeometry(w, h, 0.04), windowNight);
  pane.position.set(x, y, z + zOff * 1.5);
  const cap = mesh(new THREE.CylinderGeometry(w / 2 + 0.04, w / 2 + 0.04, 0.06, 10, 1, false, 0, Math.PI), trim);
  cap.rotation.z = Math.PI / 2;
  cap.rotation.y = flip ? -Math.PI / 2 : Math.PI / 2;
  cap.position.set(x, y + h / 2 + 0.02, z + zOff);
  g.add(frame, pane, cap);
  return g;
}

function mesh(geo: THREE.BufferGeometry, material: THREE.Material): THREE.Mesh {
  const m = new THREE.Mesh(geo, material);
  m.castShadow = true;
  m.receiveShadow = true;
  return m;
}

function tagMeshes(root: THREE.Object3D, id: string): void {
  const bodyMat = root.userData.bodyMat;
  root.traverse((obj) => {
    if ((obj as THREE.Mesh).isMesh) {
      obj.userData = { type: "place", id };
    }
  });
  root.userData.bodyMat = bodyMat;
}

function hash(n: number): number {
  const s = Math.sin(n * 12.9898) * 43758.5453;
  return s - Math.floor(s);
}

export function houseBodyMaterial(root: THREE.Object3D): THREE.MeshLambertMaterial | null {
  return (root.userData.bodyMat as THREE.MeshLambertMaterial | undefined) ?? null;
}
