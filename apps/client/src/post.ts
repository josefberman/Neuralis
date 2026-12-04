import * as THREE from "three";
import { EffectComposer } from "three/addons/postprocessing/EffectComposer.js";
import { OutputPass } from "three/addons/postprocessing/OutputPass.js";
import { RenderPass } from "three/addons/postprocessing/RenderPass.js";
import { ShaderPass } from "three/addons/postprocessing/ShaderPass.js";
import { UnrealBloomPass } from "three/addons/postprocessing/UnrealBloomPass.js";

const GradeShader = {
  uniforms: {
    tDiffuse: { value: null },
    warmth: { value: 0.1 },
    contrast: { value: 1.08 },
    vignette: { value: 0.22 },
    saturation: { value: 1.12 },
  },
  vertexShader: `
    varying vec2 vUv;
    void main() {
      vUv = uv;
      gl_Position = projectionMatrix * modelViewMatrix * vec4(position, 1.0);
    }
  `,
  fragmentShader: `
    uniform sampler2D tDiffuse;
    uniform float warmth;
    uniform float contrast;
    uniform float vignette;
    uniform float saturation;
    varying vec2 vUv;
    void main() {
      vec4 c = texture2D(tDiffuse, vUv);
      c.rgb = (c.rgb - 0.5) * contrast + 0.5;
      c.r += warmth * 0.07;
      c.b -= warmth * 0.04;
      float g = dot(c.rgb, vec3(0.2126, 0.7152, 0.0722));
      c.rgb = mix(vec3(g), c.rgb, saturation);
      float d = distance(vUv, vec2(0.5));
      c.rgb *= 1.0 - smoothstep(0.42, 1.05, d) * vignette;
      gl_FragColor = c;
    }
  `,
};

export class PostStack {
  readonly composer: EffectComposer;
  readonly bloom: UnrealBloomPass;
  readonly grade: ShaderPass;

  constructor(renderer: THREE.WebGLRenderer, scene: THREE.Scene, camera: THREE.Camera) {
    this.composer = new EffectComposer(renderer);
    this.composer.addPass(new RenderPass(scene, camera));
    this.bloom = new UnrealBloomPass(new THREE.Vector2(innerWidth || 1, innerHeight || 1), 0.14, 0.55, 0.78);
    this.composer.addPass(this.bloom);
    this.composer.addPass(new OutputPass());
    this.grade = new ShaderPass(GradeShader);
    this.composer.addPass(this.grade);
  }

  setSize(w: number, h: number): void {
    this.composer.setSize(w, h);
  }

  applyNight(night: boolean, dusk: boolean): void {
    this.bloom.strength = night ? 0.72 : dusk ? 0.32 : 0.1;
    this.bloom.threshold = night ? 0.38 : dusk ? 0.62 : 0.82;
    const u = this.grade.uniforms as {
      warmth: { value: number };
      contrast: { value: number };
      saturation: { value: number };
      vignette: { value: number };
    };
    u.warmth.value = night ? 0.04 : dusk ? 0.2 : 0.1;
    u.contrast.value = night ? 1.05 : 1.08;
    u.saturation.value = night ? 0.95 : 1.12;
    u.vignette.value = night ? 0.34 : 0.2;
  }

  render(): void {
    this.composer.render();
  }
}
