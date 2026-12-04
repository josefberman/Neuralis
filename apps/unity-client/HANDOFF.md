# Handoff for the next agent

Josef wants a **Unity 6 LTS + URP** client that looks like the attached stylized village reference (coral/teal roofs, tan plaster, pale cream cobble, tiered fountain, rounded trees, saturated lighting). Branch: `cursor/unity-client-8bd7` off `main`. **Do not continue PR #2 / Three.js restyling.**

## License blocker (this VM)

`UNITY_EMAIL` (17 chars, has `@`) and `UNITY_PASSWORD` (16 chars) **were set**. `UNITY_LICENSE` was **not**. Password was not printed.

Unity 6.3.30f1 Linux editor **is installed** at:

`/home/ubuntu/Unity/Hub/Editor/6000.3.30f1/Editor/Unity`

Activation failed:

| Step | Result |
| --- | --- |
| `unity install 6000.3.30f1 --headless` | Error: *no headless Editor for this platform*. Use the regular Linux editor + `xvfb-run`. |
| Editor `-username` / `-password` `-batchmode -nographics` | `https://core.cloud.unity3d.com/api/login` → **HTTP 401** `Failed to login - please check your username or password` (3 tries). Log: `/tmp/unity-login.log` (password redacted in the log as `(hidden)`). |
| `unity auth login` | Browser OAuth URL only. `--non-interactive` → *Sign-in cancelled.* Service accounts **cannot** activate licenses. |
| `unity license activate --personal --accept-eula` | *Sign in with unity auth login…* |
| Editor / `unity projects create` | **exit 198** licensing failure. No import, no Play Mode, no screenshots. |

Likely cause: Unity ID **2FA**, **browser-only** login, or a password the legacy Connect API rejects.

**Josef needs one of:**

1. `Unity_lic.ulf` (Hub → Licenses → Add Personal) as secret **`UNITY_LICENSE`**, then:

   ```bash
   unity license activate --file "$UNITY_LICENSE" --accept-eula
   # or write the secret to a temp .ulf and pass --file
   ```

2. A Unity ID that can use email/password without 2FA, secrets attached at **agent start**.

3. Run capture locally with a licensed editor:

   ```bash
   pnpm --filter @neuralis/server dev
   bash apps/unity-client/scripts/capture-shots.sh
   ```

Check secrets (never print the password):

```bash
[ -n "$UNITY_EMAIL" ] && echo EMAIL_SET len=${#UNITY_EMAIL} || echo EMAIL_UNSET
[ -n "$UNITY_PASSWORD" ] && echo PASS_SET len=${#UNITY_PASSWORD} || echo PASS_UNSET
[ -n "$UNITY_LICENSE" ] && echo LICENSE_SET len=${#UNITY_LICENSE} || echo LICENSE_UNSET
```

## After a license is active

```bash
export PATH="$HOME/.local/bin:$PATH"
EDITOR=/home/ubuntu/Unity/Hub/Editor/6000.3.30f1/Editor/Unity
# if ULF provided:
# printf '%s' "$UNITY_LICENSE" > /tmp/Unity_lic.ulf
# unity license activate --file /tmp/Unity_lic.ulf --accept-eula
unity license status
pnpm --filter @neuralis/server start   # or dev
bash apps/unity-client/scripts/capture-shots.sh
```

`CaptureShots.Run` copies `ThirdParty/` → `Assets/Vendor/`, builds the village from `GET /api/v1/world`, writes:

- `apps/unity-client/Shots/day-overview.png`
- `apps/unity-client/Shots/closeup-fountain.png`
- `apps/unity-client/Shots/closeup-houses.png`
- `apps/unity-client/Shots/night.png`

plus `/opt/cursor/artifacts/`. **Review vs the reference and iterate** (no placeholder cubes, no inverted roofs). Put residents on the plaza for the shots (already done in `CaptureShots.StageForShots`).

## What is already in this branch

- Full URP 3D template project files (`Packages/`, `ProjectSettings/`, `Assets/Settings/` with **SSAO** on `PC_Renderer`, bloom + ACES on `SampleSceneProfile`, soft shadows).
- Stylized village builder (gabled coral/teal roofs, cream cobbles, 3-tier fountain + cube tree, benches, lamps, cart, gate).
- Vendor auto-wire (KayKit homes/props, Kenney `tree_blocks` / rounded pines, adventurer GLBs via glTFast).
- Iso RTS camera, day/night, HUD, `/ws` client + WebGL `TownWebSocket.jslib`.
- CC0 meshes in `ThirdParty/` (see CREDITS). Three.js client **kept**. Server/shared **untouched**.

## Still blocked on a license

- First Editor import of `ThirdParty/` → `Assets/Vendor/`
- Live Play Mode against the Node server
- Screenshot loop vs the reference
- Any mesh/material iteration those shots would force
