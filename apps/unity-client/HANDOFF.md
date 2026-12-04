# Handoff for the next agent

Josef wants a **Unity 6 LTS + URP** client that looks like the attached stylized village reference (coral/teal roofs, tan plaster, pale cream cobble, tiered fountain, rounded trees, saturated lighting). Branch: `cursor/unity-client-8bd7` off `main`. **Do not continue PR #2 / Three.js restyling.** Server/shared/bot API stay unchanged.

## License (solved on this VM)

Unity 6000.3.30f1 Linux editor is at `/home/ubuntu/Unity/Hub/Editor/6000.3.30f1/Editor/Unity`.

A fresh Unity ID (email + password, no 2FA) activated **Unity Personal** via `Unity.Licensing.Client --activate-all --include-personal` then `--activate-ulf`. Entitlement file: `~/.config/unity3d/Unity/licenses/UnityEntitlementLicense.xml`.

`unity auth login` is browser/OAuth only — do not use it headless. Never print `UNITY_PASSWORD`. Editor `-nographics` still wants `com.unity.editor.headless`; capture uses `xvfb-run` + `-force-glcore` instead.

```bash
export PATH="$HOME/.local/bin:$PATH"
export UNITY_NON_INTERACTIVE=1
pnpm --filter @neuralis/server start   # :8787 /ws and /api/v1/world
bash apps/unity-client/scripts/capture-shots.sh
```

Shots land in `apps/unity-client/Shots/` and `/opt/cursor/artifacts/`:

- `day-overview.png`
- `closeup-fountain.png`
- `closeup-houses.png`
- `night.png`

## What is in this branch

- URP 17 (`PC_RPAsset` / `PC_Renderer`): SSAO, bloom, ACES, soft shadows.
- StylizedKit village from the live 19×19 snapshot: gabled coral/teal roofs, tan plaster, cream cobble, 2-tier fountain + cube tree, teal benches/lamps, cart, stepped gate, rounded trees, street fillers toward the south gate.
- KayKit adventurers as residents (~1/3 storey). Input System 1.15.0 (1.12.0 failed `ReservedCFE`).
- Iso RTS camera, day/night, HUD hidden in capture, `/ws` client. Three.js client kept.

## Remaining visual gaps vs the reference

- Gate is a stepped-box arch with side towers, not a smooth round plaster tunnel.
- Clouds rarely read against the procedural sky; horizon still a bit hazy.
- Cobble is pale and low-noise, not a visible stone pattern.
- Facades are boxes + gables + windows, denser than the first placeholders but simpler than the reference kit (dormers, stone window frames, packed 2-storey street).
- KayKit dungeon heroes, not village NPCs; a few idle poses still look off.
- Night cobble goes purple-gray and windows glow only weakly; lamp pools are faint.
- Cube-tree voxels are larger/sparser than the reference splash.
