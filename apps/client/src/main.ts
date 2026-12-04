import * as THREE from "three";
import { CSS2DObject, CSS2DRenderer } from "three/addons/renderers/CSS2DRenderer.js";
import type { Place, WorldSnapshot } from "@neuralis/shared";
import { IsoCamera } from "./camera.js";
import { DayNight, isNight } from "./lighting.js";
import { buildTerrain, setLamps } from "./terrain.js";
import { buildPlace, setWindows } from "./buildings.js";
import { createCharacter, syncCharacter } from "./characters.js";
import { connectWorld } from "./net.js";
import { bindUi, drawMinimap, pickFromMinimap, type Selection } from "./ui.js";

const canvas = document.querySelector<HTMLCanvasElement>("#view")!;
const minimap = document.querySelector<HTMLCanvasElement>("#minimap")!;
const labelLayer = document.querySelector<HTMLDivElement>("#labels")!;
const ui = bindUi();

const renderer = new THREE.WebGLRenderer({ canvas, antialias: true, powerPreference: "high-performance" });
renderer.setPixelRatio(Math.min(devicePixelRatio, 2));
renderer.shadowMap.enabled = true;
renderer.shadowMap.type = THREE.PCFSoftShadowMap;
renderer.outputColorSpace = THREE.SRGBColorSpace;
renderer.toneMapping = THREE.ACESFilmicToneMapping;
renderer.toneMappingExposure = 1.18;

const labels = new CSS2DRenderer({ element: labelLayer });
labels.setSize(innerWidth, innerHeight);

const scene = new THREE.Scene();
const iso = new IsoCamera(innerWidth / innerHeight);
const dayNight = new DayNight(scene);

const keys = { w: false, a: false, s: false, d: false };
let dragging = false;
let lastX = 0;
let lastY = 0;
let world: WorldSnapshot | null = null;
let selection: Selection = null;
let terrain: THREE.Object3D | null = null;
const placeMeshes = new Map<string, THREE.Group>();
const people = new Map<string, THREE.Group>();
const nameTags = new Map<string, CSS2DObject>();
const speechTags = new Map<string, { obj: CSS2DObject; until: number }>();
let lastSpeechId = "";
const clock = new THREE.Clock();
let builtMap = false;

const pickRay = new THREE.Raycaster();
const pickNdc = new THREE.Vector2();

connectWorld(
  (snap) => {
    world = snap;
    if (!builtMap) {
      terrain = buildTerrain(snap.map, snap.places);
      scene.add(terrain);
      for (const p of snap.places) {
        const mesh = buildPlace(p);
        placeMeshes.set(p.id, mesh);
        scene.add(mesh);
      }
      builtMap = true;
    }
    syncWorld(snap);
  },
  (s) => ui.setStatus(s),
);

function syncWorld(snap: WorldSnapshot): void {
  for (const p of snap.places) {
    const mesh = placeMeshes.get(p.id);
    if (!mesh) continue;
    const mat = houseBodyMaterial(mesh);
    if (p.kind === "house" && mat) mat.color.set(p.accentColor);
  }

  const seen = new Set<string>();
  for (const r of snap.residents) {
    seen.add(r.id);
    let g = people.get(r.id);
    if (!g) {
      g = createCharacter(r);
      people.set(r.id, g);
      scene.add(g);
      const tag = makeTag("name-tag", r.name);
      tag.element.addEventListener("click", (ev) => {
        ev.stopPropagation();
        selection = { kind: "resident", id: r.id };
        if (world) ui.show(selection, world);
      });
      g.add(tag);
      nameTags.set(r.id, tag);
    }
    const tag = nameTags.get(r.id);
    if (tag) tag.element.textContent = r.name;
  }
  for (const [id, g] of people) {
    if (seen.has(id)) continue;
    scene.remove(g);
    people.delete(id);
    nameTags.delete(id);
  }

  const last = snap.chats.at(-1);
  if (last && last.id !== lastSpeechId) {
    lastSpeechId = last.id;
    showSpeech(last.residentId, last.text, performance.now() + 4500);
  }

  ui.setTicker(snap);
  ui.show(selection, snap);
}

function houseBodyMaterial(root: THREE.Object3D): THREE.MeshStandardMaterial | null {
  let found: THREE.MeshStandardMaterial | null = null;
  root.traverse((obj) => {
    if (found) return;
    const mesh = obj as THREE.Mesh;
    if (!mesh.isMesh) return;
    const mat = mesh.material as THREE.MeshStandardMaterial;
    if (mesh.geometry instanceof THREE.BoxGeometry) {
      const p = mesh.geometry.parameters;
      if (p.height > 1.4 && p.width > 2) found = mat;
    }
  });
  return found;
}

function makeTag(cls: string, text: string): CSS2DObject {
  const el = document.createElement("div");
  el.className = cls;
  el.textContent = text;
  const obj = new CSS2DObject(el);
  obj.position.set(0, 1.75, 0);
  return obj;
}

function showSpeech(id: string, text: string, tick: number): void {
  const person = people.get(id);
  if (!person) return;
  const existing = speechTags.get(id);
  if (existing) person.remove(existing.obj);
  const tag = makeTag("speech", text);
  tag.position.set(0, 1.85, 0);
  person.add(tag);
  speechTags.set(id, { obj: tag, until: tick + 40 });
}

function layout(): void {
  const w = innerWidth;
  const h = innerHeight;
  renderer.setSize(w, h, false);
  labels.setSize(w, h);
  iso.setAspect(w / h);
}

layout();
window.addEventListener("resize", layout);

window.addEventListener("keydown", (e) => {
  if (e.key === "w" || e.key === "W") keys.w = true;
  if (e.key === "a" || e.key === "A") keys.a = true;
  if (e.key === "s" || e.key === "S") keys.s = true;
  if (e.key === "d" || e.key === "D") keys.d = true;
  if (e.key === "q" || e.key === "Q") iso.rotateStep(-1);
  if (e.key === "e" || e.key === "E") iso.rotateStep(1);
  if (e.key === "r" || e.key === "R") iso.reset();
});
window.addEventListener("keyup", (e) => {
  if (e.key === "w" || e.key === "W") keys.w = false;
  if (e.key === "a" || e.key === "A") keys.a = false;
  if (e.key === "s" || e.key === "S") keys.s = false;
  if (e.key === "d" || e.key === "D") keys.d = false;
});

canvas.addEventListener("pointerdown", (e) => {
  if (e.button === 0) tryPick(e);
  dragging = true;
  lastX = e.clientX;
  lastY = e.clientY;
  canvas.setPointerCapture(e.pointerId);
});
canvas.addEventListener("pointerup", () => {
  dragging = false;
});
canvas.addEventListener("pointermove", (e) => {
  if (!dragging) return;
  if (e.buttons & 2 || e.buttons & 4 || e.shiftKey || e.altKey) {
    iso.panScreen(e.clientX - lastX, e.clientY - lastY);
  } else if (e.buttons & 1) {
    iso.panScreen(e.clientX - lastX, e.clientY - lastY);
  }
  lastX = e.clientX;
  lastY = e.clientY;
});
canvas.addEventListener("contextmenu", (e) => e.preventDefault());
canvas.addEventListener(
  "wheel",
  (e) => {
    e.preventDefault();
    iso.zoom(e.deltaY > 0 ? 0.08 : -0.08);
  },
  { passive: false },
);

minimap.addEventListener("click", (e) => {
  if (!world) return;
  const p = pickFromMinimap(minimap, e, world);
  if (p) iso.lookAtWorld(p.x, p.z);
});

function tryPick(e: PointerEvent): void {
  if (!world) return;
  const rect = canvas.getBoundingClientRect();
  pickNdc.x = ((e.clientX - rect.left) / rect.width) * 2 - 1;
  pickNdc.y = -((e.clientY - rect.top) / rect.height) * 2 + 1;
  pickRay.setFromCamera(pickNdc, iso.camera);
  const objs = [...people.values(), ...placeMeshes.values()];
  const hits = pickRay.intersectObjects(objs, true);
  const hit = hits.find((h) => h.object.userData.id);
  if (!hit) {
    selection = null;
    ui.show(null, world);
    return;
  }
  const { type, id } = hit.object.userData as { type: string; id: string };
  selection = type === "resident" ? { kind: "resident", id } : { kind: "place", id };
  ui.show(selection, world);
}

function tick(): void {
  requestAnimationFrame(tick);
  const dt = Math.min(clock.getDelta(), 0.05);
  const t = clock.elapsedTime;
  iso.panKeys(keys, dt);
  iso.update(dt);
  if (world) {
    const { phase } = dayNight.apply(world.timeOfDay, scene);
    ui.setClock(world, phase);
    const night = isNight(world.timeOfDay);
    setWindows(night);
    if (terrain) setLamps(terrain, night);
    for (const r of world.residents) {
      const g = people.get(r.id);
      if (g) syncCharacter(g, r, t);
    }
    for (const [id, sp] of speechTags) {
      if (performance.now() > sp.until) {
        people.get(id)?.remove(sp.obj);
        speechTags.delete(id);
      }
    }
    drawMinimap(minimap, world, { x: iso.target.x, z: iso.target.z });
    refreshHouseColors(world.places);
  }
  renderer.render(scene, iso.camera);
  labels.render(scene, iso.camera);
}

function refreshHouseColors(places: Place[]): void {
  for (const p of places) {
    if (p.kind !== "house") continue;
    const mesh = placeMeshes.get(p.id);
    if (!mesh) continue;
    const mat = houseBodyMaterial(mesh);
    if (mat) mat.color.set(p.accentColor);
  }
}

tick();
