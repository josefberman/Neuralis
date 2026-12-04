import * as THREE from "three";
import { MAP_HEIGHT, MAP_WIDTH, TILE_SIZE, occupiedTiles, terrainAt, type Place, type TownMap } from "@neuralis/shared";
import { faceRoad, villageHouse } from "./buildings.js";
import { barrelGeo, hash, merlons, mesh, pot, rbox } from "./kit.js";
import { P, lamb } from "./palette.js";

export function decorateVillage(map: TownMap, places: Place[]): THREE.Group {
  const g = new THREE.Group();
  g.add(fillStreets(map, places));
  g.add(townWalls(map));
  g.add(market());
  g.add(hedgesAndBeds(map, places));
  return g;
}

function fillStreets(map: TownMap, places: Place[]): THREE.Group {
  const g = new THREE.Group();
  const occ = occupiedTiles(places);
  for (let y = 3; y <= 15; y++) {
    for (let x = 3; x <= 15; x++) {
      if (map.tiles[y * map.width + x] !== "grass") continue;
      if (occ.has(`${x},${y}`)) continue;
      const seed = hash(x * 13.7 + y * 8.1);
      const wall = [P.tan, P.peach, 0xe8c4a0, 0xf0d0b0, 0xdbb892, 0xead4bc][Math.floor(seed * 6) % 6]!;
      if (besidePaved(map, x, y)) {
        const house = villageHouse(seed, wall, seed > 0.48 ? 3 : 2);
        house.position.set((x + 0.5) * TILE_SIZE, 0, (y + 0.5) * TILE_SIZE);
        house.rotation.y = faceRoad(map, x, y);
        g.add(house);
        continue;
      }
      if (seed > 0.42) {
        const house = villageHouse(seed * 0.9, wall, 2);
        house.position.set((x + 0.5) * TILE_SIZE, 0, (y + 0.5) * TILE_SIZE);
        house.rotation.y = faceRoad(map, x, y);
        g.add(house);
      }
    }
  }
  return g;
}

function townWalls(map: TownMap): THREE.Group {
  const g = new THREE.Group();
  const wallMat = lamb(P.tan);
  const peach = lamb(P.peach);
  const cream = lamb(P.cream);
  const segs: { x: number; z: number; ry: number }[] = [];
  const edge = 2;
  for (let i = 3; i <= 15; i++) {
    if (terrainAt(map, i, edge) === "road") {
      g.add(gateAt((i + 0.5) * TILE_SIZE, (edge + 0.5) * TILE_SIZE, 0));
    } else {
      segs.push({ x: (i + 0.5) * TILE_SIZE, z: (edge + 0.5) * TILE_SIZE, ry: 0 });
    }
    if (terrainAt(map, i, MAP_HEIGHT - 1 - edge) === "road") {
      g.add(gateAt((i + 0.5) * TILE_SIZE, (MAP_HEIGHT - 0.5 - edge) * TILE_SIZE, Math.PI));
    } else {
      segs.push({ x: (i + 0.5) * TILE_SIZE, z: (MAP_HEIGHT - 0.5 - edge) * TILE_SIZE, ry: 0 });
    }
    if (terrainAt(map, edge, i) === "road") {
      g.add(gateAt((edge + 0.5) * TILE_SIZE, (i + 0.5) * TILE_SIZE, Math.PI / 2));
    } else {
      segs.push({ x: (edge + 0.5) * TILE_SIZE, z: (i + 0.5) * TILE_SIZE, ry: Math.PI / 2 });
    }
    if (terrainAt(map, MAP_WIDTH - 1 - edge, i) === "road") {
      g.add(gateAt((MAP_WIDTH - 0.5 - edge) * TILE_SIZE, (i + 0.5) * TILE_SIZE, -Math.PI / 2));
    } else {
      segs.push({ x: (MAP_WIDTH - 0.5 - edge) * TILE_SIZE, z: (i + 0.5) * TILE_SIZE, ry: Math.PI / 2 });
    }
  }
  const dummy = new THREE.Object3D();
  const wall = new THREE.InstancedMesh(new THREE.BoxGeometry(TILE_SIZE * 0.98, 3.15, 0.7), wallMat, segs.length);
  const cap = new THREE.InstancedMesh(new THREE.BoxGeometry(TILE_SIZE * 0.98, 0.24, 0.88), cream, segs.length);
  wall.castShadow = true;
  const merlonPts: { x: number; z: number }[] = [];
  segs.forEach((s, i) => {
    dummy.position.set(s.x, 1.58, s.z);
    dummy.rotation.set(0, s.ry, 0);
    dummy.scale.set(1, 1, 1);
    dummy.updateMatrix();
    wall.setMatrixAt(i, dummy.matrix);
    dummy.position.y = 3.22;
    dummy.updateMatrix();
    cap.setMatrixAt(i, dummy.matrix);
    const alongX = s.ry === 0 || s.ry === Math.PI ? 1.2 : 0;
    const alongZ = s.ry === 0 || s.ry === Math.PI ? 0 : 1.2;
    merlonPts.push({ x: s.x - alongX, z: s.z - alongZ });
    merlonPts.push({ x: s.x + alongX, z: s.z + alongZ });
  });
  const merlonInst = new THREE.InstancedMesh(new THREE.BoxGeometry(0.32, 0.4, 0.32), peach, merlonPts.length);
  merlonPts.forEach((p, i) => {
    dummy.position.set(p.x, 3.52, p.z);
    dummy.rotation.set(0, 0, 0);
    dummy.scale.set(1, 1, 1);
    dummy.updateMatrix();
    merlonInst.setMatrixAt(i, dummy.matrix);
  });
  merlonInst.castShadow = true;
  g.add(wall, cap, merlonInst);

  for (const [tx, ty] of [
    [2, 2],
    [2, 16],
    [16, 2],
    [16, 16],
  ] as const) {
    const x = (tx + 0.5) * TILE_SIZE;
    const z = (ty + 0.5) * TILE_SIZE;
    const tower = mesh(rbox(2.55, 6.2, 2.55, 0.14), peach);
    tower.position.set(x, 3.1, z);
    g.add(tower);
    const band = mesh(new THREE.BoxGeometry(2.75, 0.2, 2.75), lamb(P.cream));
    band.position.set(x, 5.85, z);
    g.add(band);
    const merlon = merlons(6.3, 1.1, peach, 0.5);
    merlon.position.set(x, 0, z);
    g.add(merlon);
    const capRoof = mesh(new THREE.ConeGeometry(1.35, 1.15, 4), lamb(P.coral));
    capRoof.position.set(x, 7.05, z);
    capRoof.rotation.y = Math.PI / 4;
    g.add(capRoof);
  }
  return g;
}

function gateAt(x: number, z: number, ry: number): THREE.Group {
  const g = new THREE.Group();
  g.position.set(x, 0, z);
  g.rotation.y = ry;
  const wall = lamb(P.tan);
  const peach = lamb(P.peach);
  const left = mesh(new THREE.CylinderGeometry(0.48, 0.55, 4.2, 12), wall);
  left.position.set(-1.7, 2.1, 0);
  const right = left.clone();
  right.position.x = 1.7;
  const top = mesh(rbox(4.4, 0.85, 1.1, 0.1), wall);
  top.position.set(0, 4.15, 0);
  const voidMat = lamb(0x4a3a58);
  const opening = mesh(new THREE.BoxGeometry(2.4, 2.9, 1.2), voidMat);
  opening.position.set(0, 1.45, 0);
  const arch = mesh(new THREE.CylinderGeometry(1.55, 1.55, 1.05, 20, 1, false, 0, Math.PI), wall);
  arch.rotation.z = Math.PI / 2;
  arch.rotation.y = Math.PI / 2;
  arch.position.set(0, 3.05, 0);
  const band = mesh(new THREE.BoxGeometry(4.5, 0.18, 1.2), lamb(P.cream));
  band.position.set(0, 4.6, 0);
  g.add(left, right, opening, top, arch, band);
  g.add(merlons(4.95, 1.9, peach));
  const banner = mesh(new THREE.BoxGeometry(0.7, 1.1, 0.06), lamb(P.banner));
  banner.position.set(-2.15, 2.6, 0.55);
  const banner2 = banner.clone();
  banner2.position.x = 2.15;
  banner2.material = lamb(P.teal);
  g.add(banner, banner2);
  return g;
}

function market(): THREE.Group {
  const g = new THREE.Group();
  const z = 11.5 * TILE_SIZE - 1.15;
  for (let i = 0; i < 5; i++) {
    g.add(stallAt((8.2 + i * 0.55) * TILE_SIZE, z, i, 0));
  }
  return g;
}

function stallAt(x: number, z: number, i: number, ry: number): THREE.Group {
  const g = new THREE.Group();
  g.position.set(x, 0, z);
  g.rotation.y = ry;
  const wood = lamb(P.wood);
  const stripeA = i % 2 ? P.coral : P.teal;
  const counter = mesh(rbox(1.45, 0.62, 0.8, 0.08), wood);
  counter.position.y = 0.4;
  const awn = mesh(rbox(1.55, 0.08, 1.05, 0.03, 1), lamb(stripeA));
  awn.position.set(0, 1.32, 0.08);
  awn.rotation.x = -0.22;
  const stripe = mesh(rbox(1.55, 0.04, 1.05, 0.02, 1), lamb(P.cream));
  stripe.position.set(0, 1.38, 0.08);
  stripe.rotation.x = -0.22;
  const pole = mesh(new THREE.CylinderGeometry(0.04, 0.045, 1.2, 8), wood);
  pole.position.set(-0.62, 0.65, 0.38);
  const pole2 = pole.clone();
  pole2.position.x = 0.62;
  const crate = mesh(rbox(0.36, 0.32, 0.36, 0.05), lamb(P.peach));
  crate.position.set(0.22, 0.86, 0);
  const barrel = mesh(barrelGeo(), lamb(P.coralDeep));
  barrel.position.set(-0.38, 0.92, 0.05);
  g.add(counter, awn, stripe, pole, pole2, crate, barrel);
  g.add(pot(-0.55, 0.16, 0.48, i * 0.13));
  return g;
}

function hedgesAndBeds(map: TownMap, places: Place[]): THREE.Group {
  const g = new THREE.Group();
  const occ = occupiedTiles(places);
  const hedgeMat = lamb(P.jade);
  const hedges: { x: number; y: number; z: number; ry: number; sx: number }[] = [];
  const beds: { x: number; z: number }[] = [];
  for (let y = 4; y <= 14; y++) {
    for (let x = 4; x <= 14; x++) {
      if (map.tiles[y * map.width + x] !== "grass") continue;
      if (occ.has(`${x},${y}`)) continue;
      if (besidePaved(map, x, y)) continue;
      if (hash(x * 13.7 + y * 8.1) > 0.42) continue;
      const n = hash(x * 4.4 + y * 2.2);
      if (n > 0.42) continue;
      if (n > 0.22) {
        hedges.push({
          x: (x + 0.5) * TILE_SIZE,
          y: 0.42,
          z: (y + 0.5) * TILE_SIZE,
          ry: n > 0.32 ? Math.PI / 2 : 0,
          sx: 0.85 + n * 0.5,
        });
      } else {
        beds.push({ x: (x + 0.5) * TILE_SIZE, z: (y + 0.5) * TILE_SIZE });
      }
    }
  }
  const dummy = new THREE.Object3D();
  const hInst = new THREE.InstancedMesh(new THREE.CapsuleGeometry(0.28, 1.6, 4, 8), hedgeMat, Math.max(hedges.length, 1));
  hInst.castShadow = true;
  hedges.forEach((h, i) => {
    dummy.position.set(h.x, h.y, h.z);
    dummy.rotation.set(0, h.ry, Math.PI / 2);
    dummy.scale.set(1, h.sx, 1);
    dummy.updateMatrix();
    hInst.setMatrixAt(i, dummy.matrix);
  });
  if (hedges.length) g.add(hInst);
  const bedInst = new THREE.InstancedMesh(rbox(1.25, 0.24, 0.8, 0.06, 1), lamb(P.cream), Math.max(beds.length, 1));
  const flowerInst = new THREE.InstancedMesh(new THREE.SphereGeometry(0.22, 8, 6), lamb(P.flower), Math.max(beds.length, 1));
  beds.forEach((b, i) => {
    dummy.position.set(b.x, 0.14, b.z);
    dummy.rotation.set(0, 0, 0);
    dummy.scale.set(1, 1, 1);
    dummy.updateMatrix();
    bedInst.setMatrixAt(i, dummy.matrix);
    dummy.position.y = 0.32;
    dummy.updateMatrix();
    flowerInst.setMatrixAt(i, dummy.matrix);
    g.add(pot(b.x + 0.7, 0.16, b.z + 0.4, i * 0.17));
  });
  if (beds.length) g.add(bedInst, flowerInst);
  return g;
}

function besidePaved(map: TownMap, x: number, y: number): boolean {
  return (
    isPaved(terrainAt(map, x + 1, y)) ||
    isPaved(terrainAt(map, x - 1, y)) ||
    isPaved(terrainAt(map, x, y + 1)) ||
    isPaved(terrainAt(map, x, y - 1))
  );
}

function isPaved(t: string | null): boolean {
  return t === "road" || t === "plaza";
}
