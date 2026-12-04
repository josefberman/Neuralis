import * as THREE from "three";
import {
  MAP_HEIGHT,
  MAP_WIDTH,
  TILE_SIZE,
  intersections,
  occupiedTiles,
  type Place,
  type TownMap,
} from "@neuralis/shared";

export function buildTerrain(map: TownMap, places: Place[]): THREE.Group {
  const group = new THREE.Group();
  group.add(grassMesh(map));
  group.add(roadsMesh(map));
  group.add(plazaMesh(map));
  group.add(waterMesh(map));
  group.add(trees(map, places));
  group.add(lamps());
  return group;
}

function grassMesh(map: TownMap): THREE.Mesh {
  const geo = new THREE.PlaneGeometry(
    map.width * TILE_SIZE,
    map.height * TILE_SIZE,
    map.width,
    map.height,
  );
  geo.rotateX(-Math.PI / 2);
  const pos = geo.attributes.position;
  if (!pos) throw new Error("missing position buffer");
  const colors = new Float32Array(pos.count * 3);
  const c = new THREE.Color();
  for (let i = 0; i < pos.count; i++) {
    const x = pos.getX(i);
    const z = pos.getZ(i);
    const n = hash(x * 0.17 + z * 0.31);
    c.set(n > 0.55 ? 0x4f7a3a : n > 0.3 ? 0x3e6a32 : 0x355c2c);
    colors[i * 3] = c.r;
    colors[i * 3 + 1] = c.g;
    colors[i * 3 + 2] = c.b;
  }
  geo.setAttribute("color", new THREE.BufferAttribute(colors, 3));
  const mat = new THREE.MeshStandardMaterial({
    vertexColors: true,
    roughness: 0.95,
    metalness: 0,
  });
  const mesh = new THREE.Mesh(geo, mat);
  mesh.position.set((map.width * TILE_SIZE) / 2, 0, (map.height * TILE_SIZE) / 2);
  mesh.receiveShadow = true;
  return mesh;
}

function roadsMesh(map: TownMap): THREE.Group {
  const g = new THREE.Group();
  const mat = new THREE.MeshStandardMaterial({ color: 0x4c4d50, roughness: 0.72, metalness: 0.05 });
  const mark = new THREE.MeshStandardMaterial({ color: 0xcfc07a, roughness: 0.6 });
  const geo = new THREE.BoxGeometry(TILE_SIZE * 0.92, 0.06, TILE_SIZE * 0.92);
  const dash = new THREE.BoxGeometry(0.18, 0.04, 1.1);
  for (let y = 0; y < map.height; y++) {
    for (let x = 0; x < map.width; x++) {
      if (map.tiles[y * map.width + x] !== "road") continue;
      const m = new THREE.Mesh(geo, mat);
      m.position.set((x + 0.5) * TILE_SIZE, 0.03, (y + 0.5) * TILE_SIZE);
      m.receiveShadow = true;
      g.add(m);
      if ((x + y) % 2 === 0) {
        const d = new THREE.Mesh(dash, mark);
        d.position.copy(m.position);
        d.position.y = 0.07;
        g.add(d);
      }
    }
  }
  return g;
}

function plazaMesh(map: TownMap): THREE.Group {
  const g = new THREE.Group();
  const mat = new THREE.MeshStandardMaterial({ color: 0xc2b280, roughness: 0.85 });
  const geo = new THREE.BoxGeometry(TILE_SIZE * 0.98, 0.05, TILE_SIZE * 0.98);
  for (let y = 0; y < map.height; y++) {
    for (let x = 0; x < map.width; x++) {
      const t = map.tiles[y * map.width + x];
      if (t !== "plaza") continue;
      const m = new THREE.Mesh(geo, mat);
      m.position.set((x + 0.5) * TILE_SIZE, 0.03, (y + 0.5) * TILE_SIZE);
      m.receiveShadow = true;
      g.add(m);
    }
  }
  return g;
}

function waterMesh(map: TownMap): THREE.Group {
  const g = new THREE.Group();
  const water = new THREE.MeshStandardMaterial({
    color: 0x3a7ca5,
    roughness: 0.15,
    metalness: 0.2,
    emissive: 0x0a2a40,
    emissiveIntensity: 0.15,
  });
  const stone = new THREE.MeshStandardMaterial({ color: 0x8a8374, roughness: 0.9 });
  for (let y = 0; y < map.height; y++) {
    for (let x = 0; x < map.width; x++) {
      if (map.tiles[y * map.width + x] !== "water") continue;
      const basin = new THREE.Mesh(new THREE.CylinderGeometry(1.6, 1.8, 0.35, 16), stone);
      basin.position.set((x + 0.5) * TILE_SIZE, 0.2, (y + 0.5) * TILE_SIZE);
      basin.castShadow = true;
      basin.receiveShadow = true;
      const pool = new THREE.Mesh(new THREE.CylinderGeometry(1.35, 1.35, 0.12, 16), water);
      pool.position.copy(basin.position);
      pool.position.y = 0.38;
      const spout = new THREE.Mesh(new THREE.CylinderGeometry(0.18, 0.22, 0.9, 8), stone);
      spout.position.copy(basin.position);
      spout.position.y = 0.7;
      g.add(basin, pool, spout);
    }
  }
  return g;
}

function trees(map: TownMap, places: Place[]): THREE.Group {
  const g = new THREE.Group();
  const occ = occupiedTiles(places);
  const trunkMat = new THREE.MeshStandardMaterial({ color: 0x5a3b22, roughness: 1 });
  const leafA = new THREE.MeshStandardMaterial({ color: 0x2f6a38, roughness: 0.85 });
  const leafB = new THREE.MeshStandardMaterial({ color: 0x24582c, roughness: 0.85 });
  const trunkGeo = new THREE.CylinderGeometry(0.12, 0.18, 0.9, 6);
  const pineGeo = new THREE.ConeGeometry(0.85, 1.8, 7);
  const roundGeo = new THREE.IcosahedronGeometry(0.85, 0);

  for (let y = 0; y < MAP_HEIGHT; y++) {
    for (let x = 0; x < MAP_WIDTH; x++) {
      if (map.tiles[y * map.width + x] !== "grass") continue;
      if (occ.has(`${x},${y}`)) continue;
      const edge = x <= 2 || y <= 2 || x >= MAP_WIDTH - 3 || y >= MAP_HEIGHT - 3;
      const n = hash(x * 13.1 + y * 7.7);
      if (!edge && n < 0.82) continue;
      if (edge && n < 0.35) continue;
      const pine = n > 0.55;
      const trunk = new THREE.Mesh(trunkGeo, trunkMat);
      const foliage = new THREE.Mesh(pine ? pineGeo : roundGeo, n > 0.7 ? leafA : leafB);
      const px = (x + 0.5) * TILE_SIZE + (n - 0.5) * 0.8;
      const pz = (y + 0.5) * TILE_SIZE + (hash(y - x) - 0.5) * 0.8;
      trunk.position.set(px, 0.45, pz);
      foliage.position.set(px, pine ? 1.55 : 1.35, pz);
      trunk.castShadow = true;
      foliage.castShadow = true;
      foliage.receiveShadow = true;
      g.add(trunk, foliage);
    }
  }
  return g;
}

function lamps(): THREE.Group {
  const g = new THREE.Group();
  const poleMat = new THREE.MeshStandardMaterial({ color: 0x2b2b2b, metalness: 0.4, roughness: 0.5 });
  const bulbMat = new THREE.MeshStandardMaterial({
    color: 0xffe7a8,
    emissive: 0xffcc66,
    emissiveIntensity: 0.2,
  });
  for (const t of intersections()) {
    const pole = new THREE.Mesh(new THREE.CylinderGeometry(0.07, 0.09, 2.2, 6), poleMat);
    const px = (t.x + 0.5) * TILE_SIZE + 1.35;
    const pz = (t.y + 0.5) * TILE_SIZE + 1.35;
    pole.position.set(px, 1.1, pz);
    pole.castShadow = true;
    const bulb = new THREE.Mesh(new THREE.SphereGeometry(0.16, 8, 8), bulbMat);
    bulb.position.set(px, 2.2, pz);
    bulb.userData.lamp = bulbMat;
    g.add(pole, bulb);
  }
  return g;
}

export function setLamps(root: THREE.Object3D, night: boolean): void {
  root.traverse((obj) => {
    const mat = obj.userData.lamp as THREE.MeshStandardMaterial | undefined;
    if (mat) mat.emissiveIntensity = night ? 1.6 : 0.15;
  });
}

function hash(n: number): number {
  const s = Math.sin(n * 12.9898) * 43758.5453;
  return s - Math.floor(s);
}
