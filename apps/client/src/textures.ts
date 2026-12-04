import * as THREE from "three";

function canvas(size: number): { c: HTMLCanvasElement; ctx: CanvasRenderingContext2D } {
  const c = document.createElement("canvas");
  c.width = size;
  c.height = size;
  const ctx = c.getContext("2d");
  if (!ctx) throw new Error("no 2d context");
  return { c, ctx };
}

function hash(n: number): number {
  const s = Math.sin(n * 12.9898) * 43758.5453;
  return s - Math.floor(s);
}

function wrap(tex: THREE.CanvasTexture, repeat = 4): THREE.CanvasTexture {
  tex.wrapS = THREE.RepeatWrapping;
  tex.wrapT = THREE.RepeatWrapping;
  tex.repeat.set(repeat, repeat);
  tex.colorSpace = THREE.SRGBColorSpace;
  tex.anisotropy = 4;
  tex.needsUpdate = true;
  return tex;
}

export interface Atlas {
  grass: THREE.CanvasTexture;
  dirt: THREE.CanvasTexture;
  asphalt: THREE.CanvasTexture;
  concrete: THREE.CanvasTexture;
  brick: THREE.CanvasTexture;
  plaster: THREE.CanvasTexture;
  roof: THREE.CanvasTexture;
  metal: THREE.CanvasTexture;
  wood: THREE.CanvasTexture;
  bark: THREE.CanvasTexture;
}

export function makeAtlas(): Atlas {
  return {
    grass: wrap(solid(256, "#8fd45c", "#7bc44e"), 6),
    dirt: wrap(solid(128, "#e8c49a", "#d2ae86"), 4),
    asphalt: wrap(cobble(), 8),
    concrete: wrap(cobble(), 6),
    brick: wrap(solid(64, "#e8c49a", "#efd2b0"), 2),
    plaster: wrap(solid(64, "#f3d5b8", "#ead0b4"), 2),
    roof: wrap(solid(64, "#e07a7a", "#d45b6a"), 2),
    metal: wrap(solid(64, "#c5d0da", "#d7e0ea"), 2),
    wood: wrap(wood(), 3),
    bark: wrap(solid(64, "#e0b07a", "#c99660"), 2),
  };
}

function solid(size: number, a: string, b: string): THREE.CanvasTexture {
  const { c, ctx } = canvas(size);
  ctx.fillStyle = a;
  ctx.fillRect(0, 0, size, size);
  ctx.fillStyle = b;
  ctx.globalAlpha = 0.18;
  for (let i = 0; i < 24; i++) {
    ctx.fillRect(hash(i) * size, hash(i + 3) * size, 18, 12);
  }
  ctx.globalAlpha = 1;
  return new THREE.CanvasTexture(c);
}

function cobble(): THREE.CanvasTexture {
  const { c, ctx } = canvas(256);
  ctx.fillStyle = "#e9eef4";
  ctx.fillRect(0, 0, 256, 256);
  ctx.strokeStyle = "rgba(190, 202, 214, 0.55)";
  ctx.lineWidth = 2;
  const s = 32;
  for (let y = 0; y < 8; y++) {
    for (let x = 0; x < 8; x++) {
      const ox = y % 2 ? s / 2 : 0;
      ctx.strokeRect(x * s + ox + 1, y * s + 1, s - 3, s - 3);
    }
  }
  return new THREE.CanvasTexture(c);
}

function wood(): THREE.CanvasTexture {
  const { c, ctx } = canvas(128);
  ctx.fillStyle = "#d2ae86";
  ctx.fillRect(0, 0, 128, 128);
  ctx.strokeStyle = "rgba(180, 140, 90, 0.35)";
  for (let y = 8; y < 128; y += 16) {
    ctx.beginPath();
    ctx.moveTo(0, y);
    ctx.lineTo(128, y + 2);
    ctx.stroke();
  }
  return new THREE.CanvasTexture(c);
}

export function std(
  map: THREE.Texture,
  color: number | string = 0xffffff,
  _roughness = 0.85,
  _metalness = 0,
): THREE.MeshLambertMaterial {
  return new THREE.MeshLambertMaterial({ map, color });
}
