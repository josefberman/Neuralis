import * as THREE from "three";
import { TILE_SIZE, type Resident } from "@neuralis/shared";

export function createCharacter(resident: Resident): THREE.Group {
  const g = new THREE.Group();
  g.userData = { type: "resident", id: resident.id };

  const bodyMat = new THREE.MeshStandardMaterial({
    color: resident.color,
    roughness: 0.55,
    metalness: 0.05,
  });
  const dark = new THREE.MeshStandardMaterial({
    color: 0x1f1b16,
    roughness: 0.8,
  });
  const skin = new THREE.MeshStandardMaterial({
    color: 0xe2c2a2,
    roughness: 0.7,
  });

  const body = new THREE.Mesh(new THREE.CapsuleGeometry(0.28, 0.7, 4, 8), bodyMat);
  body.position.y = 0.78;
  body.castShadow = true;

  const head = new THREE.Mesh(new THREE.SphereGeometry(0.24, 10, 10), skin);
  head.position.y = 1.38;
  head.castShadow = true;

  const visor = new THREE.Mesh(new THREE.BoxGeometry(0.26, 0.09, 0.07), dark);
  visor.position.set(0, 1.4, 0.2);

  const larm = new THREE.Mesh(new THREE.CapsuleGeometry(0.08, 0.34, 3, 6), bodyMat);
  larm.position.set(-0.34, 0.78, 0);
  const rarm = larm.clone();
  rarm.position.x = 0.34;

  const lleg = new THREE.Mesh(new THREE.CapsuleGeometry(0.09, 0.34, 3, 6), dark);
  lleg.position.set(-0.14, 0.28, 0);
  const rleg = lleg.clone();
  rleg.position.x = 0.14;

  const shadow = new THREE.Mesh(
    new THREE.CircleGeometry(0.42, 12),
    new THREE.MeshBasicMaterial({ color: 0x000000, transparent: true, opacity: 0.28, depthWrite: false }),
  );
  shadow.rotation.x = -Math.PI / 2;
  shadow.position.y = 0.03;

  g.add(shadow, body, head, visor, larm, rarm, lleg, rleg);
  g.traverse((obj) => {
    if ((obj as THREE.Mesh).isMesh) obj.userData = { type: "resident", id: resident.id };
  });
  syncCharacter(g, resident, 0);
  return g;
}

export function syncCharacter(g: THREE.Group, resident: Resident, time: number): void {
  const hidden = resident.activity === "sleeping";
  g.visible = !hidden;
  if (hidden) return;
  let x = resident.position.x * TILE_SIZE;
  let z = resident.position.y * TILE_SIZE;
  if (resident.insidePlaceId && resident.insidePlaceId !== "park") {
    const n = hash(resident.id);
    x += 0.55 + (n - 0.5) * 1.4;
    z += 1.35 + (hash(resident.id + "z") - 0.5) * 1.1;
  }
  g.position.set(x, 0, z);
  g.rotation.y = resident.heading;
  const walking = resident.activity === "walking";
  const bob = walking ? Math.sin(time * 10) * 0.05 : 0;
  g.position.y = bob;
  const swing = walking ? Math.sin(time * 10) * 0.45 : 0;
  const larm = g.children[4];
  const rarm = g.children[5];
  const lleg = g.children[6];
  const rleg = g.children[7];
  if (larm) larm.rotation.x = swing;
  if (rarm) rarm.rotation.x = -swing;
  if (lleg) lleg.rotation.x = -swing * 0.8;
  if (rleg) rleg.rotation.x = swing * 0.8;
}

function hash(s: string): number {
  let h = 0;
  for (let i = 0; i < s.length; i++) h = (h * 31 + s.charCodeAt(i)) | 0;
  return (Math.abs(h) % 1000) / 1000;
}
