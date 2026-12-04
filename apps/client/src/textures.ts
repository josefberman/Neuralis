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

function noise(x: number, y: number): number {
  const xi = Math.floor(x);
  const yi = Math.floor(y);
  const xf = x - xi;
  const yf = y - yi;
  const u = xf * xf * (3 - 2 * xf);
  const v = yf * yf * (3 - 2 * yf);
  const n00 = hash(xi * 13.1 + yi * 7.7);
  const n10 = hash((xi + 1) * 13.1 + yi * 7.7);
  const n01 = hash(xi * 13.1 + (yi + 1) * 7.7);
  const n11 = hash((xi + 1) * 13.1 + (yi + 1) * 7.7);
  return n00 * (1 - u) * (1 - v) + n10 * u * (1 - v) + n01 * (1 - u) * v + n11 * u * v;
}

function fbm(x: number, y: number): number {
  return noise(x, y) * 0.5 + noise(x * 2.1, y * 2.1) * 0.3 + noise(x * 4.3, y * 4.3) * 0.2;
}

function fillNoise(
  ctx: CanvasRenderingContext2D,
  size: number,
  paint: (n: number, x: number, y: number) => [number, number, number],
  scale = 0.04,
): void {
  const img = ctx.createImageData(size, size);
  const d = img.data;
  for (let y = 0; y < size; y++) {
    for (let x = 0; x < size; x++) {
      const n = fbm(x * scale, y * scale);
      const [r, g, b] = paint(n, x, y);
      const i = (y * size + x) * 4;
      d[i] = r;
      d[i + 1] = g;
      d[i + 2] = b;
      d[i + 3] = 255;
    }
  }
  ctx.putImageData(img, 0, 0);
}

function wrap(tex: THREE.CanvasTexture, repeat = 4): THREE.CanvasTexture {
  tex.wrapS = THREE.RepeatWrapping;
  tex.wrapT = THREE.RepeatWrapping;
  tex.repeat.set(repeat, repeat);
  tex.colorSpace = THREE.SRGBColorSpace;
  tex.anisotropy = 8;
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
    grass: wrap(grassTex(), 8),
    dirt: wrap(dirtTex(), 6),
    asphalt: wrap(asphaltTex(), 3),
    concrete: wrap(concreteTex(), 4),
    brick: wrap(brickTex(), 3),
    plaster: wrap(plasterTex(), 2),
    roof: wrap(roofTex(), 4),
    metal: wrap(metalTex(), 3),
    wood: wrap(woodTex(), 3),
    bark: wrap(barkTex(), 2),
  };
}

function grassTex(): THREE.CanvasTexture {
  const { c, ctx } = canvas(256);
  fillNoise(ctx, 256, (n, x, y) => {
    const clump = noise(x * 0.09, y * 0.09);
    const r = 52 + n * 38 + clump * 18;
    const g = 88 + n * 55 + clump * 22;
    const b = 32 + n * 22;
    return [r, g, b];
  }, 0.08);
  ctx.globalAlpha = 0.18;
  for (let i = 0; i < 40; i++) {
    ctx.fillStyle = i % 2 ? "#6b8f3a" : "#3a5c24";
    ctx.beginPath();
    ctx.ellipse(hash(i * 3) * 256, hash(i * 9) * 256, 18, 10, hash(i) * 6, 0, Math.PI * 2);
    ctx.fill();
  }
  ctx.globalAlpha = 1;
  return new THREE.CanvasTexture(c);
}

function dirtTex(): THREE.CanvasTexture {
  const { c, ctx } = canvas(256);
  fillNoise(ctx, 256, (n) => {
    const r = 92 + n * 50;
    const g = 72 + n * 32;
    const b = 42 + n * 18;
    return [r, g, b];
  }, 0.07);
  return new THREE.CanvasTexture(c);
}

function asphaltTex(): THREE.CanvasTexture {
  const { c, ctx } = canvas(256);
  fillNoise(ctx, 256, (n, x, y) => {
    const stain = noise(x * 0.02, y * 0.12);
    const crack = Math.abs(noise(x * 0.2, y * 0.015) - 0.5) < 0.02 ? 18 : 0;
    const r = 48 + n * 28 - stain * 14 - crack;
    return [r, r * 0.98, r * 0.94];
  }, 0.12);
  ctx.strokeStyle = "rgba(20,18,16,0.35)";
  ctx.lineWidth = 1;
  for (let i = 0; i < 12; i++) {
    ctx.beginPath();
    ctx.moveTo(hash(i) * 256, hash(i + 4) * 256);
    ctx.quadraticCurveTo(hash(i + 1) * 256, hash(i + 2) * 256, hash(i + 3) * 256, hash(i + 5) * 256);
    ctx.stroke();
  }
  return new THREE.CanvasTexture(c);
}

function concreteTex(): THREE.CanvasTexture {
  const { c, ctx } = canvas(256);
  fillNoise(ctx, 256, (n) => {
    const v = 150 + n * 40;
    return [v, v * 0.97, v * 0.9];
  }, 0.1);
  ctx.strokeStyle = "rgba(90,88,80,0.35)";
  ctx.lineWidth = 2;
  ctx.strokeRect(2, 2, 252, 252);
  ctx.beginPath();
  ctx.moveTo(128, 0);
  ctx.lineTo(128, 256);
  ctx.moveTo(0, 128);
  ctx.lineTo(256, 128);
  ctx.stroke();
  return new THREE.CanvasTexture(c);
}

function brickTex(): THREE.CanvasTexture {
  const { c, ctx } = canvas(256);
  ctx.fillStyle = "#6a3b32";
  ctx.fillRect(0, 0, 256, 256);
  const bw = 32;
  const bh = 16;
  for (let y = 0; y < 16; y++) {
    const off = y % 2 ? bw / 2 : 0;
    for (let x = -1; x < 10; x++) {
      const n = hash(x * 11 + y * 17);
      ctx.fillStyle = `rgb(${110 + n * 40},${55 + n * 20},${42 + n * 12})`;
      ctx.fillRect(x * bw + off + 1, y * bh + 1, bw - 2, bh - 2);
    }
  }
  return new THREE.CanvasTexture(c);
}

function plasterTex(): THREE.CanvasTexture {
  const { c, ctx } = canvas(256);
  fillNoise(ctx, 256, (n, x, y) => {
    const streak = noise(x * 0.2, y * 0.01);
    const stain = noise(x * 0.03, y * 0.03);
    const v = 210 + n * 25 - stain * 30 - streak * 12;
    return [v, v * 0.96, v * 0.88];
  }, 0.06);
  return new THREE.CanvasTexture(c);
}

function roofTex(): THREE.CanvasTexture {
  const { c, ctx } = canvas(256);
  ctx.fillStyle = "#6b2e22";
  ctx.fillRect(0, 0, 256, 256);
  for (let y = 0; y < 16; y++) {
    for (let x = 0; x < 8; x++) {
      const n = hash(x + y * 8);
      ctx.fillStyle = `rgb(${90 + n * 50},${40 + n * 18},${32 + n * 10})`;
      const ox = y % 2 ? 16 : 0;
      ctx.beginPath();
      ctx.moveTo(x * 32 + ox, y * 16);
      ctx.lineTo(x * 32 + 16 + ox, y * 16 + 16);
      ctx.lineTo(x * 32 + 32 + ox, y * 16);
      ctx.closePath();
      ctx.fill();
    }
  }
  return new THREE.CanvasTexture(c);
}

function metalTex(): THREE.CanvasTexture {
  const { c, ctx } = canvas(256);
  fillNoise(ctx, 256, (n, x) => {
    const rib = Math.sin(x * 0.4) * 12;
    const v = 96 + n * 40 + rib;
    return [v, v * 1.02, v * 1.05];
  }, 0.15);
  return new THREE.CanvasTexture(c);
}

function woodTex(): THREE.CanvasTexture {
  const { c, ctx } = canvas(256);
  fillNoise(ctx, 256, (n, x, y) => {
    const grain = Math.sin(y * 0.4 + noise(x * 0.05, y * 0.01) * 8) * 14;
    const r = 118 + n * 30 + grain;
    const g = 78 + n * 18 + grain * 0.5;
    const b = 42 + n * 10;
    return [r, g, b];
  }, 0.05);
  return new THREE.CanvasTexture(c);
}

function barkTex(): THREE.CanvasTexture {
  const { c, ctx } = canvas(128);
  fillNoise(ctx, 128, (n, x) => {
    const rib = Math.sin(x * 0.8) * 10;
    const r = 72 + n * 30 + rib;
    return [r, r * 0.7, r * 0.45];
  }, 0.2);
  return new THREE.CanvasTexture(c);
}

export function std(
  map: THREE.Texture,
  color: number | string = 0xffffff,
  roughness = 0.85,
  metalness = 0,
): THREE.MeshStandardMaterial {
  return new THREE.MeshStandardMaterial({
    map,
    color,
    roughness,
    metalness,
  });
}
