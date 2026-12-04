import * as THREE from "three";
import { TILE_SIZE, type Resident } from "@neuralis/shared";

const RING_GEO = new THREE.RingGeometry(0.48, 0.68, 28);
const RING_MAT = new THREE.MeshBasicMaterial({
  color: 0xe8f25a,
  transparent: true,
  opacity: 0.95,
  side: THREE.DoubleSide,
  depthWrite: false,
});
const BAR_BG = new THREE.MeshBasicMaterial({ color: 0x1a1c14, depthWrite: false });
const BAR_FG = new THREE.MeshBasicMaterial({ color: 0x7cfc00, depthWrite: false });

export function createCharacter(resident: Resident): THREE.Group {
  const g = new THREE.Group();
  g.userData = { type: "resident", id: resident.id };

  const bodyMat = new THREE.MeshStandardMaterial({
    color: resident.color,
    roughness: 0.5,
    metalness: 0.08,
  });
  const dark = new THREE.MeshStandardMaterial({ color: 0x1c1814, roughness: 0.75 });
  const skin = new THREE.MeshStandardMaterial({ color: 0xe2c2a2, roughness: 0.65 });
  const boot = new THREE.MeshStandardMaterial({ color: 0x2a241c, roughness: 0.7 });

  const hips = new THREE.Group();
  hips.position.y = 0.55;
  const torso = new THREE.Mesh(new THREE.CapsuleGeometry(0.22, 0.48, 4, 8), bodyMat);
  torso.position.y = 0.38;
  torso.castShadow = true;
  const belt = new THREE.Mesh(new THREE.TorusGeometry(0.23, 0.035, 6, 12), dark);
  belt.rotation.x = Math.PI / 2;
  belt.position.y = 0.12;
  hips.add(torso, belt);

  const headG = new THREE.Group();
  headG.position.y = 1.22;
  const head = new THREE.Mesh(new THREE.SphereGeometry(0.2, 10, 10), skin);
  head.castShadow = true;
  const helm = new THREE.Mesh(new THREE.SphereGeometry(0.21, 10, 8, 0, Math.PI * 2, 0, Math.PI / 1.7), bodyMat);
  helm.position.y = 0.04;
  const visor = new THREE.Mesh(new THREE.BoxGeometry(0.22, 0.07, 0.06), dark);
  visor.position.set(0, 0.02, 0.16);
  headG.add(head, helm, visor);

  const lArm = limb(bodyMat, 0.07, 0.38, -0.28, 1.05);
  const rArm = limb(bodyMat, 0.07, 0.38, 0.28, 1.05);
  const lLeg = limb(dark, 0.08, 0.42, -0.12, 0.55);
  const rLeg = limb(dark, 0.08, 0.42, 0.12, 0.55);
  const lBoot = new THREE.Mesh(new THREE.BoxGeometry(0.12, 0.1, 0.18), boot);
  lBoot.position.set(-0.12, 0.06, 0.04);
  const rBoot = lBoot.clone();
  rBoot.position.x = 0.12;

  const pack = new THREE.Mesh(new THREE.BoxGeometry(0.28, 0.28, 0.12), dark);
  pack.position.set(0, 0.95, -0.22);

  const shadow = new THREE.Mesh(
    new THREE.CircleGeometry(0.4, 14),
    new THREE.MeshBasicMaterial({ color: 0x000000, transparent: true, opacity: 0.32, depthWrite: false }),
  );
  shadow.rotation.x = -Math.PI / 2;
  shadow.position.y = 0.025;

  const ring = new THREE.Mesh(RING_GEO, RING_MAT.clone());
  ring.rotation.x = -Math.PI / 2;
  ring.position.y = 0.04;
  ring.visible = false;
  ring.userData.ring = true;

  const barBg = new THREE.Mesh(new THREE.PlaneGeometry(0.7, 0.07), BAR_BG);
  barBg.position.set(0, 1.62, 0);
  const barFg = new THREE.Mesh(new THREE.PlaneGeometry(0.64, 0.045), BAR_FG.clone());
  barFg.position.set(0, 1.62, 0.01);
  barBg.userData.bar = true;
  barFg.userData.barFill = true;

  g.add(shadow, ring, hips, headG, lArm, rArm, lLeg, rLeg, lBoot, rBoot, pack, barBg, barFg);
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

function limb(
  mat: THREE.Material,
  radius: number,
  length: number,
  x: number,
  y: number,
): THREE.Group {
  const pivot = new THREE.Group();
  pivot.position.set(x, y, 0);
  const mesh = new THREE.Mesh(new THREE.CapsuleGeometry(radius, length * 0.55, 3, 6), mat);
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
  const bob = walking ? Math.abs(Math.sin(time * 9)) * 0.06 : 0;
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
    const s = 1 + Math.sin(time * 6) * 0.06;
    ring.scale.set(s, s, s);
    (ring.material as THREE.MeshBasicMaterial).opacity = 0.75 + Math.sin(time * 6) * 0.2;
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
      return 0xd6e14a;
    case "working":
      return 0x3b82f6;
    case "sleeping":
      return 0x64748b;
    case "eating":
    case "chatting":
      return 0xf59e0b;
    case "reading":
      return 0xa78bfa;
    case "relaxing":
      return 0x34d399;
    default:
      return 0x84cc16;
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
