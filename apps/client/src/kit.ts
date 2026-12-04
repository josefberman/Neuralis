import * as THREE from "three";
import { RoundedBoxGeometry } from "three/addons/geometries/RoundedBoxGeometry.js";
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

export function rbox(w: number, h: number, d: number, radius = 0.1, segs = 2): RoundedBoxGeometry {
  const r = Math.min(radius, w * 0.22, h * 0.22, d * 0.22);
  return new RoundedBoxGeometry(w, h, d, segs, Math.max(0.02, r));
}

export function hash(n: number): number {
  const s = Math.sin(n * 12.9898) * 43758.5453;
  return s - Math.floor(s);
}

function pushTri(
  pos: number[],
  nrm: number[],
  ax: number,
  ay: number,
  az: number,
  bx: number,
  by: number,
  bz: number,
  cx: number,
  cy: number,
  cz: number,
): void {
  const nx = (by - ay) * (cz - az) - (bz - az) * (cy - ay);
  const ny = (bz - az) * (cx - ax) - (bx - ax) * (cz - az);
  const nz = (bx - ax) * (cy - ay) - (by - ay) * (cx - ax);
  const len = Math.hypot(nx, ny, nz) || 1;
  const x = nx / len;
  const y = ny / len;
  const z = nz / len;
  pos.push(ax, ay, az, bx, by, bz, cx, cy, cz);
  nrm.push(x, y, z, x, y, z, x, y, z);
}

function geoFrom(pos: number[], nrm: number[]): THREE.BufferGeometry {
  const geo = new THREE.BufferGeometry();
  geo.setAttribute("position", new THREE.Float32BufferAttribute(pos, 3));
  geo.setAttribute("normal", new THREE.Float32BufferAttribute(nrm, 3));
  return geo;
}

function slopeFace(
  eaveLx: number,
  eaveLy: number,
  eaveLz: number,
  eaveRx: number,
  eaveRy: number,
  eaveRz: number,
  ridgeRx: number,
  ridgeRy: number,
  ridgeRz: number,
  ridgeLx: number,
  ridgeLy: number,
  ridgeLz: number,
  thick: number,
): THREE.BufferGeometry {
  const pos: number[] = [];
  const nrm: number[] = [];
  const ux = eaveRx - eaveLx;
  const uy = eaveRy - eaveLy;
  const uz = eaveRz - eaveLz;
  const vx = ridgeLx - eaveLx;
  const vy = ridgeLy - eaveLy;
  const vz = ridgeLz - eaveLz;
  let nx = uy * vz - uz * vy;
  let ny = uz * vx - ux * vz;
  let nz = ux * vy - uy * vx;
  const len = Math.hypot(nx, ny, nz) || 1;
  nx = (nx / len) * thick;
  ny = (ny / len) * thick;
  nz = (nz / len) * thick;
  const olx = eaveLx + nx;
  const oly = eaveLy + ny;
  const olz = eaveLz + nz;
  const orx = eaveRx + nx;
  const ory = eaveRy + ny;
  const orz = eaveRz + nz;
  const rrx = ridgeRx + nx;
  const rry = ridgeRy + ny;
  const rrz = ridgeRz + nz;
  const rlx = ridgeLx + nx;
  const rly = ridgeLy + ny;
  const rlz = ridgeLz + nz;
  pushTri(pos, nrm, olx, oly, olz, orx, ory, orz, rrx, rry, rrz);
  pushTri(pos, nrm, olx, oly, olz, rrx, rry, rrz, rlx, rly, rlz);
  pushTri(pos, nrm, eaveRx, eaveRy, eaveRz, eaveLx, eaveLy, eaveLz, ridgeLx, ridgeLy, ridgeLz);
  pushTri(pos, nrm, eaveRx, eaveRy, eaveRz, ridgeLx, ridgeLy, ridgeLz, ridgeRx, ridgeRy, ridgeRz);
  pushTri(pos, nrm, olx, oly, olz, rlx, rly, rlz, ridgeLx, ridgeLy, ridgeLz);
  pushTri(pos, nrm, olx, oly, olz, ridgeLx, ridgeLy, ridgeLz, eaveLx, eaveLy, eaveLz);
  pushTri(pos, nrm, orx, ory, orz, eaveRx, eaveRy, eaveRz, ridgeRx, ridgeRy, ridgeRz);
  pushTri(pos, nrm, orx, ory, orz, ridgeRx, ridgeRy, ridgeRz, rrx, rry, rrz);
  pushTri(pos, nrm, olx, oly, olz, eaveLx, eaveLy, eaveLz, eaveRx, eaveRy, eaveRz);
  pushTri(pos, nrm, olx, oly, olz, eaveRx, eaveRy, eaveRz, orx, ory, orz);
  pushTri(pos, nrm, rlx, rly, rlz, rrx, rry, rrz, ridgeRx, ridgeRy, ridgeRz);
  pushTri(pos, nrm, rlx, rly, rlz, ridgeRx, ridgeRy, ridgeRz, ridgeLx, ridgeLy, ridgeLz);
  return geoFrom(pos, nrm);
}

export function pitchedRoof(
  w: number,
  d: number,
  h: number,
  y: number,
  roofMat: THREE.Material,
  wallMat?: THREE.Material,
): THREE.Group {
  const g = new THREE.Group();
  const over = 0.22;
  const hw = w / 2 + over;
  const hd = d / 2 + over;
  const yEave = y;
  const yRidge = y + h;
  const thick = 0.09;

  const south = slopeFace(-hw, yEave, hd, hw, yEave, hd, hw, yRidge, 0, -hw, yRidge, 0, thick);
  const north = slopeFace(hw, yEave, -hd, -hw, yEave, -hd, -hw, yRidge, 0, hw, yRidge, 0, thick);
  g.add(mesh(south, roofMat), mesh(north, roofMat));

  const ridge = mesh(new THREE.CylinderGeometry(0.07, 0.07, w + over * 2, 8), roofMat);
  ridge.rotation.z = Math.PI / 2;
  ridge.position.set(0, yRidge + 0.02, 0);
  g.add(ridge);

  if (wallMat) {
    const gw = w / 2;
    const gd = d / 2;
    const pos: number[] = [];
    const nrm: number[] = [];
    pushTri(pos, nrm, gw, yEave, -gd, gw, yEave, gd, gw, yRidge, 0);
    pushTri(pos, nrm, -gw, yEave, gd, -gw, yEave, -gd, -gw, yRidge, 0);
    g.add(mesh(geoFrom(pos, nrm), wallMat));
  }
  return g;
}

export function dormer(
  x: number,
  roofY: number,
  roofH: number,
  wallDepth: number,
  wall: THREE.Material,
  roof: THREE.Material,
): THREE.Group {
  const g = new THREE.Group();
  const hd = wallDepth / 2 + 0.22;
  const z = Math.min(0.55, hd * 0.42);
  const yOn = roofY + roofH * (1 - z / hd);
  const bodyH = 0.55;
  const body = mesh(rbox(0.78, bodyH, 0.55, 0.06), wall);
  body.position.set(x, yOn - 0.08, z);
  g.add(body);
  const cap = pitchedRoof(0.9, 0.7, 0.42, yOn + bodyH * 0.35, roof, wall);
  cap.position.x = x;
  cap.position.z = z;
  g.add(cap);
  g.add(archWindow(x, yOn + 0.12, z + 0.3, false, 0.28, 0.32));
  return g;
}

export function timber(w: number, y: number, d: number): THREE.Mesh {
  const m = mesh(rbox(w + 0.1, 0.12, d + 0.1, 0.03, 1), wood);
  m.position.y = y;
  return m;
}

export function plinth(w: number, d: number): THREE.Mesh {
  const m = mesh(rbox(w + 0.32, 0.3, d + 0.32, 0.08), cream);
  m.position.y = 0.15;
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
    const col = mesh(rbox(0.26, h, 0.26, 0.05, 1), mat);
    col.position.set(x, y0 + h / 2, z);
    g.add(col);
  }
  return g;
}

export function chimney(x: number, y: number, z: number): THREE.Group {
  const g = new THREE.Group();
  const body = mesh(new THREE.CylinderGeometry(0.2, 0.22, 1.25, 10), peach);
  body.position.set(x, y, z);
  const cap = mesh(new THREE.CylinderGeometry(0.28, 0.26, 0.12, 10), coralDeep);
  cap.position.set(x, y + 0.66, z);
  const pot = mesh(new THREE.CylinderGeometry(0.07, 0.08, 0.2, 8), coral);
  pot.position.set(x, y + 0.82, z);
  g.add(body, cap, pot);
  return g;
}

export function woodDoor(x: number, y: number, z: number, w = 0.58, h = 1.22): THREE.Group {
  const g = new THREE.Group();
  const door = mesh(rbox(w, h, 0.1, 0.04, 1), wood);
  door.position.set(x, y, z);
  const arch = mesh(new THREE.CylinderGeometry(w / 2, w / 2, 0.1, 14, 1, false, 0, Math.PI), wood);
  arch.rotation.z = Math.PI / 2;
  arch.rotation.y = Math.PI / 2;
  arch.position.set(x, y + h / 2, z);
  const panel = mesh(rbox(w * 0.52, h * 0.36, 0.04, 0.03, 1), lamb(P.peach));
  panel.position.set(x, y - 0.12, z + 0.06);
  const knob = mesh(new THREE.SphereGeometry(0.045, 10, 8), coral);
  knob.position.set(x + w * 0.28, y - 0.05, z + 0.08);
  g.add(door, arch, panel, knob);
  return g;
}

export function archWindow(x: number, y: number, z: number, flip = false, w = 0.42, h = 0.55): THREE.Group {
  const g = new THREE.Group();
  const zOff = flip ? -0.04 : 0.04;
  const fr = mesh(rbox(w + 0.14, h + 0.16, 0.08, 0.03, 1), frame);
  fr.position.set(x, y, z + zOff);
  const pane = new THREE.Mesh(new THREE.BoxGeometry(w, h, 0.045), windowNight);
  pane.position.set(x, y, z + zOff * 1.5);
  const v = mesh(new THREE.BoxGeometry(0.045, h, 0.06), frame);
  v.position.set(x, y, z + zOff * 1.85);
  const hbar = mesh(new THREE.BoxGeometry(w, 0.045, 0.06), frame);
  hbar.position.set(x, y, z + zOff * 1.85);
  const cap = mesh(new THREE.CylinderGeometry(w / 2 + 0.07, w / 2 + 0.07, 0.08, 12, 1, false, 0, Math.PI), frame);
  cap.rotation.z = Math.PI / 2;
  cap.rotation.y = flip ? -Math.PI / 2 : Math.PI / 2;
  cap.position.set(x, y + h / 2 + 0.04, z + zOff);
  const sill = mesh(rbox(w + 0.22, 0.07, 0.16, 0.03, 1), cream);
  sill.position.set(x, y - h / 2 - 0.06, z + zOff * 2.2);
  g.add(fr, pane, v, hbar, cap, sill);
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
    const m = mesh(rbox(0.32, 0.4, 0.32, 0.05, 1), mat);
    m.position.set(x, y, z);
    g.add(m);
  }
  return g;
}

export function bannerAt(x: number, y: number, z: number, color: number = P.banner): THREE.Group {
  const g = new THREE.Group();
  const pole = mesh(new THREE.CylinderGeometry(0.035, 0.04, 1.65, 8), wood);
  pole.position.set(x, y, z);
  const flag = mesh(rbox(0.7, 0.95, 0.05, 0.02, 1), lamb(color));
  flag.position.set(x + 0.38, y + 0.28, z);
  const tip = mesh(rbox(0.7, 0.12, 0.06, 0.02, 1), cream);
  tip.position.set(x + 0.38, y + 0.72, z);
  g.add(pole, flag, tip);
  return g;
}

export function flowerBox(x: number, y: number, z: number): THREE.Group {
  const g = new THREE.Group();
  const box = mesh(rbox(0.78, 0.26, 0.36, 0.06), cream);
  box.position.set(x, y, z);
  const bloom = mesh(new THREE.SphereGeometry(0.16, 8, 6), flower);
  bloom.position.set(x, y + 0.22, z);
  const bloom2 = bloom.clone();
  bloom2.position.x = x + 0.16;
  bloom2.scale.setScalar(0.75);
  g.add(box, bloom, bloom2);
  return g;
}

export function pot(x: number, y: number, z: number, seed = 0): THREE.Group {
  const g = new THREE.Group();
  const body = mesh(new THREE.CylinderGeometry(0.11, 0.15, 0.22, 10), lamb(seed > 0.5 ? P.coral : P.peach));
  body.position.set(x, y, z);
  const bloom = mesh(new THREE.SphereGeometry(0.1, 8, 6), flower);
  bloom.position.set(x, y + 0.16, z);
  g.add(body, bloom);
  return g;
}

export function barrelGeo(): THREE.LatheGeometry {
  const pts = [
    new THREE.Vector2(0.16, -0.26),
    new THREE.Vector2(0.2, -0.22),
    new THREE.Vector2(0.24, -0.08),
    new THREE.Vector2(0.25, 0),
    new THREE.Vector2(0.24, 0.08),
    new THREE.Vector2(0.2, 0.22),
    new THREE.Vector2(0.16, 0.26),
  ];
  return new THREE.LatheGeometry(pts, 12);
}

export function wallColor(seed: number): number {
  const pal = [P.tan, P.peach, 0xe8c4a0, 0xf0d0b0, 0xd9b08c, 0xead4bc];
  return pal[Math.floor(seed * pal.length) % pal.length]!;
}

export function roofColor(seed: number): number {
  return seed > 0.55 ? P.coral : seed > 0.28 ? P.teal : seed > 0.12 ? P.coralDeep : P.tealDeep;
}
