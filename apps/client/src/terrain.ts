import * as THREE from "three";
import {
  MAP_HEIGHT,
  MAP_WIDTH,
  ROAD_AXES,
  TILE_SIZE,
  intersections,
  occupiedTiles,
  type Place,
  type TownMap,
} from "@neuralis/shared";
import { type Atlas, std } from "./textures.js";

export function buildTerrain(map: TownMap, places: Place[], atlas: Atlas): THREE.Group {
  const group = new THREE.Group();
  group.add(ground(map, atlas, places));
  group.add(roads(map, atlas));
  group.add(plaza(map, atlas));
  group.add(curbsAndWalks(map, atlas));
  group.add(crosswalks(map));
  group.add(lots(places, atlas));
  group.add(fountain(map, atlas));
  group.add(trees(map, places, atlas));
  group.add(lamps(atlas));
  group.add(props(map, places, atlas));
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
    const n = hash(x * 0.21 + z * 0.17);
    const h = (hash(x * 0.09 + z * 0.13) - 0.5) * 0.34;
    pos.setY(i, h);
    const dirt = hash(x * 0.04 + z * 0.05);
    if (dirt > 0.72) c.set(0x9a8454);
    else c.set(n > 0.55 ? 0x8fbc58 : n > 0.3 ? 0x6fa040 : 0x5a8a32);
    const tx = Math.floor((x + cx) / TILE_SIZE);
    const ty = Math.floor((z + cz) / TILE_SIZE);
    if (occ.has(`${tx},${ty}`) || occ.has(`${tx - 1},${ty}`) || occ.has(`${tx},${ty - 1}`)) {
      c.multiplyScalar(0.84);
    }
    colors[i * 3] = c.r;
    colors[i * 3 + 1] = c.g;
    colors[i * 3 + 2] = c.b;
  }
  pos.needsUpdate = true;
  geo.computeVertexNormals();
  geo.setAttribute("color", new THREE.BufferAttribute(colors, 3));
  const mat = std(atlas.grass, 0xffffff, 0.95);
  mat.vertexColors = true;
  const mesh = new THREE.Mesh(geo, mat);
  mesh.position.set((map.width * TILE_SIZE) / 2, 0, (map.height * TILE_SIZE) / 2);
  mesh.receiveShadow = true;
  return mesh;
}

function roads(map: TownMap, atlas: Atlas): THREE.Group {
  const g = new THREE.Group();
  const mat = std(atlas.asphalt, 0xb0b0b2, 0.78, 0.04);
  const yellow = new THREE.MeshStandardMaterial({ color: 0xc9a227, roughness: 0.55 });
  const white = new THREE.MeshStandardMaterial({ color: 0xe8e4d4, roughness: 0.5 });
  const stain = new THREE.MeshStandardMaterial({ color: 0x3a342c, roughness: 0.95 });
  const roadGeo = new THREE.BoxGeometry(TILE_SIZE * 0.94, 0.07, TILE_SIZE * 0.94);
  const dashGeo = new THREE.BoxGeometry(0.16, 0.03, 1.15);
  const edgeGeo = new THREE.BoxGeometry(0.08, 0.025, TILE_SIZE * 0.9);
  const tireGeo = new THREE.BoxGeometry(0.55, 0.02, 1.4);

  const slabs: Xform[] = [];
  const dashes: Xform[] = [];
  const edges: Xform[] = [];
  const tires: Xform[] = [];

  for (let y = 0; y < map.height; y++) {
    for (let x = 0; x < map.width; x++) {
      if (map.tiles[y * map.width + x] !== "road") continue;
      const px = (x + 0.5) * TILE_SIZE;
      const pz = (y + 0.5) * TILE_SIZE;
      slabs.push({ x: px, y: 0.035, z: pz });

      const horiz = ROAD_AXES.includes(y as (typeof ROAD_AXES)[number]);
      const vert = ROAD_AXES.includes(x as (typeof ROAD_AXES)[number]);
      if (horiz && !vert && x % 2 === 0) dashes.push({ x: px, y: 0.08, z: pz, ry: Math.PI / 2 });
      if (vert && !horiz && y % 2 === 0) dashes.push({ x: px, y: 0.08, z: pz });
      if (horiz && !vert) {
        edges.push({ x: px, y: 0.075, z: pz - TILE_SIZE * 0.42, ry: Math.PI / 2 });
        edges.push({ x: px, y: 0.075, z: pz + TILE_SIZE * 0.42, ry: Math.PI / 2 });
      }
      if (vert && !horiz) {
        edges.push({ x: px - TILE_SIZE * 0.42, y: 0.075, z: pz });
        edges.push({ x: px + TILE_SIZE * 0.42, y: 0.075, z: pz });
      }
      const n = hash(x * 4.1 + y * 9.2);
      if (n > 0.82) {
        tires.push({
          x: px + (n - 0.9) * 1.4,
          y: 0.078,
          z: pz,
          ry: horiz ? Math.PI / 2 : 0,
          sx: 0.7 + n * 0.5,
        });
      }
    }
  }
  addInstanced(g, roadGeo, mat, slabs, { receive: true });
  addInstanced(g, dashGeo, yellow, dashes);
  addInstanced(g, edgeGeo, white, edges);
  addInstanced(g, tireGeo, stain, tires);
  return g;
}

function plaza(map: TownMap, atlas: Atlas): THREE.Group {
  const g = new THREE.Group();
  const mat = std(atlas.concrete, 0xd4c4a0, 0.88);
  const geo = new THREE.BoxGeometry(TILE_SIZE * 0.98, 0.06, TILE_SIZE * 0.98);
  const items: Xform[] = [];
  for (let y = 0; y < map.height; y++) {
    for (let x = 0; x < map.width; x++) {
      if (map.tiles[y * map.width + x] !== "plaza") continue;
      items.push({ x: (x + 0.5) * TILE_SIZE, y: 0.03, z: (y + 0.5) * TILE_SIZE });
    }
  }
  addInstanced(g, geo, mat, items, { receive: true });
  return g;
}

function curbsAndWalks(map: TownMap, atlas: Atlas): THREE.Group {
  const g = new THREE.Group();
  const curbMat = std(atlas.concrete, 0xc4bfb2, 0.7);
  const walkMat = std(atlas.concrete, 0xe0dcd0, 0.86);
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
        const t = map.tiles[ty * map.width + tx];
        if (t !== "grass") continue;
        if (n.axis === "h") {
          curbH.push({ x: px, y: 0.1, z: pz + n.sign * TILE_SIZE * 0.47 });
          walkH.push({ x: px, y: 0.06, z: pz + n.sign * (TILE_SIZE * 0.47 + 0.38) });
        } else {
          curbV.push({ x: px + n.sign * TILE_SIZE * 0.47, y: 0.1, z: pz });
          walkV.push({ x: px + n.sign * (TILE_SIZE * 0.47 + 0.38), y: 0.06, z: pz });
        }
      }
    }
  }
  addInstanced(g, new THREE.BoxGeometry(TILE_SIZE, 0.16, 0.16), curbMat, curbH, { cast: true, receive: true });
  addInstanced(g, new THREE.BoxGeometry(0.16, 0.16, TILE_SIZE), curbMat, curbV, { cast: true, receive: true });
  addInstanced(g, new THREE.BoxGeometry(TILE_SIZE, 0.05, 0.55), walkMat, walkH, { receive: true });
  addInstanced(g, new THREE.BoxGeometry(0.55, 0.05, TILE_SIZE), walkMat, walkV, { receive: true });
  return g;
}

function crosswalks(map: TownMap): THREE.Group {
  const g = new THREE.Group();
  const stripe = new THREE.MeshStandardMaterial({ color: 0xefe9d6, roughness: 0.45 });
  const items: Xform[] = [];
  for (const t of intersections()) {
    if (t.x <= 3 || t.y <= 3 || t.x >= map.width - 4 || t.y >= map.height - 4) continue;
    const px = (t.x + 0.5) * TILE_SIZE;
    const pz = (t.y + 0.5) * TILE_SIZE;
    for (const dir of [
      { x: 0, z: -1.7, rot: 0 },
      { x: 0, z: 1.7, rot: 0 },
      { x: -1.7, z: 0, rot: Math.PI / 2 },
      { x: 1.7, z: 0, rot: Math.PI / 2 },
    ]) {
      for (let i = -2; i <= 2; i++) {
        if (dir.rot === 0) items.push({ x: px + i * 0.42, y: 0.085, z: pz + dir.z });
        else items.push({ x: px + dir.x, y: 0.085, z: pz + i * 0.42, ry: Math.PI / 2 });
      }
    }
  }
  addInstanced(g, new THREE.BoxGeometry(0.28, 0.03, 1.35), stripe, items);
  return g;
}

function lots(places: Place[], atlas: Atlas): THREE.Group {
  const g = new THREE.Group();
  const dirt = std(atlas.dirt, 0xffffff, 0.95);
  const items: Xform[] = [];
  for (const p of places) {
    if (p.kind === "park") continue;
    const px = (p.tile.x + 0.5) * TILE_SIZE;
    const pz = (p.tile.y + 0.5) * TILE_SIZE;
    items.push({ x: px, y: 0.04, z: pz, sx: p.kind === "house" ? 0.85 : 1.05, sz: p.kind === "house" ? 0.85 : 1 });
  }
  addInstanced(g, new THREE.BoxGeometry(3.2, 0.04, 3.0), dirt, items, { receive: true });
  return g;
}

function fountain(map: TownMap, atlas: Atlas): THREE.Group {
  const g = new THREE.Group();
  const water = new THREE.MeshStandardMaterial({
    color: 0x3a7ca5,
    roughness: 0.12,
    metalness: 0.25,
    emissive: 0x0a2a40,
    emissiveIntensity: 0.2,
  });
  const stone = std(atlas.concrete, 0x8a8374, 0.9);
  for (let y = 0; y < map.height; y++) {
    for (let x = 0; x < map.width; x++) {
      if (map.tiles[y * map.width + x] !== "water") continue;
      const px = (x + 0.5) * TILE_SIZE;
      const pz = (y + 0.5) * TILE_SIZE;
      const basin = new THREE.Mesh(new THREE.CylinderGeometry(1.7, 1.95, 0.42, 20), stone);
      basin.position.set(px, 0.22, pz);
      const rim = new THREE.Mesh(new THREE.TorusGeometry(1.72, 0.12, 8, 24), stone);
      rim.rotation.x = Math.PI / 2;
      rim.position.set(px, 0.42, pz);
      const pool = new THREE.Mesh(new THREE.CylinderGeometry(1.4, 1.4, 0.1, 20), water);
      pool.position.set(px, 0.4, pz);
      const spout = new THREE.Mesh(new THREE.CylinderGeometry(0.16, 0.22, 1.05, 10), stone);
      spout.position.set(px, 0.85, pz);
      const jet = new THREE.Mesh(new THREE.SphereGeometry(0.22, 10, 10), water);
      jet.position.set(px, 1.45, pz);
      basin.castShadow = true;
      basin.receiveShadow = true;
      rim.castShadow = true;
      g.add(basin, rim, pool, spout, jet);
    }
  }
  return g;
}

function trees(map: TownMap, places: Place[], atlas: Atlas): THREE.Group {
  const g = new THREE.Group();
  const occ = occupiedTiles(places);
  const trunkMat = std(atlas.bark, 0xffffff, 1);
  const leafA = new THREE.MeshStandardMaterial({ color: 0x2d6a32, roughness: 0.82 });
  const leafB = new THREE.MeshStandardMaterial({ color: 0x1f4f28, roughness: 0.82 });
  const leafC = new THREE.MeshStandardMaterial({ color: 0x4a7a30, roughness: 0.8 });
  const trunkGeo = new THREE.CylinderGeometry(0.11, 0.2, 1.15, 7);
  const pineGeo = new THREE.ConeGeometry(0.95, 2.15, 8);
  const pine2 = new THREE.ConeGeometry(0.7, 1.5, 8);
  const roundGeo = new THREE.IcosahedronGeometry(0.95, 1);

  const dummy = new THREE.Object3D();
  const pines: { x: number; z: number; s: number; r: number }[] = [];
  const rounds: { x: number; z: number; s: number; r: number }[] = [];

  for (let y = 0; y < MAP_HEIGHT; y++) {
    for (let x = 0; x < MAP_WIDTH; x++) {
      if (map.tiles[y * map.width + x] !== "grass") continue;
      if (occ.has(`${x},${y}`)) continue;
      const edge = x <= 2 || y <= 2 || x >= MAP_WIDTH - 3 || y >= MAP_HEIGHT - 3;
      const n = hash(x * 13.1 + y * 7.7);
      if (!edge && n < 0.78) continue;
      if (edge && n < 0.28) continue;
      const px = (x + 0.5) * TILE_SIZE + (n - 0.5) * 1.1;
      const pz = (y + 0.5) * TILE_SIZE + (hash(y - x) - 0.5) * 1.1;
      const s = 0.85 + hash(x + y * 3) * 0.55;
      const r = hash(x * 2.2) * Math.PI * 2;
      if (n > 0.52) pines.push({ x: px, z: pz, s, r });
      else rounds.push({ x: px, z: pz, s, r });
    }
  }

  const pineInst = new THREE.InstancedMesh(pineGeo, leafA, pines.length);
  const pine2Inst = new THREE.InstancedMesh(pine2, leafB, pines.length);
  const trunkInst = new THREE.InstancedMesh(trunkGeo, trunkMat, pines.length + rounds.length);
  pineInst.castShadow = true;
  pine2Inst.castShadow = true;
  trunkInst.castShadow = true;
  pineInst.receiveShadow = true;

  pines.forEach((p, i) => {
    dummy.position.set(p.x, 0.55 * p.s, p.z);
    dummy.scale.setScalar(p.s);
    dummy.rotation.set(0, p.r, 0);
    dummy.updateMatrix();
    trunkInst.setMatrixAt(i, dummy.matrix);
    dummy.position.set(p.x, 1.7 * p.s, p.z);
    dummy.updateMatrix();
    pineInst.setMatrixAt(i, dummy.matrix);
    dummy.position.set(p.x, 2.55 * p.s, p.z);
    dummy.scale.setScalar(p.s * 0.85);
    dummy.updateMatrix();
    pine2Inst.setMatrixAt(i, dummy.matrix);
  });

  const roundInst = new THREE.InstancedMesh(roundGeo, leafC, rounds.length);
  roundInst.castShadow = true;
  roundInst.receiveShadow = true;
  rounds.forEach((p, i) => {
    dummy.position.set(p.x, 0.55 * p.s, p.z);
    dummy.scale.set(p.s, p.s, p.s);
    dummy.rotation.set(0, p.r, 0);
    dummy.updateMatrix();
    trunkInst.setMatrixAt(pines.length + i, dummy.matrix);
    dummy.position.set(p.x, 1.55 * p.s, p.z);
    dummy.scale.set(p.s * 1.1, p.s * 0.95, p.s * 1.1);
    dummy.updateMatrix();
    roundInst.setMatrixAt(i, dummy.matrix);
  });

  g.add(trunkInst, pineInst, pine2Inst, roundInst);
  return g;
}

function lamps(atlas: Atlas): THREE.Group {
  const g = new THREE.Group();
  const poleMat = std(atlas.metal, 0x3a3a3c, 0.45, 0.45);
  const armMat = poleMat;
  const bulbMat = new THREE.MeshStandardMaterial({
    color: 0xffe7a8,
    emissive: 0xffcc66,
    emissiveIntensity: 0.25,
    roughness: 0.35,
  });
  for (const t of intersections()) {
    const px = (t.x + 0.5) * TILE_SIZE + 1.45;
    const pz = (t.y + 0.5) * TILE_SIZE + 1.45;
    const pole = new THREE.Mesh(new THREE.CylinderGeometry(0.06, 0.09, 2.6, 8), poleMat);
    pole.position.set(px, 1.3, pz);
    pole.castShadow = true;
    const arm = new THREE.Mesh(new THREE.BoxGeometry(0.08, 0.08, 0.7), armMat);
    arm.position.set(px - 0.28, 2.5, pz);
    const head = new THREE.Mesh(new THREE.BoxGeometry(0.32, 0.12, 0.22), poleMat);
    head.position.set(px - 0.55, 2.42, pz);
    const bulb = new THREE.Mesh(new THREE.BoxGeometry(0.22, 0.08, 0.14), bulbMat);
    bulb.position.set(px - 0.55, 2.34, pz);
    bulb.userData.lamp = bulbMat;
    g.add(pole, arm, head, bulb);
    if ((t.x === 7 || t.x === 11) && (t.y === 3 || t.y === 7 || t.y === 11 || t.y === 15)) {
      const light = new THREE.PointLight(0xffcc77, 0, 10, 1.8);
      light.position.set(px - 0.55, 2.3, pz);
      light.userData.lampLight = true;
      g.add(light);
    }
  }
  return g;
}

function props(map: TownMap, places: Place[], atlas: Atlas): THREE.Group {
  const g = new THREE.Group();
  const wood = std(atlas.wood, 0xffffff, 0.85);
  const metal = std(atlas.metal, 0x6a7180, 0.5, 0.4);
  const rust = new THREE.MeshStandardMaterial({ color: 0x6a3b22, roughness: 0.7, metalness: 0.25 });
  const carBody = new THREE.BoxGeometry(1.15, 0.38, 0.55);
  const carCabin = new THREE.BoxGeometry(0.55, 0.28, 0.5);
  const carColors = [0x3d5a80, 0x8b3a2a, 0x4a4a4a, 0xcfc6b0, 0x2f4f2f, 0x1f2937];

  let carI = 0;
  for (let y = 0; y < map.height; y++) {
    for (let x = 0; x < map.width; x++) {
      if (map.tiles[y * map.width + x] !== "grass") continue;
      const n = hash(x * 19.7 + y * 5.3);
      if (n < 0.91) continue;
      const nearRoad =
        map.tiles[y * map.width + Math.max(0, x - 1)] === "road" ||
        map.tiles[y * map.width + Math.min(map.width - 1, x + 1)] === "road" ||
        map.tiles[Math.max(0, y - 1) * map.width + x] === "road";
      if (!nearRoad) continue;
      if (occupiedTiles(places).has(`${x},${y}`)) continue;
      const px = (x + 0.5) * TILE_SIZE;
      const pz = (y + 0.5) * TILE_SIZE;
      const col = carColors[carI % carColors.length]!;
      const rot = n > 0.96 ? Math.PI / 2 : 0;
      const body = new THREE.Mesh(carBody, new THREE.MeshStandardMaterial({ color: col, roughness: 0.45, metalness: 0.25 }));
      body.position.set(px, 0.32, pz);
      body.rotation.y = rot;
      const cabin = new THREE.Mesh(carCabin, new THREE.MeshStandardMaterial({ color: 0x1a222c, roughness: 0.3 }));
      cabin.position.set(px + (rot ? 0 : -0.18), 0.58, pz);
      cabin.rotation.y = rot;
      body.castShadow = true;
      cabin.castShadow = true;
      const wheelGeo = new THREE.CylinderGeometry(0.12, 0.12, 0.1, 8);
      const wheelMat = new THREE.MeshStandardMaterial({ color: 0x1a1a1a, roughness: 0.8 });
      const offsets: [number, number][] = [
        [-0.38, -0.28],
        [-0.38, 0.28],
        [0.38, -0.28],
        [0.38, 0.28],
      ];
      for (const [ox, oz] of offsets) {
        const w = new THREE.Mesh(wheelGeo, wheelMat);
        w.rotation.z = Math.PI / 2;
        if (rot) w.position.set(px + oz, 0.12, pz + ox);
        else w.position.set(px + ox, 0.12, pz + oz);
        g.add(w);
      }
      g.add(body, cabin);
      carI++;
    }
  }

  const crateGeo = new THREE.BoxGeometry(0.45, 0.4, 0.45);
  const barrelGeo = new THREE.CylinderGeometry(0.18, 0.2, 0.5, 10);
  for (const place of places) {
    if (place.kind !== "workshop" && place.kind !== "cafe") continue;
    const px = (place.tile.x + 0.5) * TILE_SIZE;
    const pz = (place.tile.y + 0.5) * TILE_SIZE;
    for (let i = 0; i < 3; i++) {
      const crate = new THREE.Mesh(crateGeo, wood);
      crate.position.set(px + 1.7 + i * 0.2, 0.22, pz + 1.35 - i * 0.15);
      crate.rotation.y = i * 0.3;
      crate.castShadow = true;
      g.add(crate);
    }
    const barrel = new THREE.Mesh(barrelGeo, rust);
    barrel.position.set(px + 1.9, 0.28, pz + 0.9);
    barrel.castShadow = true;
    g.add(barrel);
  }

  const dumpster = new THREE.Mesh(new THREE.BoxGeometry(0.9, 0.7, 0.55), metal);
  for (const place of places.filter((p) => p.kind === "cafe" || p.kind === "library")) {
    const d = dumpster.clone();
    d.position.set((place.tile.x + 0.5) * TILE_SIZE - 1.8, 0.38, (place.tile.y + 0.5) * TILE_SIZE - 1.4);
    d.castShadow = true;
    g.add(d);
  }

  const poleGeo = new THREE.CylinderGeometry(0.05, 0.07, 3.2, 6);
  const wireMat = new THREE.LineBasicMaterial({ color: 0x1a1a1a });
  const poles: THREE.Vector3[] = [];
  for (const axis of ROAD_AXES) {
    for (let i = 4; i <= 14; i += 2) {
      if (ROAD_AXES.includes(i as (typeof ROAD_AXES)[number])) continue;
      const p1 = new THREE.Vector3((axis + 0.5) * TILE_SIZE - 1.7, 3.0, (i + 0.5) * TILE_SIZE);
      const pole = new THREE.Mesh(poleGeo, metal);
      pole.position.set(p1.x, 1.6, p1.z);
      pole.castShadow = true;
      g.add(pole);
      poles.push(p1);
    }
  }
  if (poles.length > 1) {
    const pts: THREE.Vector3[] = [];
    const sorted = [...poles].sort((a, b) => a.z - b.z || a.x - b.x);
    for (let i = 0; i < sorted.length - 1; i++) {
      const a = sorted[i]!;
      const b = sorted[i + 1]!;
      if (Math.abs(a.x - b.x) < 0.2 && Math.abs(a.z - b.z) < TILE_SIZE * 3) {
        pts.push(a, b);
      }
    }
    if (pts.length) {
      const geo = new THREE.BufferGeometry().setFromPoints(pts);
      g.add(new THREE.LineSegments(geo, wireMat));
    }
  }

  const fenceGeo = new THREE.BoxGeometry(1.6, 0.55, 0.06);
  const postGeo = new THREE.BoxGeometry(0.07, 0.7, 0.07);
  for (const place of places.filter((p) => p.kind === "house")) {
    if (hash(place.tile.x * 9 + place.tile.y) < 0.45) continue;
    const px = (place.tile.x + 0.5) * TILE_SIZE;
    const pz = (place.tile.y + 0.5) * TILE_SIZE;
    const fence = new THREE.Mesh(fenceGeo, wood);
    fence.position.set(px + 1.4, 0.35, pz);
    fence.rotation.y = Math.PI / 2;
    const post = new THREE.Mesh(postGeo, wood);
    post.position.set(px + 1.4, 0.38, pz - 0.75);
    fence.castShadow = true;
    g.add(fence, post);
  }

  return g;
}

export function setLamps(root: THREE.Object3D, night: boolean): void {
  root.traverse((obj) => {
    const mat = obj.userData.lamp as THREE.MeshStandardMaterial | undefined;
    if (mat) mat.emissiveIntensity = night ? 3.4 : 0.12;
    if (obj.userData.lampLight && obj instanceof THREE.PointLight) {
      obj.intensity = night ? 2.1 : 0;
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

function hash(n: number): number {
  const s = Math.sin(n * 12.9898) * 43758.5453;
  return s - Math.floor(s);
}
