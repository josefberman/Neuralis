import * as THREE from "three";
import {
  MAP_HEIGHT,
  MAP_WIDTH,
  TILE_SIZE,
  intersections,
  occupiedTiles,
  terrainAt,
  type Place,
  type TownMap,
} from "@neuralis/shared";
import { P, lamb } from "./palette.js";
import { type Atlas, std } from "./textures.js";
import { decorateVillage } from "./village.js";

export function buildTerrain(map: TownMap, places: Place[], atlas: Atlas): THREE.Group {
  const group = new THREE.Group();
  group.add(ground(map, atlas, places));
  group.add(roads(map, atlas));
  group.add(plaza(map, atlas));
  group.add(curbsAndWalks(map, atlas));
  group.add(fountain(map));
  group.add(trees(map, places));
  group.add(lamps());
  group.add(props(map, places));
  group.add(clouds());
  group.add(decorateVillage(map, places));
  return group;
}

function ground(map: TownMap, atlas: Atlas, places: Place[]): THREE.Mesh {
  const segs = map.width * 2;
  const geo = new THREE.PlaneGeometry(map.width * TILE_SIZE, map.height * TILE_SIZE, segs, segs);
  geo.rotateX(-Math.PI / 2);
  const pos = geo.attributes.position;
  if (!pos) throw new Error("missing position buffer");
  const occ = occupiedTiles(places);
  const colors = new Float32Array(pos.count * 3);
  const c = new THREE.Color();
  const cx = (map.width * TILE_SIZE) / 2;
  const cz = (map.height * TILE_SIZE) / 2;
  for (let i = 0; i < pos.count; i++) {
    const x = pos.getX(i);
    const z = pos.getZ(i);
    const wx = x + cx;
    const wz = z + cz;
    const n = hash(x * 0.21 + z * 0.17);
    const paved = underPavement(map, wx, wz);
    const h = paved ? -0.22 : (hash(x * 0.09 + z * 0.13) - 0.5) * 0.16;
    pos.setY(i, h);
    c.set(n > 0.62 ? 0x628a3a : n > 0.3 ? 0x567c34 : 0x7a6a42);
    const tx = Math.floor(wx / TILE_SIZE);
    const ty = Math.floor(wz / TILE_SIZE);
    if (occ.has(`${tx},${ty}`)) c.multiplyScalar(0.78);
    else if (paved) c.multiplyScalar(0.88);
    colors[i * 3] = c.r;
    colors[i * 3 + 1] = c.g;
    colors[i * 3 + 2] = c.b;
  }
  pos.needsUpdate = true;
  geo.computeVertexNormals();
  geo.setAttribute("color", new THREE.BufferAttribute(colors, 3));
  const mat = std(atlas.grass, 0xffffff);
  mat.vertexColors = true;
  mat.polygonOffset = true;
  mat.polygonOffsetFactor = 1;
  mat.polygonOffsetUnits = 1;
  const mesh = new THREE.Mesh(geo, mat);
  mesh.position.set((map.width * TILE_SIZE) / 2, 0, (map.height * TILE_SIZE) / 2);
  mesh.receiveShadow = true;
  return mesh;
}

function roads(map: TownMap, atlas: Atlas): THREE.Group {
  const g = new THREE.Group();
  const mat = std(atlas.asphalt, 0xd0d6de);
  const slabs: Xform[] = [];
  for (let y = 0; y < map.height; y++) {
    for (let x = 0; x < map.width; x++) {
      if (map.tiles[y * map.width + x] !== "road") continue;
      slabs.push({ x: (x + 0.5) * TILE_SIZE, y: 0.06, z: (y + 0.5) * TILE_SIZE });
    }
  }
  addInstanced(g, new THREE.BoxGeometry(TILE_SIZE * 0.98, 0.12, TILE_SIZE * 0.98), mat, slabs, { receive: true });
  return g;
}

function plaza(map: TownMap, atlas: Atlas): THREE.Group {
  const g = new THREE.Group();
  const mat = std(atlas.concrete, 0xd8dee6);
  const items: Xform[] = [];
  for (let y = 0; y < map.height; y++) {
    for (let x = 0; x < map.width; x++) {
      if (map.tiles[y * map.width + x] !== "plaza") continue;
      items.push({ x: (x + 0.5) * TILE_SIZE, y: 0.05, z: (y + 0.5) * TILE_SIZE });
    }
  }
  addInstanced(g, new THREE.BoxGeometry(TILE_SIZE * 1.02, 0.1, TILE_SIZE * 1.02), mat, items, { receive: true });
  return g;
}

function curbsAndWalks(map: TownMap, atlas: Atlas): THREE.Group {
  const g = new THREE.Group();
  const curbMat = std(atlas.concrete, P.cream);
  const walkMat = std(atlas.concrete, 0xf7f9fc);
  const curbH: Xform[] = [];
  const curbV: Xform[] = [];
  const walkH: Xform[] = [];
  const walkV: Xform[] = [];

  for (let y = 0; y < map.height; y++) {
    for (let x = 0; x < map.width; x++) {
      if (map.tiles[y * map.width + x] !== "road") continue;
      const px = (x + 0.5) * TILE_SIZE;
      const pz = (y + 0.5) * TILE_SIZE;
      const neigh = [
        { dx: 0, dy: -1, axis: "h" as const, sign: -1 },
        { dx: 0, dy: 1, axis: "h" as const, sign: 1 },
        { dx: -1, dy: 0, axis: "v" as const, sign: -1 },
        { dx: 1, dy: 0, axis: "v" as const, sign: 1 },
      ];
      for (const n of neigh) {
        const tx = x + n.dx;
        const ty = y + n.dy;
        if (tx < 0 || ty < 0 || tx >= map.width || ty >= map.height) continue;
        if (map.tiles[ty * map.width + tx] !== "grass") continue;
        if (n.axis === "h") {
          curbH.push({ x: px, y: 0.16, z: pz + n.sign * TILE_SIZE * 0.47 });
          walkH.push({ x: px, y: 0.12, z: pz + n.sign * (TILE_SIZE * 0.47 + 0.38) });
        } else {
          curbV.push({ x: px + n.sign * TILE_SIZE * 0.47, y: 0.16, z: pz });
          walkV.push({ x: px + n.sign * (TILE_SIZE * 0.47 + 0.38), y: 0.12, z: pz });
        }
      }
    }
  }
  addInstanced(g, new THREE.BoxGeometry(TILE_SIZE, 0.16, 0.14), curbMat, curbH, { cast: true, receive: true });
  addInstanced(g, new THREE.BoxGeometry(0.14, 0.16, TILE_SIZE), curbMat, curbV, { cast: true, receive: true });
  addInstanced(g, new THREE.BoxGeometry(TILE_SIZE, 0.05, 0.55), walkMat, walkH, { receive: true });
  addInstanced(g, new THREE.BoxGeometry(0.55, 0.05, TILE_SIZE), walkMat, walkV, { receive: true });
  return g;
}

function fountain(map: TownMap): THREE.Group {
  const g = new THREE.Group();
  const stone = lamb(P.fountain);
  const water = lamb(P.water, { emissive: P.water, emissiveIntensity: 0.08 });
  const leaf = lamb(P.leaf);
  const leaf2 = lamb(P.leaf2);
  for (let y = 0; y < map.height; y++) {
    for (let x = 0; x < map.width; x++) {
      if (map.tiles[y * map.width + x] !== "water") continue;
      const px = (x + 0.5) * TILE_SIZE;
      const pz = (y + 0.5) * TILE_SIZE;
      const basin = new THREE.Mesh(new THREE.CylinderGeometry(2.65, 2.9, 0.7, 16), stone);
      basin.position.set(px, 0.38, pz);
      const rim = new THREE.Mesh(new THREE.TorusGeometry(2.55, 0.22, 8, 22), stone);
      rim.rotation.x = Math.PI / 2;
      rim.position.set(px, 0.7, pz);
      const pool = new THREE.Mesh(new THREE.CylinderGeometry(2.15, 2.15, 0.16, 16), water);
      pool.position.set(px, 0.62, pz);
      const inner = new THREE.Mesh(new THREE.CylinderGeometry(1.05, 1.25, 0.85, 12), stone);
      inner.position.set(px, 0.88, pz);
      const midPool = new THREE.Mesh(new THREE.CylinderGeometry(0.82, 0.82, 0.1, 12), water);
      midPool.position.set(px, 1.28, pz);
      const trunk = new THREE.Mesh(new THREE.BoxGeometry(0.38, 1.45, 0.38), lamb(P.trunk));
      trunk.position.set(px, 1.55, pz);
      const cap = new THREE.Mesh(new THREE.CylinderGeometry(0.22, 0.32, 0.28, 10), stone);
      cap.position.set(px, 2.3, pz);
      basin.castShadow = true;
      inner.castShadow = true;
      trunk.castShadow = true;
      g.add(basin, rim, pool, inner, midPool, trunk, cap);
      const cubes: Xform[] = [];
      const splash: Xform[] = [];
      for (let i = 0; i < 48; i++) {
        const a = hash(i * 3.1 + x) * Math.PI * 2;
        const r = 0.15 + hash(i * 7.7) * 1.35;
        const yy = 1.7 + hash(i * 2.2) * 2.1;
        cubes.push({
          x: px + Math.cos(a) * r,
          y: yy,
          z: pz + Math.sin(a) * r,
          ry: a,
          sx: 0.75 + hash(i) * 0.8,
          sy: 0.75 + hash(i + 1) * 0.8,
          sz: 0.75 + hash(i + 2) * 0.8,
        });
      }
      for (let i = 0; i < 28; i++) {
        const a = hash(i * 5.5) * Math.PI * 2;
        splash.push({
          x: px + Math.cos(a) * (0.25 + hash(i) * 1.7),
          y: 0.95 + hash(i * 3) * 2.1,
          z: pz + Math.sin(a) * (0.25 + hash(i + 2) * 1.7),
          sx: 0.45 + hash(i) * 0.4,
          sy: 0.45 + hash(i + 1) * 0.5,
          sz: 0.45 + hash(i + 2) * 0.4,
        });
      }
      addInstanced(
        g,
        new THREE.BoxGeometry(0.42, 0.42, 0.42),
        leaf,
        cubes.filter((_, i) => i % 2 === 0),
        { cast: true },
      );
      addInstanced(
        g,
        new THREE.BoxGeometry(0.42, 0.42, 0.42),
        leaf2,
        cubes.filter((_, i) => i % 2 === 1),
        { cast: true },
      );
          addInstanced(g, new THREE.BoxGeometry(0.32, 0.32, 0.32), water, splash);
    }
  }
  return g;
}

function trees(map: TownMap, places: Place[]): THREE.Group {
  const g = new THREE.Group();
  const occ = occupiedTiles(places);
  const trunkMat = lamb(P.trunk);
  const leafA = lamb(P.leaf);
  const leafB = lamb(P.leaf2);
  const dummy = new THREE.Object3D();
  const spots: { x: number; z: number; s: number; r: number }[] = [];

  for (let y = 0; y < MAP_HEIGHT; y++) {
    for (let x = 0; x < MAP_WIDTH; x++) {
      if (map.tiles[y * map.width + x] !== "grass") continue;
      if (occ.has(`${x},${y}`)) continue;
      const edge = x <= 2 || y <= 2 || x >= MAP_WIDTH - 3 || y >= MAP_HEIGHT - 3;
      if (!edge) continue;
      const n = hash(x * 13.1 + y * 7.7);
      if (n < 0.22) continue;
      spots.push({
        x: (x + 0.5) * TILE_SIZE + (n - 0.5) * 1.1,
        z: (y + 0.5) * TILE_SIZE + (hash(y - x) - 0.5) * 1.1,
        s: 0.85 + hash(x + y * 3) * 0.55,
        r: hash(x * 2.2) * Math.PI * 2,
      });
    }
  }

  const trunkInst = new THREE.InstancedMesh(new THREE.BoxGeometry(0.28, 1.1, 0.28), trunkMat, spots.length);
  const leafItems: Xform[] = [];
  spots.forEach((p, i) => {
    dummy.position.set(p.x, 0.55 * p.s, p.z);
    dummy.scale.set(p.s, p.s, p.s);
    dummy.rotation.set(0, p.r, 0);
    dummy.updateMatrix();
    trunkInst.setMatrixAt(i, dummy.matrix);
    for (let k = 0; k < 7; k++) {
      const a = k * 0.9 + p.r;
      const rr = 0.15 + (k % 3) * 0.18;
      leafItems.push({
        x: p.x + Math.cos(a) * rr * p.s,
        y: (1.15 + (k % 4) * 0.28) * p.s,
        z: p.z + Math.sin(a) * rr * p.s,
        ry: a,
        sx: p.s * (0.7 + (k % 3) * 0.15),
        sy: p.s * (0.7 + (k % 2) * 0.2),
        sz: p.s * (0.7 + (k % 3) * 0.15),
      });
    }
  });
  trunkInst.castShadow = true;
  g.add(trunkInst);
  addInstanced(g, new THREE.BoxGeometry(0.7, 0.7, 0.7), leafA, leafItems.filter((_, i) => i % 2 === 0), { cast: true });
  addInstanced(g, new THREE.BoxGeometry(0.7, 0.7, 0.7), leafB, leafItems.filter((_, i) => i % 2 === 1), { cast: true });
  return g;
}

function lamps(): THREE.Group {
  const g = new THREE.Group();
  const poleMat = lamb(P.teal);
  const bulbMat = lamb(0xffe7a8, { emissive: 0xffcc66, emissiveIntensity: 0.2 });
  const spots: { x: number; z: number; lit: boolean }[] = [];
  for (const t of intersections()) {
    spots.push({
      x: (t.x + 0.5) * TILE_SIZE + 1.45,
      z: (t.y + 0.5) * TILE_SIZE + 1.45,
      lit: (t.x === 7 || t.x === 11) && (t.y === 3 || t.y === 7 || t.y === 11 || t.y === 15),
    });
  }
  for (const axis of [3, 7, 11, 15]) {
    for (const mid of [5, 9, 13]) {
      spots.push({
        x: (axis + 0.5) * TILE_SIZE - 1.4,
        z: (mid + 0.5) * TILE_SIZE,
        lit: false,
      });
    }
  }
  for (const t of spots) {
    const pole = new THREE.Mesh(new THREE.CylinderGeometry(0.08, 0.12, 2.8, 8), poleMat);
    pole.position.set(t.x, 1.4, t.z);
    pole.castShadow = true;
    const arm = new THREE.Mesh(new THREE.BoxGeometry(0.5, 0.08, 0.08), poleMat);
    arm.position.set(t.x + 0.18, 2.7, t.z);
    const head = new THREE.Mesh(new THREE.BoxGeometry(0.38, 0.42, 0.38), lamb(P.cream));
    head.position.set(t.x, 2.72, t.z);
    const bulb = new THREE.Mesh(new THREE.BoxGeometry(0.24, 0.24, 0.24), bulbMat);
    bulb.position.set(t.x, 2.48, t.z);
    bulb.userData.lamp = bulbMat;
    g.add(pole, arm, head, bulb);
    if (t.lit) {
      const light = new THREE.PointLight(0xffcc77, 0, 11, 1.8);
      light.position.set(t.x, 2.35, t.z);
      light.userData.lampLight = true;
      g.add(light);
    }
  }
  return g;
}

function props(map: TownMap, places: Place[]): THREE.Group {
  const g = new THREE.Group();
  const wood = lamb(P.wood);
  const barrelMat = lamb(P.coralDeep);
  const wheelMat = lamb(P.navy);

  const occ = occupiedTiles(places);
  for (let y = 0; y < map.height; y++) {
    for (let x = 0; x < map.width; x++) {
      if (map.tiles[y * map.width + x] !== "grass") continue;
      const n = hash(x * 19.7 + y * 5.3);
      if (n < 0.78) continue;
      const nearRoad =
        map.tiles[y * map.width + Math.max(0, x - 1)] === "road" ||
        map.tiles[y * map.width + Math.min(map.width - 1, x + 1)] === "road";
      if (!nearRoad || occ.has(`${x},${y}`)) continue;
      const px = (x + 0.5) * TILE_SIZE;
      const pz = (y + 0.5) * TILE_SIZE;
      const rot = n > 0.95 ? Math.PI / 2 : 0;
      const bed = new THREE.Mesh(new THREE.BoxGeometry(1.35, 0.42, 0.72), wood);
      bed.position.set(px, 0.42, pz);
      bed.rotation.y = rot;
      bed.castShadow = true;
      const wheelGeo = new THREE.CylinderGeometry(0.22, 0.22, 0.1, 10);
      const wheels: THREE.Mesh[] = [];
      for (const [ox, oz] of [
        [-0.48, -0.32],
        [0.48, -0.32],
        [-0.48, 0.32],
        [0.48, 0.32],
      ] as const) {
        const wheel = new THREE.Mesh(wheelGeo, wheelMat);
        wheel.rotation.z = Math.PI / 2;
        if (rot) {
          wheel.position.set(px + oz, 0.22, pz + ox);
          wheel.rotation.y = Math.PI / 2;
        } else {
          wheel.position.set(px + ox, 0.22, pz + oz);
        }
        wheels.push(wheel);
      }
      g.add(bed, ...wheels);
    }
  }

  const barrelGeo = new THREE.CylinderGeometry(0.2, 0.22, 0.48, 10);
  const crateGeo = new THREE.BoxGeometry(0.42, 0.38, 0.42);
  for (let y = 4; y <= 14; y += 2) {
    for (const axis of [3, 7, 11, 15]) {
      if (hash(axis * 5 + y) < 0.55) continue;
      const px = (axis + 0.5) * TILE_SIZE + 1.55;
      const pz = (y + 0.5) * TILE_SIZE;
      const b = new THREE.Mesh(barrelGeo, barrelMat);
      b.position.set(px, 0.26, pz);
      b.castShadow = true;
      const crate = new THREE.Mesh(crateGeo, wood);
      crate.position.set(px + 0.4, 0.22, pz + 0.35);
      crate.castShadow = true;
      g.add(b, crate);
    }
  }
  for (const place of places) {
    if (place.kind !== "workshop" && place.kind !== "cafe") continue;
    const px = (place.tile.x + 0.5) * TILE_SIZE;
    const pz = (place.tile.y + 0.5) * TILE_SIZE;
    for (let i = 0; i < 3; i++) {
      const b = new THREE.Mesh(barrelGeo, i % 2 ? barrelMat : wood);
      b.position.set(px + 1.65 + i * 0.18, 0.26, pz + 1.3 - i * 0.12);
      b.castShadow = true;
      g.add(b);
    }
  }

  for (const place of places.filter((p) => p.kind === "house")) {
    if (hash(place.tile.x * 9 + place.tile.y) < 0.5) continue;
    const px = (place.tile.x + 0.5) * TILE_SIZE;
    const pz = (place.tile.y + 0.5) * TILE_SIZE;
    const fence = new THREE.Mesh(new THREE.BoxGeometry(1.5, 0.5, 0.08), wood);
    fence.position.set(px + 1.35, 0.32, pz);
    fence.rotation.y = Math.PI / 2;
    fence.castShadow = true;
    g.add(fence);
  }

  const benchGeo = new THREE.BoxGeometry(1.5, 0.12, 0.4);
  const backGeo = new THREE.BoxGeometry(1.5, 0.38, 0.08);
  for (const axis of [3, 7, 11, 15]) {
    for (const y of [5, 9, 13]) {
      if (hash(axis * 9 + y) < 0.35) continue;
      const px = (axis + 0.5) * TILE_SIZE + 1.7;
      const pz = (y + 0.5) * TILE_SIZE + 0.6;
      const seat = new THREE.Mesh(benchGeo, wood);
      seat.position.set(px, 0.42, pz);
      seat.castShadow = true;
      const back = new THREE.Mesh(backGeo, wood);
      back.position.set(px, 0.64, pz - 0.16);
      g.add(seat, back);
    }
  }
  const potGeo = new THREE.CylinderGeometry(0.12, 0.16, 0.22, 8);
  const bloomGeo = new THREE.BoxGeometry(0.14, 0.12, 0.14);
  const potMat = lamb(P.peach);
  const bloomMat = lamb(P.flower);
  for (let i = 0; i < 18; i++) {
    const px = 8 * TILE_SIZE + hash(i * 3.3) * 12;
    const pz = 8 * TILE_SIZE + hash(i * 7.1) * 12;
    const pot = new THREE.Mesh(potGeo, potMat);
    pot.position.set(px, 0.16, pz);
    const bloom = new THREE.Mesh(bloomGeo, bloomMat);
    bloom.position.set(px, 0.32, pz);
    g.add(pot, bloom);
  }

  for (const place of places.filter((p) => p.kind === "library" || p.kind === "town_hall")) {
    const px = (place.tile.x + 0.5) * TILE_SIZE;
    const pz = (place.tile.y + 0.5) * TILE_SIZE;
    const pole = new THREE.Mesh(new THREE.BoxGeometry(0.06, 1.6, 0.06), lamb(P.wood));
    pole.position.set(px - 1.7, 0.9, pz + 1.5);
    const flag = new THREE.Mesh(new THREE.BoxGeometry(0.7, 0.45, 0.04), lamb(P.banner));
    flag.position.set(px - 1.38, 1.45, pz + 1.5);
    g.add(pole, flag);
  }

  return g;
}

function clouds(): THREE.Group {
  const g = new THREE.Group();
  const mat = lamb(P.cloud);
  const puffs: Xform[] = [];
  for (let i = 0; i < 12; i++) {
    const a = (i / 12) * Math.PI * 2 + 0.2;
    const r = 58 + hash(i * 4) * 14;
    const x = 38 + Math.cos(a) * r;
    const z = 38 + Math.sin(a) * r;
    const y = 22 + hash(i * 9) * 7;
    const s = 4.4 + hash(i * 2) * 2.6;
    puffs.push({ x, y, z, sx: s, sy: s * 0.45, sz: s * 0.8, ry: a });
    puffs.push({ x: x + 2.4, y: y + 0.55, z: z + 0.4, sx: s * 0.72, sy: s * 0.38, sz: s * 0.58 });
    puffs.push({ x: x - 1.9, y: y + 0.2, z: z - 0.5, sx: s * 0.52, sy: s * 0.32, sz: s * 0.46 });
  }
  addInstanced(g, new THREE.SphereGeometry(1, 8, 6), mat, puffs);
  return g;
}

export function setLamps(root: THREE.Object3D, night: boolean): void {
  root.traverse((obj) => {
    const mat = obj.userData.lamp as THREE.MeshLambertMaterial | undefined;
    if (mat) mat.emissiveIntensity = night ? 2.2 : 0.15;
    if (obj.userData.lampLight && obj instanceof THREE.PointLight) {
      obj.intensity = night ? 1.8 : 0;
    }
  });
}

type Xform = {
  x: number;
  y: number;
  z: number;
  rx?: number;
  ry?: number;
  rz?: number;
  sx?: number;
  sy?: number;
  sz?: number;
};

function addInstanced(
  group: THREE.Group,
  geo: THREE.BufferGeometry,
  mat: THREE.Material,
  items: Xform[],
  opts?: { cast?: boolean; receive?: boolean },
): void {
  if (!items.length) return;
  const mesh = new THREE.InstancedMesh(geo, mat, items.length);
  mesh.castShadow = opts?.cast ?? false;
  mesh.receiveShadow = opts?.receive ?? false;
  const dummy = new THREE.Object3D();
  items.forEach((it, i) => {
    dummy.position.set(it.x, it.y, it.z);
    dummy.rotation.set(it.rx ?? 0, it.ry ?? 0, it.rz ?? 0);
    dummy.scale.set(it.sx ?? 1, it.sy ?? 1, it.sz ?? 1);
    dummy.updateMatrix();
    mesh.setMatrixAt(i, dummy.matrix);
  });
  mesh.instanceMatrix.needsUpdate = true;
  group.add(mesh);
}

function isPaved(t: string | null): boolean {
  return t === "road" || t === "plaza" || t === "water";
}

function underPavement(map: TownMap, wx: number, wz: number): boolean {
  const tx = Math.floor(wx / TILE_SIZE);
  const ty = Math.floor(wz / TILE_SIZE);
  for (let dy = -1; dy <= 1; dy++) {
    for (let dx = -1; dx <= 1; dx++) {
      if (isPaved(terrainAt(map, tx + dx, ty + dy))) return true;
    }
  }
  const pad = TILE_SIZE * 0.6;
  for (const ox of [-pad, 0, pad]) {
    for (const oz of [-pad, 0, pad]) {
      if (isPaved(terrainAt(map, Math.floor((wx + ox) / TILE_SIZE), Math.floor((wz + oz) / TILE_SIZE)))) {
        return true;
      }
    }
  }
  return false;
}

function hash(n: number): number {
  const s = Math.sin(n * 12.9898) * 43758.5453;
  return s - Math.floor(s);
}
