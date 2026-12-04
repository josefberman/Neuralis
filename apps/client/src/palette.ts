import * as THREE from "three";

export const P = {
  sky: 0x8ecdf2,
  skyNight: 0x1b2a4a,
  grass: 0x8fd45c,
  grassDark: 0x74c04a,
  cobble: 0xe9eef4,
  cobble2: 0xd7e0ea,
  tan: 0xe8c49a,
  peach: 0xf3d5b8,
  coral: 0xe07a7a,
  coralDeep: 0xd45b6a,
  teal: 0x4eae90,
  tealDeep: 0x3d8b74,
  jade: 0x7dcc8e,
  purple: 0x5c4a78,
  navy: 0x4a3f6e,
  wood: 0xd2ae86,
  cream: 0xf7f1e6,
  fountain: 0xf4f6f9,
  water: 0x8ed8dc,
  flower: 0xe85a4f,
  banner: 0xc45b7a,
  leaf: 0x57c07a,
  leaf2: 0x3fa866,
  trunk: 0xe0b07a,
  cloud: 0xffffff,
  window: 0x7a8a9c,
};

export function lamb(
  color: number | string,
  extra: THREE.MeshLambertMaterialParameters = {},
): THREE.MeshLambertMaterial {
  return new THREE.MeshLambertMaterial({ color, ...extra });
}
