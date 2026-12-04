# Handoff for the next agent

Josef wants a **Unity 6 LTS + URP** client that looks like the attached stylized village reference (coral/teal roofs, tan plaster, pale cream cobble, tiered fountain, rounded trees, saturated lighting). Branch: `cursor/unity-village-polish-1492` off latest `main` (PR #3 squash `68306ac`). **Do not continue PR #2 / Three.js restyling.** Server/shared/bot API stay unchanged.

## License (solved on this VM)

Unity 6000.3.30f1 Linux editor is at `/home/ubuntu/Unity/Hub/Editor/6000.3.30f1/Editor/Unity`.

A fresh Unity ID (email + password, no 2FA) activated **Unity Personal** via `Unity.Licensing.Client --activate-all --include-personal` then `--activate-ulf`. Entitlement file: `~/.config/unity3d/Unity/licenses/UnityEntitlementLicense.xml`.

Never print `UNITY_PASSWORD`. Capture uses `xvfb-run` + `-force-glcore`.

```bash
export PATH="$HOME/.local/bin:$PATH"
export UNITY_NON_INTERACTIVE=1
pnpm --filter @neuralis/server start
bash apps/unity-client/scripts/fetch-vendor.sh   # Git LFS pull + ThirdParty → Assets/Vendor
bash apps/unity-client/scripts/capture-shots.sh
```

CC0 meshes live in `apps/unity-client/ThirdParty/` (Git LFS). `fetch-vendor.sh` and `ProjectSetup.Configure` copy them to `Assets/Vendor/` so a clean clone renders the same scene. Do not commit `Temp/` or `Library/`.

Shots: `apps/unity-client/Shots/{day-overview,street-toward-gate,closeup-fountain,closeup-houses,night}.png` and `/opt/cursor/artifacts/`.
