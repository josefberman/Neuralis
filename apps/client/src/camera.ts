import * as THREE from "three";

const ELEVATION = THREE.MathUtils.degToRad(54);
const START_AZIMUTH = THREE.MathUtils.degToRad(45);

export class IsoCamera {
  readonly camera: THREE.OrthographicCamera;
  readonly target = new THREE.Vector3(38, 0, 38);
  azimuth = START_AZIMUTH;
  distance = 34;
  private aspect = 1;
  private rotatingTo: number | null = null;

  constructor(aspect: number) {
    this.camera = new THREE.OrthographicCamera(-1, 1, 1, -1, 0.1, 400);
    this.setAspect(aspect);
    this.apply();
  }

  setAspect(aspect: number): void {
    this.aspect = aspect;
    const h = this.distance;
    const w = h * aspect;
    this.camera.left = -w;
    this.camera.right = w;
    this.camera.top = h;
    this.camera.bottom = -h;
    this.camera.updateProjectionMatrix();
  }

  zoom(delta: number): void {
    this.distance = THREE.MathUtils.clamp(this.distance * (1 + delta), 16, 80);
    this.setAspect(this.aspect);
  }

  rotateStep(dir: 1 | -1): void {
    const quarter = Math.PI / 2;
    const current = this.rotatingTo ?? this.azimuth;
    this.rotatingTo = current + dir * quarter;
  }

  reset(): void {
    this.azimuth = START_AZIMUTH;
    this.rotatingTo = null;
    this.distance = 34;
    this.target.set(38, 0, 38);
    this.setAspect(this.aspect);
  }

  panScreen(dx: number, dy: number): void {
    const right = new THREE.Vector3();
    const forward = new THREE.Vector3();
    this.camera.getWorldDirection(forward);
    forward.y = 0;
    forward.normalize();
    right.crossVectors(forward, new THREE.Vector3(0, 1, 0)).normalize();
    const scale = this.distance * 0.0024;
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
    const r = 90;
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
