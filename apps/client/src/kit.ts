import * as THREE from "three";
import { P, lamb } from "./palette.js";

const windowNight = lamb(P.window, { emissive: 0xffc14a, emissiveIntensity: 0 });
const frame = lamb(P.navy);
const wood = lamb(P.wood);
const cream = lamb(P.cream);
const flower = lamb(P.flower);
const coral = lamb(P.coral);
const peach = lamb(P.peach);
const coralDeep = lamb(P.coralDeep);

export function setKitWindows(night: boolean): void {
  windowNight.emissiveIntensity = night ? 1.6 : 0;
}

export function mesh(geo: THREE.BufferGeometry, material: THREE.Material): THREE.Mesh {
  const m = new THREE.Mesh(geo, material);
  m.castShadow = true;
  m.receiveShadow = true;
  return m;
}

export function hash(n: number): number {
  const s = Math.sin(n * 12.9898) * 43758.5453;
  return s - Math.floor(s);
}

export function pitchedRoof(w: number, d: number, h: number, y: number, mat: THREE.Material, eaves = true): THREE.Group {
  const g = new THREE.Group();
  const hyp = Math.hypot(d / 2, h);
  const ang = Math.atan2(h, d / 2);
  const a = mesh(new THREE.BoxGeometry(w + 0.28, 0.16, hyp), mat);
  a.rotation.x = ang;
  a.position.set(0, y + h / 2, -d / 4);
  const b = mesh(new THREE.BoxGeometry(w + 0.28, 0.16, hyp), mat);
  b.rotation.x = -ang;
  b.position.set(0, y + h / 2, d / 4);
  const ridge = mesh(new THREE.BoxGeometry(w + 0.12, 0.1, 0.14), mat);
  ridge.position.set(0, y + h, 0);
  g.add(a, b, ridge);
  if (eaves) {
    const eaveL = mesh(new THREE.BoxGeometry(w + 0.36, 0.08, 0.12), cream);
    eaveL.position.set(0, y + 0.03, -d / 2);
    const eaveR = eaveL.clone();
    eaveR.position.z = d / 2;
    g.add(eaveL, eaveR);
  }
  return g;
}

export function timber(w: number, y: number, d: number): THREE.Mesh {
  const m = mesh(new THREE.BoxGeometry(w + 0.12, 0.12, d + 0.12), wood);
  m.position.y = y;
  return m;
}

export function plinth(w: number, d: number): THREE.Mesh {
  const m = mesh(new THREE.BoxGeometry(w + 0.38, 0.32, d + 0.38), cream);
  m.position.y = 0.16;
  return m;
}

export function quoins(w: number, d: number, h: number, y0: number, mat: THREE.Material = peach): THREE.Group {
  const g = new THREE.Group();
  const hw = w / 2;
  const hd = d / 2;
  for (const [x, z] of [
    [-hw, -hd],
    [hw, -hd],
    [-hw, hd],
    [hw, hd],
  ] as const) {
    const col = mesh(new THREE.BoxGeometry(0.28, h, 0.28), mat);
    col.position.set(x, y0 + h / 2, z);
    g.add(col);
  }
  return g;
}

export function chimney(x: number, y: number, z: number): THREE.Group {
  const g = new THREE.Group();
  const body = mesh(new THREE.BoxGeometry(0.42, 1.35, 0.42), peach);
  body.position.set(x, y, z);
  const cap = mesh(new THREE.BoxGeometry(0.54, 0.14, 0.54), coralDeep);
  cap.position.set(x, y + 0.72, z);
  const pot = mesh(new THREE.BoxGeometry(0.16, 0.22, 0.16), coral);
  pot.position.set(x, y + 0.88, z);
  g.add(body, cap, pot);
  return g;
}

export function woodDoor(x: number, y: number, z: number, w = 0.58, h = 1.22): THREE.Group {
  const g = new THREE.Group();
  const door = mesh(new THREE.BoxGeometry(w, h, 0.1), wood);
  door.position.set(x, y, z);
  const arch = mesh(new THREE.CylinderGeometry(w / 2, w / 2, 0.1, 10, 1, false, 0, Math.PI), wood);
  arch.rotation.z = Math.PI / 2;
  arch.rotation.y = Math.PI / 2;
  arch.position.set(x, y + h / 2, z);
  const panel = mesh(new THREE.BoxGeometry(w * 0.55, h * 0.38, 0.04), lamb(P.peach));
  panel.position.set(x, y - 0.12, z + 0.06);
  const knob = mesh(new THREE.SphereGeometry(0.045, 8, 8), coral);
  knob.position.set(x + w * 0.28, y - 0.05, z + 0.08);
  g.add(door, arch, panel, knob);
  return g;
}

export function archWindow(x: number, y: number, z: number, flip = false, w = 0.42, h = 0.55): THREE.Group {
  const g = new THREE.Group();
  const zOff = flip ? -0.04 : 0.04;
  const fr = mesh(new THREE.BoxGeometry(w + 0.14, h + 0.16, 0.08), frame);
  fr.position.set(x, y, z + zOff);
  const pane = new THREE.Mesh(new THREE.BoxGeometry(w, h, 0.045), windowNight);
  pane.position.set(x, y, z + zOff * 1.5);
  const v = mesh(new THREE.BoxGeometry(0.05, h, 0.07), frame);
  v.position.set(x, y, z + zOff * 1.85);
  const hbar = mesh(new THREE.BoxGeometry(w, 0.05, 0.07), frame);
  hbar.position.set(x, y, z + zOff * 1.85);
  const hbar2 = hbar.clone();
  hbar2.position.y = y - h * 0.22;
  const cap = mesh(new THREE.CylinderGeometry(w / 2 + 0.07, w / 2 + 0.07, 0.08, 10, 1, false, 0, Math.PI), frame);
  cap.rotation.z = Math.PI / 2;
  cap.rotation.y = flip ? -Math.PI / 2 : Math.PI / 2;
  cap.position.set(x, y + h / 2 + 0.04, z + zOff);
  const sill = mesh(new THREE.BoxGeometry(w + 0.22, 0.07, 0.16), cream);
  sill.position.set(x, y - h / 2 - 0.06, z + zOff * 2.2);
  g.add(fr, pane, v, hbar, hbar2, cap, sill);
  return g;
}

export function dormer(x: number, y: number, z: number, wall: THREE.Material, roof: THREE.Material): THREE.Group {
  const g = new THREE.Group();
  const body = mesh(new THREE.BoxGeometry(0.72, 0.5, 0.62), wall);
  body.position.set(x, y, z);
  g.add(body);
  const cap = pitchedRoof(0.82, 0.7, 0.38, y + 0.18, roof, false);
  cap.position.set(x, 0, z);
  g.add(cap);
  g.add(archWindow(x, y + 0.02, z + 0.32, false, 0.28, 0.32));
  return g;
}

export function merlons(y: number, half: number, mat: THREE.Material, step = 0): THREE.Group {
  const g = new THREE.Group();
  const pts: [number, number][] = [
    [-half, -half],
    [half, -half],
    [-half, half],
    [half, half],
    [0, -half],
    [0, half],
    [-half, 0],
    [half, 0],
  ];
  if (step > 0) {
    for (let t = -half + step; t < half; t += step) {
      pts.push([t, -half], [t, half], [-half, t], [half, t]);
    }
  }
  for (const [x, z] of pts) {
    const m = mesh(new THREE.BoxGeometry(0.34, 0.42, 0.34), mat);
    m.position.set(x, y, z);
    g.add(m);
  }
  return g;
}

export function bannerAt(x: number, y: number, z: number, color: number = P.banner): THREE.Group {
  const g = new THREE.Group();
  const pole = mesh(new THREE.BoxGeometry(0.07, 1.65, 0.07), wood);
  pole.position.set(x, y, z);
  const flag = mesh(new THREE.BoxGeometry(0.7, 0.95, 0.05), lamb(color));
  flag.position.set(x + 0.38, y + 0.28, z);
  const tip = mesh(new THREE.BoxGeometry(0.7, 0.12, 0.06), cream);
  tip.position.set(x + 0.38, y + 0.72, z);
  g.add(pole, flag, tip);
  return g;
}

export function flowerBox(x: number, y: number, z: number): THREE.Group {
  const g = new THREE.Group();
  const box = mesh(new THREE.BoxGeometry(0.78, 0.26, 0.36), cream);
  box.position.set(x, y, z);
  const bloom = mesh(new THREE.BoxGeometry(0.58, 0.22, 0.22), flower);
  bloom.position.set(x, y + 0.22, z);
  g.add(box, bloom);
  return g;
}

export function pot(x: number, y: number, z: number, seed = 0): THREE.Group {
  const g = new THREE.Group();
  const body = mesh(new THREE.CylinderGeometry(0.12, 0.16, 0.22, 8), lamb(seed > 0.5 ? P.coral : P.peach));
  body.position.set(x, y, z);
  const bloom = mesh(new THREE.BoxGeometry(0.14, 0.12, 0.14), flower);
  bloom.position.set(x, y + 0.16, z);
  g.add(body, bloom);
  return g;
}

export function wallColor(seed: number): number {
  const pal = [P.tan, P.peach, 0xe8c4a0, 0xf0d0b0, 0xd9b08c, 0xead4bc];
  return pal[Math.floor(seed * pal.length) % pal.length]!;
}

export function roofColor(seed: number): number {
  return seed > 0.55 ? P.coral : seed > 0.28 ? P.teal : seed > 0.12 ? P.coralDeep : P.tealDeep;
}
