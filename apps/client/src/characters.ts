import * as THREE from "three";
import { TILE_SIZE, type Resident } from "@neuralis/shared";
import { P, lamb } from "./palette.js";

const RING_GEO = new THREE.RingGeometry(0.55, 0.78, 20);
const RING_MAT = new THREE.MeshBasicMaterial({
  color: 0xfff2a8,
  transparent: true,
  opacity: 0.95,
  side: THREE.DoubleSide,
  depthWrite: false,
});
const BAR_BG = new THREE.MeshBasicMaterial({ color: 0xffffff, depthWrite: false });
const BAR_FG = new THREE.MeshBasicMaterial({ color: 0x7dcc8e, depthWrite: false });

export function createCharacter(resident: Resident): THREE.Group {
  const g = new THREE.Group();
  g.userData = { type: "resident", id: resident.id };

  const cloth = lamb(resident.color);
  const skin = lamb(0xf3d2b8);
  const shoe = lamb(P.navy);
  const hair = lamb(P.purple);

  const hips = new THREE.Group();
  hips.position.y = 0.4;
  const torso = new THREE.Mesh(new THREE.CapsuleGeometry(0.24, 0.22, 4, 8), cloth);
  torso.position.y = 0.3;
  torso.castShadow = true;
  hips.add(torso);

  const headG = new THREE.Group();
  headG.position.y = 1.22;
  const head = new THREE.Mesh(new THREE.SphereGeometry(0.34, 12, 12), skin);
  head.castShadow = true;
  const hat = new THREE.Mesh(new THREE.SphereGeometry(0.36, 12, 8, 0, Math.PI * 2, 0, Math.PI / 1.8), hair);
  hat.position.y = 0.08;
  const blushL = new THREE.Mesh(new THREE.SphereGeometry(0.07, 6, 6), lamb(0xf2a0a0));
  blushL.position.set(-0.14, -0.05, 0.26);
  const blushR = blushL.clone();
  blushR.position.x = 0.14;
  const eyeL = new THREE.Mesh(new THREE.SphereGeometry(0.045, 6, 6), lamb(P.navy));
  eyeL.position.set(-0.1, 0.04, 0.3);
  const eyeR = eyeL.clone();
  eyeR.position.x = 0.1;
  headG.add(head, hat, blushL, blushR, eyeL, eyeR);

  const lArm = limb(cloth, 0.11, 0.32, -0.36, 0.92);
  const rArm = limb(cloth, 0.11, 0.32, 0.36, 0.92);
  const lLeg = limb(cloth, 0.12, 0.34, -0.16, 0.4);
  const rLeg = limb(cloth, 0.12, 0.34, 0.16, 0.4);
  const lBoot = new THREE.Mesh(new THREE.BoxGeometry(0.18, 0.12, 0.22), shoe);
  lBoot.position.set(-0.16, 0.07, 0.04);
  const rBoot = lBoot.clone();
  rBoot.position.x = 0.16;

  const shadow = new THREE.Mesh(
    new THREE.CircleGeometry(0.38, 12),
    new THREE.MeshBasicMaterial({ color: 0x000000, transparent: true, opacity: 0.18, depthWrite: false }),
  );
  shadow.rotation.x = -Math.PI / 2;
  shadow.position.y = 0.03;

  const ring = new THREE.Mesh(RING_GEO, RING_MAT.clone());
  ring.rotation.x = -Math.PI / 2;
  ring.position.y = 0.04;
  ring.visible = false;
  ring.userData.ring = true;

  const barBg = new THREE.Mesh(new THREE.PlaneGeometry(0.7, 0.08), BAR_BG);
  barBg.position.set(0, 1.85, 0);
  const barFg = new THREE.Mesh(new THREE.PlaneGeometry(0.64, 0.05), BAR_FG.clone());
  barFg.position.set(0, 1.85, 0.01);
  barBg.userData.bar = true;
  barFg.userData.barFill = true;

  g.add(shadow, ring, hips, headG, lArm, rArm, lLeg, rLeg, lBoot, rBoot, barBg, barFg);
  g.scale.setScalar(1.72);
  g.userData.lArm = lArm;
  g.userData.rArm = rArm;
  g.userData.lLeg = lLeg;
  g.userData.rLeg = rLeg;
  g.userData.ring = ring;
  g.userData.barFill = barFg;
  g.userData.head = headG;

  g.traverse((obj) => {
    if ((obj as THREE.Mesh).isMesh && !obj.userData.ring && !obj.userData.bar && !obj.userData.barFill) {
      obj.userData = { ...obj.userData, type: "resident", id: resident.id };
    }
  });
  syncCharacter(g, resident, 0, null);
  return g;
}

function limb(mat: THREE.Material, radius: number, length: number, x: number, y: number): THREE.Group {
  const pivot = new THREE.Group();
  pivot.position.set(x, y, 0);
  const mesh = new THREE.Mesh(new THREE.CapsuleGeometry(radius, Math.max(0.08, length - radius * 2), 3, 8), mat);
  mesh.position.y = -length * 0.45;
  mesh.castShadow = true;
  pivot.add(mesh);
  return pivot;
}

export function syncCharacter(
  g: THREE.Group,
  resident: Resident,
  time: number,
  selectedId: string | null,
  camera?: THREE.Camera,
): void {
  const hidden = resident.activity === "sleeping";
  g.visible = !hidden;
  if (hidden) return;
  let x = resident.position.x * TILE_SIZE;
  let z = resident.position.y * TILE_SIZE;
  if (resident.insidePlaceId && resident.insidePlaceId !== "park") {
    const n = hash(resident.id);
    x += 0.55 + (n - 0.5) * 1.4;
    z += 1.45 + (hash(resident.id + "z") - 0.5) * 1.1;
  }
  g.position.set(x, 0, z);
  g.rotation.y = resident.heading;

  const walking = resident.activity === "walking";
  const swing = walking ? Math.sin(time * 9) * 0.7 : Math.sin(time * 1.4) * 0.06;
  const bob = walking ? Math.abs(Math.sin(time * 9)) * 0.05 : 0;
  g.position.y = bob;
  const lArm = g.userData.lArm as THREE.Group;
  const rArm = g.userData.rArm as THREE.Group;
  const lLeg = g.userData.lLeg as THREE.Group;
  const rLeg = g.userData.rLeg as THREE.Group;
  lArm.rotation.x = swing;
  rArm.rotation.x = -swing;
  lLeg.rotation.x = -swing * 0.85;
  rLeg.rotation.x = swing * 0.85;

  const ring = g.userData.ring as THREE.Mesh;
  ring.visible = selectedId === resident.id;
  if (ring.visible) {
    const s = 1 + Math.sin(time * 6) * 0.05;
    ring.scale.set(s, s, s);
    (ring.material as THREE.MeshBasicMaterial).opacity = 0.7 + Math.sin(time * 6) * 0.2;
  }

  const fill = g.userData.barFill as THREE.Mesh;
  const mat = fill.material as THREE.MeshBasicMaterial;
  mat.color.set(activityColor(resident.activity));
  const w = activityWidth(resident.activity);
  fill.scale.set(w, 1, 1);
  fill.position.x = (w - 1) * 0.32;
  if (camera) {
    const bg = g.children.find((c) => c.userData.bar);
    bg?.lookAt(camera.position);
    fill.lookAt(camera.position);
  }
}

function activityColor(activity: Resident["activity"]): number {
  switch (activity) {
    case "walking":
      return 0x7dcc8e;
    case "working":
      return 0x7eb6e8;
    case "sleeping":
      return 0xc5b8d4;
    case "eating":
    case "chatting":
      return 0xf0a868;
    case "reading":
      return 0xc89be8;
    case "relaxing":
      return 0x8fd4c8;
    default:
      return 0x8fd45c;
  }
}

function activityWidth(activity: Resident["activity"]): number {
  switch (activity) {
    case "walking":
      return 0.7;
    case "working":
    case "reading":
      return 0.85;
    case "sleeping":
      return 0.35;
    default:
      return 0.6;
  }
}

function hash(s: string): number {
  let h = 0;
  for (let i = 0; i < s.length; i++) h = (h * 31 + s.charCodeAt(i)) | 0;
  return (Math.abs(h) % 1000) / 1000;
}
