import * as THREE from "three";
import { clockFromMinutes } from "@neuralis/shared";

export class DayNight {
  readonly hemi: THREE.HemisphereLight;
  readonly sun: THREE.DirectionalLight;
  readonly moon: THREE.DirectionalLight;
  readonly ambient: THREE.AmbientLight;

  constructor(scene: THREE.Scene) {
    this.hemi = new THREE.HemisphereLight(0x9ec9ff, 0x3d4a28, 0.55);
    scene.add(this.hemi);

    this.ambient = new THREE.AmbientLight(0xfff2d8, 0.18);
    scene.add(this.ambient);

    this.sun = new THREE.DirectionalLight(0xfff1d0, 1.15);
    this.sun.castShadow = true;
    this.sun.shadow.mapSize.set(2048, 2048);
    this.sun.shadow.camera.near = 1;
    this.sun.shadow.camera.far = 160;
    const e = 48;
    this.sun.shadow.camera.left = -e;
    this.sun.shadow.camera.right = e;
    this.sun.shadow.camera.top = e;
    this.sun.shadow.camera.bottom = -e;
    this.sun.shadow.bias = -0.0008;
    scene.add(this.sun);
    scene.add(this.sun.target);

    this.moon = new THREE.DirectionalLight(0xa8b8ff, 0.18);
    this.moon.castShadow = false;
    scene.add(this.moon);
  }

  apply(timeOfDay: number, scene: THREE.Scene): { phase: string; sky: number } {
    const { hour, minute } = clockFromMinutes(timeOfDay);
    const h = hour + minute / 60;
    const sky = skyColor(h);
    scene.background = new THREE.Color(sky);
    scene.fog = new THREE.Fog(sky, 120, 260);

    const dayFactor = clamp01(Math.sin(((h - 6) / 12) * Math.PI));
    const night = h < 5.5 || h > 20.2 ? 1 : h < 7 ? (7 - h) / 1.5 : h > 18.5 ? (h - 18.5) / 1.7 : 0;

    this.sun.intensity = 0.35 + dayFactor * 1.25;
    this.hemi.intensity = 0.38 + dayFactor * 0.5;
    this.ambient.intensity = 0.16 + dayFactor * 0.2;
    this.moon.intensity = 0.12 + night * 0.32;

    const az = ((h / 24) * Math.PI * 2) - Math.PI / 2;
    const elev = THREE.MathUtils.degToRad(-10 + dayFactor * 62);
    const r = 70;
    this.sun.position.set(38 + Math.cos(az) * r, 8 + Math.sin(elev) * 55, 38 + Math.sin(az) * r);
    this.sun.target.position.set(38, 0, 38);
    this.moon.position.set(38 - Math.cos(az) * r, 28, 38 - Math.sin(az) * r);

    this.sun.color.set(h < 8 || h > 17 ? 0xffc08a : 0xfff1d0);
    return { phase: phaseName(h), sky };
  }
}

export function isNight(timeOfDay: number): boolean {
  const { hour } = clockFromMinutes(timeOfDay);
  return hour < 6 || hour >= 20;
}

function phaseName(h: number): string {
  if (h < 5) return "Night";
  if (h < 7) return "Dawn";
  if (h < 12) return "Morning";
  if (h < 17) return "Afternoon";
  if (h < 20) return "Dusk";
  return "Night";
}

function skyColor(h: number): number {
  const night = 0x0b1220;
  const dawn = 0xc47a4a;
  const day = 0x7eafd4;
  const dusk = 0xd07a48;
  if (h < 5) return night;
  if (h < 7) return lerpHex(night, dawn, (h - 5) / 2);
  if (h < 8) return lerpHex(dawn, day, h - 7);
  if (h < 17) return day;
  if (h < 19) return lerpHex(day, dusk, (h - 17) / 2);
  if (h < 21) return lerpHex(dusk, night, (h - 19) / 2);
  return night;
}

function lerpHex(a: number, b: number, t: number): number {
  const ca = new THREE.Color(a);
  const cb = new THREE.Color(b);
  return ca.lerp(cb, clamp01(t)).getHex();
}

function clamp01(n: number): number {
  return Math.max(0, Math.min(1, n));
}
