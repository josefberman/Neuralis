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
- `street-toward-gate.png` (reference-style low angle)
- `closeup-fountain.png`
- `closeup-houses.png`
- `night.png`

Do **not** commit `Assets/Vendor/` (CC0 meshes, local import only) or `Temp/`.

## What is in this branch

- URP 17 (`PC_RPAsset` / `PC_Renderer`): SSAO, bloom, ACES, 4-cascade shadows.
- KayKit hex homes with `Neuralis/BuildingTwoTone` (coral/teal roofs, peach walls, arched windows, chimneys).
- Procedural round-arch plaster gate + crenellated towers at tile 9,15.
- Two-tier fountain with turquoise water on top of the basin (solid rims used to hide it), cube-splash tree inside.
- Flagstone cobble (albedo + normal + AO), cinematic low sun, cool fill, street fillers.
- Pack props: wagon with round wheels, barrels, flower beds, banners. Unlit horizon clouds.
- Residents: Mage (weapons stripped) mixed with blocky humanoids. Night: lamp pools + per-house window point lights.
- Capture cameras: RTS overview + street-toward-gate.

## Remaining visual gaps vs the reference

- Cobble reads sandy-beige, not the reference's pale cream-white plaza; stones are a regular plus pattern, not large irregular flagstones.
- Day sky is still a dark procedural navy; clouds read in the street/night shots, not the overview.
- Gate opening is a true arch mesh but still reads boxy from the street; towers are simple crenellated boxes, not packed castle modules.
- Water is flat unlit turquoise, no specular shine / depth.
- KayKit hex houses are the right *family* (gables, arches, chimneys) but not a dense plaster street wall with dormers, corbels, and stone bases.
- Cube-tree voxels are chunkier than the reference splash.
- Residents: blocky humanoids + one Mage; not Quaternius villagers with idle/walk. Mage can still show a held mesh.
- Night window *emission* on KayKit glass is weak (point-light pools do the work); sky is deep blue at the horizon, near-black at the zenith.
