import * as THREE from "three";
import { TILE_SIZE, type Place } from "@neuralis/shared";
import { type Atlas, std } from "./textures.js";

const windowNight = new THREE.MeshStandardMaterial({
  color: 0x1a2230,
  emissive: 0xffc14a,
  emissiveIntensity: 0,
  roughness: 0.35,
});

const frameMat = new THREE.MeshStandardMaterial({ color: 0x2a2420, roughness: 0.7 });

export function buildPlace(place: Place, atlas: Atlas): THREE.Group {
  const g = new THREE.Group();
  g.position.set((place.tile.x + 0.5) * TILE_SIZE, 0, (place.tile.y + 0.5) * TILE_SIZE);
  g.userData = { type: "place", id: place.id };
  switch (place.kind) {
    case "house": {
      const h = house(place, atlas);
      g.add(h);
      g.userData.bodyMat = h.userData.bodyMat;
      break;
    }
    case "town_hall":
      g.add(townHall(atlas));
      break;
    case "library":
      g.add(library(atlas));
      break;
    case "cafe":
      g.add(cafe(atlas));
      break;
    case "workshop":
      g.add(workshop(atlas));
      break;
    case "park":
      g.add(parkExtras(atlas));
      break;
  }
  tagMeshes(g, place.id);
  return g;
}

export function setWindows(night: boolean): void {
  windowNight.emissiveIntensity = night ? 2.1 : 0;
}

function house(place: Place, atlas: Atlas): THREE.Group {
  const g = new THREE.Group();
  const plaster = std(atlas.plaster, place.accentColor, 0.88);
  g.userData.bodyMat = plaster;
  const seed = hash(place.tile.x * 17 + place.tile.y * 9);
  const wide = 2.55 + seed * 0.25;
  const deep = 2.25 + hash(place.id.length) * 0.2;
  const foundation = mesh(new THREE.BoxGeometry(wide + 0.18, 0.22, deep + 0.18), std(atlas.concrete, 0xb9b3a6, 0.9));
  foundation.position.y = 0.11;
  const body = mesh(new THREE.BoxGeometry(wide, 1.72, deep), plaster);
  body.position.y = 1.05;
  const trim = mesh(new THREE.BoxGeometry(wide + 0.08, 0.08, deep + 0.08), std(atlas.wood, 0x5a4030, 0.8));
  trim.position.y = 1.92;

  const roofColor = roofFromAccent(place.accentColor);
  const roofMat = std(atlas.roof, roofColor, 0.72);
  const roof = mesh(new THREE.ConeGeometry(wide * 0.82, 1.35, 4), roofMat);
  roof.rotation.y = Math.PI / 4;
  roof.position.y = 2.55;
  const eave = mesh(new THREE.BoxGeometry(wide + 0.35, 0.07, deep + 0.35), roofMat);
  eave.position.y = 1.95;

  const chimney = mesh(new THREE.BoxGeometry(0.32, 0.85, 0.32), std(atlas.brick, 0xffffff, 0.9));
  chimney.position.set(wide * 0.28, 2.7, -deep * 0.12);
  const cap = mesh(new THREE.BoxGeometry(0.4, 0.08, 0.4), std(atlas.concrete, 0x888, 0.85));
  cap.position.set(chimney.position.x, 3.15, chimney.position.z);

  const stoop = mesh(new THREE.BoxGeometry(0.85, 0.18, 0.45), std(atlas.concrete, 0xc2bdb0, 0.88));
  stoop.position.set(0, 0.12, deep / 2 + 0.18);
  const doorFrame = mesh(new THREE.BoxGeometry(0.58, 1.02, 0.08), frameMat);
  doorFrame.position.set(0, 0.72, deep / 2 + 0.02);
  const door = mesh(new THREE.BoxGeometry(0.46, 0.88, 0.06), std(atlas.wood, 0x3a2a1c, 0.7));
  door.position.set(0, 0.68, deep / 2 + 0.06);
  const knob = mesh(new THREE.SphereGeometry(0.035, 8, 8), new THREE.MeshStandardMaterial({ color: 0xc9a227, metalness: 0.7, roughness: 0.3 }));
  knob.position.set(0.16, 0.62, deep / 2 + 0.1);

  g.add(foundation, body, trim, roof, eave, chimney, cap, stoop, doorFrame, door, knob);
  g.add(windowUnit(-wide * 0.28, 1.15, deep / 2 + 0.02));
  g.add(windowUnit(wide * 0.28, 1.15, deep / 2 + 0.02));
  g.add(windowUnit(-wide * 0.22, 1.15, -deep / 2 - 0.02, true));

  const ac = mesh(new THREE.BoxGeometry(0.55, 0.32, 0.4), std(atlas.metal, 0x8a9098, 0.5, 0.35));
  ac.position.set(wide / 2 + 0.12, 0.55, 0.2);
  const vent = mesh(new THREE.BoxGeometry(0.5, 0.04, 0.08), frameMat);
  vent.position.set(ac.position.x, 0.74, 0.2);
  g.add(ac, vent);

  const mailbox = mesh(new THREE.BoxGeometry(0.18, 0.14, 0.28), std(atlas.metal, 0x3d5a80, 0.5, 0.3));
  mailbox.position.set(0.7, 0.55, deep / 2 + 0.55);
  const post = mesh(new THREE.CylinderGeometry(0.03, 0.03, 0.5, 6), std(atlas.wood, 0x5a4030, 0.9));
  post.position.set(0.7, 0.28, deep / 2 + 0.55);
  g.add(mailbox, post);
  return g;
}

function townHall(atlas: Atlas): THREE.Group {
  const g = new THREE.Group();
  const stone = std(atlas.plaster, 0xd9cbb0, 0.86);
  const brick = std(atlas.brick, 0xffffff, 0.88);
  const roof = std(atlas.roof, 0x7a2a22, 0.7);
  const base = mesh(new THREE.BoxGeometry(3.9, 2.25, 3.35), stone);
  base.position.y = 1.2;
  const plinth = mesh(new THREE.BoxGeometry(4.15, 0.28, 3.55), std(atlas.concrete, 0xb7b0a2, 0.9));
  plinth.position.y = 0.14;
  const cornice = mesh(new THREE.BoxGeometry(4.2, 0.16, 3.6), roof);
  cornice.position.y = 2.38;
  const roofSlab = mesh(new THREE.BoxGeometry(4.0, 0.22, 3.45), roof);
  roofSlab.position.y = 2.52;
  const tower = mesh(new THREE.BoxGeometry(1.25, 2.7, 1.25), stone);
  tower.position.set(0, 3.4, 0);
  const towerRoof = mesh(new THREE.ConeGeometry(1.05, 1.1, 4), roof);
  towerRoof.rotation.y = Math.PI / 4;
  towerRoof.position.y = 5.2;
  const dome = mesh(
    new THREE.SphereGeometry(0.55, 12, 10, 0, Math.PI * 2, 0, Math.PI / 2),
    new THREE.MeshStandardMaterial({ color: 0xc9a227, metalness: 0.45, roughness: 0.4 }),
  );
  dome.position.y = 5.55;
  const clock = mesh(new THREE.CircleGeometry(0.28, 16), new THREE.MeshStandardMaterial({ color: 0xf4ead0, roughness: 0.4 }));
  clock.position.set(0, 4.15, 0.64);
  const hand = mesh(new THREE.BoxGeometry(0.04, 0.18, 0.02), frameMat);
  hand.position.set(0, 4.18, 0.66);
  const steps = mesh(new THREE.BoxGeometry(2.4, 0.22, 0.95), std(atlas.concrete, 0xc0b8a8, 0.88));
  steps.position.set(0, 0.14, 2.05);
  const steps2 = mesh(new THREE.BoxGeometry(2.1, 0.16, 0.55), std(atlas.concrete, 0xc0b8a8, 0.88));
  steps2.position.set(0, 0.3, 1.75);
  const door = mesh(new THREE.BoxGeometry(0.85, 1.35, 0.08), std(atlas.wood, 0x3a2418, 0.7));
  door.position.set(0, 1.0, 1.72);
  const flagPole = mesh(new THREE.CylinderGeometry(0.03, 0.03, 2.2, 6), std(atlas.metal, 0x888, 0.4, 0.5));
  flagPole.position.set(1.7, 3.6, 0);
  const flag = mesh(new THREE.BoxGeometry(0.7, 0.38, 0.02), new THREE.MeshStandardMaterial({ color: 0xc9a227, roughness: 0.7 }));
  flag.position.set(2.05, 4.45, 0);
  g.add(base, plinth, cornice, roofSlab, tower, towerRoof, dome, clock, hand, steps, steps2, door, flagPole, flag);
  for (const sx of [-1.35, 1.35]) {
    const col = mesh(new THREE.CylinderGeometry(0.13, 0.16, 2.15, 10), std(atlas.plaster, 0xeee4d2, 0.65, 0.08));
    col.position.set(sx, 1.25, 1.62);
    g.add(col);
  }
  g.add(windowUnit(-1.2, 1.45, 1.7, false, 0.42, 0.7));
  g.add(windowUnit(1.2, 1.45, 1.7, false, 0.42, 0.7));
  g.add(windowUnit(-1.35, 1.45, -1.7, true, 0.42, 0.7));
  g.add(windowUnit(1.35, 1.45, -1.7, true, 0.42, 0.7));
  const trimBrick = mesh(new THREE.BoxGeometry(3.95, 0.18, 0.12), brick);
  trimBrick.position.set(0, 2.15, 1.72);
  g.add(trimBrick);
  return g;
}

function library(atlas: Atlas): THREE.Group {
  const g = new THREE.Group();
  const body = mesh(new THREE.BoxGeometry(3.4, 2.55, 2.75), std(atlas.brick, 0xc4d0e0, 0.82));
  body.position.y = 1.4;
  const base = mesh(new THREE.BoxGeometry(3.6, 0.35, 2.95), std(atlas.concrete, 0xb8b0a4, 0.9));
  base.position.y = 0.18;
  const roof = mesh(new THREE.BoxGeometry(3.65, 0.2, 3.0), std(atlas.roof, 0x2a3344, 0.65, 0.1));
  roof.position.y = 2.72;
  const ped = mesh(new THREE.BoxGeometry(1.9, 0.28, 0.5), std(atlas.plaster, 0xe7dfd0, 0.8));
  ped.position.set(0, 2.5, 1.5);
  const sign = mesh(new THREE.BoxGeometry(1.5, 0.22, 0.06), new THREE.MeshStandardMaterial({ color: 0xf4ead0, roughness: 0.5 }));
  sign.position.set(0, 2.5, 1.78);
  const door = mesh(new THREE.BoxGeometry(0.7, 1.25, 0.08), std(atlas.wood, 0x2c241c, 0.7));
  door.position.set(0, 0.9, 1.42);
  const steps = mesh(new THREE.BoxGeometry(1.6, 0.18, 0.55), std(atlas.concrete, 0xc0b8a8, 0.88));
  steps.position.set(0, 0.12, 1.7);
  g.add(body, base, roof, ped, sign, door, steps);
  for (const x of [-1.2, 0, 1.2]) {
    if (x !== 0) g.add(windowUnit(x, 1.35, 1.4, false, 0.4, 0.95));
  }
  g.add(windowUnit(-1.2, 1.35, -1.4, true, 0.4, 0.95));
  g.add(windowUnit(1.2, 1.35, -1.4, true, 0.4, 0.95));
  return g;
}

function cafe(atlas: Atlas): THREE.Group {
  const g = new THREE.Group();
  const body = mesh(new THREE.BoxGeometry(2.95, 1.85, 2.5), std(atlas.plaster, 0xf2e6d0, 0.86));
  body.position.y = 1.05;
  const base = mesh(new THREE.BoxGeometry(3.1, 0.2, 2.65), std(atlas.concrete, 0xb8b0a4, 0.9));
  base.position.y = 0.1;
  const roof = mesh(new THREE.BoxGeometry(3.15, 0.16, 2.7), std(atlas.roof, 0x8b3d2a, 0.72));
  roof.position.y = 2.02;
  const awning = mesh(new THREE.BoxGeometry(2.6, 0.07, 1.05), new THREE.MeshStandardMaterial({ color: 0xb42318, roughness: 0.7 }));
  awning.position.set(0, 1.55, 1.55);
  awning.rotation.x = -0.28;
  const stripe = mesh(new THREE.BoxGeometry(2.6, 0.02, 1.05), new THREE.MeshStandardMaterial({ color: 0xf4ead0, roughness: 0.7 }));
  stripe.position.set(0, 1.58, 1.55);
  stripe.rotation.x = -0.28;
  const sign = mesh(new THREE.BoxGeometry(1.4, 0.35, 0.08), new THREE.MeshStandardMaterial({ color: 0x7a2e24, roughness: 0.55 }));
  sign.position.set(0, 2.22, 1.15);
  const door = mesh(new THREE.BoxGeometry(0.55, 1.05, 0.08), std(atlas.wood, 0x4a3020, 0.7));
  door.position.set(-0.7, 0.72, 1.28);
  g.add(body, base, roof, awning, stripe, sign, door);
  g.add(windowUnit(0.55, 1.15, 1.28, false, 0.7, 0.7));
  const table = mesh(new THREE.CylinderGeometry(0.38, 0.38, 0.07, 12), std(atlas.wood, 0xffffff, 0.75));
  table.position.set(-1.75, 0.58, 1.55);
  const leg = mesh(new THREE.CylinderGeometry(0.06, 0.07, 0.55, 8), std(atlas.wood, 0xffffff, 0.75));
  leg.position.set(-1.75, 0.28, 1.55);
  const chair = mesh(new THREE.BoxGeometry(0.32, 0.08, 0.32), std(atlas.wood, 0xffffff, 0.8));
  chair.position.set(-2.15, 0.42, 1.55);
  const planter = mesh(new THREE.BoxGeometry(0.4, 0.32, 0.4), std(atlas.concrete, 0x8a8374, 0.9));
  planter.position.set(1.7, 0.2, 1.5);
  const bush = mesh(new THREE.SphereGeometry(0.28, 8, 8), new THREE.MeshStandardMaterial({ color: 0x3d6b34, roughness: 0.9 }));
  bush.position.set(1.7, 0.5, 1.5);
  g.add(table, leg, chair, planter, bush);
  return g;
}

function workshop(atlas: Atlas): THREE.Group {
  const g = new THREE.Group();
  const body = mesh(new THREE.BoxGeometry(3.45, 2.05, 2.85), std(atlas.metal, 0x8a9098, 0.55, 0.28));
  body.position.y = 1.1;
  const roof = mesh(new THREE.BoxGeometry(3.65, 0.14, 3.05), std(atlas.metal, 0x5b616a, 0.5, 0.35));
  roof.position.y = 2.18;
  roof.rotation.z = 0.04;
  const skylight = mesh(new THREE.BoxGeometry(1.2, 0.08, 0.7), new THREE.MeshStandardMaterial({ color: 0x7ec8e3, roughness: 0.25, metalness: 0.2, emissive: 0x224, emissiveIntensity: 0.15 }));
  skylight.position.set(-0.4, 2.28, 0);
  const door = mesh(new THREE.BoxGeometry(1.45, 1.45, 0.08), std(atlas.metal, 0x4b5563, 0.5, 0.3));
  door.position.set(0, 0.82, 1.46);
  for (let i = -2; i <= 2; i++) {
    const rib = mesh(new THREE.BoxGeometry(0.08, 1.4, 0.04), frameMat);
    rib.position.set(i * 0.22, 0.82, 1.51);
    g.add(rib);
  }
  const stripe = mesh(new THREE.BoxGeometry(1.45, 0.12, 0.05), new THREE.MeshStandardMaterial({ color: 0xc9a227, roughness: 0.5 }));
  stripe.position.set(0, 1.48, 1.52);
  const stack = mesh(new THREE.CylinderGeometry(0.16, 0.2, 1.55, 10), std(atlas.metal, 0x3f3f46, 0.5, 0.4));
  stack.position.set(1.2, 2.7, -0.55);
  const stackCap = mesh(new THREE.CylinderGeometry(0.22, 0.16, 0.12, 10), std(atlas.metal, 0x2a2a2e, 0.5, 0.4));
  stackCap.position.set(1.2, 3.5, -0.55);
  const pallet = mesh(new THREE.BoxGeometry(0.9, 0.12, 0.7), std(atlas.wood, 0xffffff, 0.9));
  pallet.position.set(1.85, 0.1, 1.2);
  g.add(body, roof, skylight, door, stripe, stack, stackCap, pallet);
  return g;
}

function parkExtras(atlas: Atlas): THREE.Group {
  const g = new THREE.Group();
  const benchMat = std(atlas.wood, 0xffffff, 0.85);
  const iron = std(atlas.metal, 0x2a2a2c, 0.5, 0.4);
  for (const [x, z, rot] of [
    [-2.7, 0.2, 0],
    [2.7, -0.15, 0],
    [0.2, -2.7, Math.PI / 2],
  ] as const) {
    const seat = mesh(new THREE.BoxGeometry(1.5, 0.1, 0.42), benchMat);
    seat.position.set(x, 0.42, z);
    seat.rotation.y = rot;
    const back = mesh(new THREE.BoxGeometry(1.5, 0.4, 0.08), benchMat);
    back.position.set(x, 0.68, z + (rot ? 0 : -0.18));
    back.rotation.y = rot;
    const leg1 = mesh(new THREE.BoxGeometry(0.08, 0.4, 0.4), iron);
    const leg2 = leg1.clone();
    if (rot) {
      leg1.position.set(x - 0.18, 0.2, z - 0.55);
      leg2.position.set(x - 0.18, 0.2, z + 0.55);
    } else {
      leg1.position.set(x - 0.55, 0.2, z);
      leg2.position.set(x + 0.55, 0.2, z);
    }
    g.add(seat, back, leg1, leg2);
  }
  const planter = mesh(new THREE.CylinderGeometry(0.45, 0.5, 0.4, 10), std(atlas.concrete, 0x8a8374, 0.9));
  planter.position.set(-2.2, 0.22, 2.2);
  const shrub = mesh(new THREE.SphereGeometry(0.5, 10, 10), new THREE.MeshStandardMaterial({ color: 0x3f7d4e, roughness: 0.9 }));
  shrub.position.set(-2.2, 0.7, 2.2);
  g.add(planter, shrub);
  return g;
}

function windowUnit(x: number, y: number, z: number, flip = false, w = 0.46, h = 0.52): THREE.Group {
  const g = new THREE.Group();
  const zOff = flip ? -0.02 : 0.02;
  const frame = mesh(new THREE.BoxGeometry(w + 0.08, h + 0.08, 0.05), frameMat);
  frame.position.set(x, y, z + zOff);
  const pane = new THREE.Mesh(new THREE.BoxGeometry(w, h, 0.04), windowNight);
  pane.position.set(x, y, z + zOff * 1.6);
  const mullion = mesh(new THREE.BoxGeometry(0.04, h, 0.05), frameMat);
  mullion.position.set(x, y, z + zOff * 2);
  g.add(frame, pane, mullion);
  return g;
}

function roofFromAccent(hex: string): number {
  const c = new THREE.Color(hex);
  c.offsetHSL(0.02, 0.12, -0.22);
  return c.getHex();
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

export function houseBodyMaterial(root: THREE.Object3D): THREE.MeshStandardMaterial | null {
  return (root.userData.bodyMat as THREE.MeshStandardMaterial | undefined) ?? null;
}
