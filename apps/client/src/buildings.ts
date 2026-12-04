import * as THREE from "three";
import { TILE_SIZE, type Place } from "@neuralis/shared";

const windowNight = new THREE.MeshStandardMaterial({
  color: 0x1a2230,
  emissive: 0xffc14a,
  emissiveIntensity: 0,
  roughness: 0.4,
});

export function buildPlace(place: Place): THREE.Group {
  const g = new THREE.Group();
  g.position.set((place.tile.x + 0.5) * TILE_SIZE, 0, (place.tile.y + 0.5) * TILE_SIZE);
  g.userData = { type: "place", id: place.id };
  switch (place.kind) {
    case "house":
      g.add(house(place.accentColor, roofFromAccent(place.accentColor)));
      break;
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
  windowNight.emissiveIntensity = night ? 1.1 : 0;
}

function roofFromAccent(hex: string): number {
  const c = new THREE.Color(hex);
  c.offsetHSL(0, 0.05, -0.18);
  return c.getHex();
}

function house(color: string, roofColor: number): THREE.Group {
  const g = new THREE.Group();
  const body = mesh(new THREE.BoxGeometry(2.5, 1.7, 2.3), mat(color, 0.86));
  body.position.y = 0.85;
  const roof = mesh(new THREE.ConeGeometry(2.05, 1.25, 4), mat(roofColor, 0.8));
  roof.rotation.y = Math.PI / 4;
  roof.position.y = 2.25;
  const chimney = mesh(new THREE.BoxGeometry(0.28, 0.7, 0.28), mat(0x4a4038, 0.9));
  chimney.position.set(0.6, 2.4, -0.3);
  const door = mesh(new THREE.BoxGeometry(0.45, 0.85, 0.08), mat(0x2b2118, 0.7));
  door.position.set(0, 0.45, 1.18);
  const w1 = windowPane(-0.7, 0.95, 1.16);
  const w2 = windowPane(0.7, 0.95, 1.16);
  g.add(body, roof, chimney, door, w1, w2);
  return g;
}

function townHall(): THREE.Group {
  const g = new THREE.Group();
  const base = mesh(new THREE.BoxGeometry(3.6, 2.1, 3.2), mat(0xd4c4a3, 0.88));
  base.position.y = 1.05;
  const roof = mesh(new THREE.BoxGeometry(3.9, 0.28, 3.5), mat(0x7a2e24, 0.75));
  roof.position.y = 2.24;
  const tower = mesh(new THREE.BoxGeometry(1.1, 2.4, 1.1), mat(0xcbb896, 0.86));
  tower.position.set(0, 3.1, 0);
  const dome = mesh(new THREE.SphereGeometry(0.7, 12, 10, 0, Math.PI * 2, 0, Math.PI / 2), mat(0x8b3a2a, 0.6, 0.15));
  dome.position.y = 4.3;
  const steps = mesh(new THREE.BoxGeometry(2.2, 0.28, 0.8), mat(0xb9b0a0, 0.9));
  steps.position.set(0, 0.14, 1.9);
  for (const sx of [-1.2, 1.2]) {
    const col = mesh(new THREE.CylinderGeometry(0.12, 0.14, 2, 8), mat(0xefe6d2, 0.7, 0.1));
    col.position.set(sx, 1.15, 1.5);
    g.add(col);
  }
  g.add(base, roof, tower, dome, steps, windowPane(-1.1, 1.3, 1.62), windowPane(1.1, 1.3, 1.62));
  return g;
}

function library(): THREE.Group {
  const g = new THREE.Group();
  const body = mesh(new THREE.BoxGeometry(3.2, 2.4, 2.6), mat(0x3d5a80, 0.82));
  body.position.y = 1.2;
  const roof = mesh(new THREE.BoxGeometry(3.4, 0.22, 2.8), mat(0x243044, 0.7));
  roof.position.y = 2.5;
  const ped = mesh(new THREE.BoxGeometry(1.6, 0.35, 0.4), mat(0xd9d2c5, 0.8));
  ped.position.set(0, 2.3, 1.4);
  g.add(body, roof, ped);
  for (const x of [-1.1, 0, 1.1]) g.add(windowPane(x, 1.2, 1.32, 0.38, 0.7));
  return g;
}

function cafe(): THREE.Group {
  const g = new THREE.Group();
  const body = mesh(new THREE.BoxGeometry(2.8, 1.8, 2.4), mat(0xf0e6d2, 0.88));
  body.position.y = 0.9;
  const roof = mesh(new THREE.BoxGeometry(3.0, 0.18, 2.6), mat(0x8b3d2a, 0.75));
  roof.position.y = 1.88;
  const awning = mesh(new THREE.BoxGeometry(2.4, 0.08, 0.9), mat(0xc23b2a, 0.7));
  awning.position.set(0, 1.45, 1.5);
  awning.rotation.x = -0.25;
  const table = mesh(new THREE.CylinderGeometry(0.38, 0.38, 0.08, 10), mat(0x6b4a32, 0.8));
  table.position.set(-1.7, 0.55, 1.5);
  const top = mesh(new THREE.CylinderGeometry(0.08, 0.08, 0.5, 8), mat(0x6b4a32, 0.8));
  top.position.set(-1.7, 0.28, 1.5);
  g.add(body, roof, awning, table, top, windowPane(-0.55, 1.0, 1.22), windowPane(0.55, 1.0, 1.22));
  return g;
}

function workshop(): THREE.Group {
  const g = new THREE.Group();
  const body = mesh(new THREE.BoxGeometry(3.3, 1.9, 2.7), mat(0x6b7280, 0.7, 0.25));
  body.position.y = 0.95;
  const roof = mesh(new THREE.BoxGeometry(3.5, 0.16, 2.9), mat(0x4b5563, 0.65, 0.3));
  roof.position.y = 1.98;
  const door = mesh(new THREE.BoxGeometry(1.3, 1.3, 0.08), mat(0x374151, 0.6, 0.2));
  door.position.set(0, 0.7, 1.38);
  const crate = mesh(new THREE.BoxGeometry(0.7, 0.55, 0.7), mat(0x8b5a2b, 0.9));
  crate.position.set(1.7, 0.28, 1.1);
  const stack = mesh(new THREE.CylinderGeometry(0.18, 0.22, 1.4, 8), mat(0x3f3f46, 0.6, 0.3));
  stack.position.set(1.2, 2.4, -0.5);
  g.add(body, roof, door, crate, stack);
  return g;
}

function parkExtras(): THREE.Group {
  const g = new THREE.Group();
  const benchMat = mat(0x6b4f32, 0.9);
  for (const [x, z] of [
    [-2.6, 0],
    [2.6, 0],
    [0, -2.6],
  ] as const) {
    const seat = mesh(new THREE.BoxGeometry(1.4, 0.12, 0.4), benchMat);
    seat.position.set(x, 0.38, z);
    const leg1 = mesh(new THREE.BoxGeometry(0.1, 0.36, 0.4), benchMat);
    const leg2 = leg1.clone();
    leg1.position.set(x - 0.55, 0.18, z);
    leg2.position.set(x + 0.55, 0.18, z);
    g.add(seat, leg1, leg2);
  }
  return g;
}

function windowPane(x: number, y: number, z: number, w = 0.42, h = 0.48): THREE.Mesh {
  const m = new THREE.Mesh(new THREE.BoxGeometry(w, h, 0.06), windowNight);
  m.position.set(x, y, z);
  return m;
}

function mat(color: number | string, roughness: number, metalness = 0): THREE.MeshStandardMaterial {
  return new THREE.MeshStandardMaterial({ color, roughness, metalness });
}

function mesh(geo: THREE.BufferGeometry, material: THREE.Material): THREE.Mesh {
  const m = new THREE.Mesh(geo, material);
  m.castShadow = true;
  m.receiveShadow = true;
  return m;
}

function tagMeshes(root: THREE.Object3D, id: string): void {
  root.traverse((obj) => {
    if ((obj as THREE.Mesh).isMesh) obj.userData = { type: "place", id };
  });
}

export function placeLabelAnchor(place: Place): THREE.Vector3 {
  const h = place.kind === "town_hall" ? 5.2 : place.kind === "park" ? 2.4 : 3.2;
  return new THREE.Vector3((place.tile.x + 0.5) * TILE_SIZE, h, (place.tile.y + 0.5) * TILE_SIZE);
}
