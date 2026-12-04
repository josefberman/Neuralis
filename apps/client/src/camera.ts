import * as THREE from "three";

const ELEVATION = THREE.MathUtils.degToRad(38);
const START_AZIMUTH = THREE.MathUtils.degToRad(45);

export class IsoCamera {
  readonly camera: THREE.PerspectiveCamera;
  readonly target = new THREE.Vector3(38, 0, 38);
  azimuth = START_AZIMUTH;
  distance = 84;
  private rotatingTo: number | null = null;

  constructor(aspect: number) {
    this.camera = new THREE.PerspectiveCamera(32, aspect, 0.4, 520);
    this.apply();
  }

  setAspect(aspect: number): void {
    this.camera.aspect = aspect;
    this.camera.updateProjectionMatrix();
  }

  zoom(delta: number): void {
    this.distance = THREE.MathUtils.clamp(this.distance * (1 + delta), 22, 130);
  }

  rotateStep(dir: 1 | -1): void {
    const quarter = Math.PI / 2;
    const current = this.rotatingTo ?? this.azimuth;
    this.rotatingTo = current + dir * quarter;
  }

  reset(): void {
    this.azimuth = START_AZIMUTH;
    this.rotatingTo = null;
    this.distance = 84;
    this.target.set(38, 0, 38);
  }

  panScreen(dx: number, dy: number): void {
    const right = new THREE.Vector3();
    const forward = new THREE.Vector3();
    this.camera.getWorldDirection(forward);
    forward.y = 0;
    forward.normalize();
    right.crossVectors(forward, new THREE.Vector3(0, 1, 0)).normalize();
    const scale = this.distance * 0.0018;
    this.target.addScaledVector(right, -dx * scale);
    this.target.addScaledVector(forward, dy * scale);
  }

  panKeys(keys: { w: boolean; a: boolean; s: boolean; d: boolean }, dt: number): void {
    const speed = this.distance * 0.9 * dt;
    let x = 0;
    let y = 0;
    if (keys.w) y -= 1;
    if (keys.s) y += 1;
    if (keys.a) x -= 1;
    if (keys.d) x += 1;
    if (x || y) this.panScreen(x * speed * 18, y * speed * 18);
  }

  lookAtWorld(x: number, z: number): void {
    this.target.set(x, 0, z);
  }

  update(dt: number): void {
    if (this.rotatingTo !== null) {
      const diff = shortestAngle(this.rotatingTo - this.azimuth);
      const step = Math.sign(diff) * Math.min(Math.abs(diff), 3.2 * dt);
      this.azimuth += step;
      if (Math.abs(shortestAngle(this.rotatingTo - this.azimuth)) < 0.002) {
        this.azimuth = this.rotatingTo;
        this.rotatingTo = null;
      }
    }
    this.apply();
  }

  private apply(): void {
    const r = this.distance;
    const x = this.target.x + Math.sin(this.azimuth) * Math.cos(ELEVATION) * r;
    const y = this.target.y + Math.sin(ELEVATION) * r;
    const z = this.target.z + Math.cos(this.azimuth) * Math.cos(ELEVATION) * r;
    this.camera.position.set(x, y, z);
    this.camera.lookAt(this.target);
    this.camera.updateProjectionMatrix();
  }
}

function shortestAngle(a: number): number {
  while (a > Math.PI) a -= Math.PI * 2;
  while (a < -Math.PI) a += Math.PI * 2;
  return a;
}
