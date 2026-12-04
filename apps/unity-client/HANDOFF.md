# Handoff for the next agent

Josef wants a **Unity 6 LTS + URP** client that looks like the attached stylized village reference (coral/teal roofs, tan plaster, pale cream cobble, tiered fountain, rounded trees, saturated lighting). Branch: `cursor/unity-client-8bd7` off `main`. **Do not continue PR #2 / Three.js restyling.**

## Blocker on the previous VM

`UNITY_EMAIL` and `UNITY_PASSWORD` were **not set**. Cursor cloud-agent secrets are injected only when an agent **starts**. This VM installed the Unity CLI (`~/.local/bin/unity` 1.3.0) but could not sign in or activate Personal (`unity auth status` → `NOT_SIGNED_IN`, `unity license` → empty).

Do **not** print the password. Check with:

```bash
[ -n "$UNITY_EMAIL" ] && echo EMAIL_SET len=${#UNITY_EMAIL} || echo EMAIL_UNSET
[ -n "$UNITY_PASSWORD" ] && echo PASS_SET len=${#UNITY_PASSWORD} || echo PASS_UNSET
```

## Activate (Personal)

Unity Personal **cannot** use the old `.alf`/`.ulf` web form. Hub/CLI login is required.

```bash
export PATH="$HOME/.local/bin:$PATH"
curl -fsSL https://unity.com/install.sh | bash   # if needed
unity install 6000.3.30f1 --headless -m webgl -y --accept-eula --cm
```

Headless username/password (Unity CLI `auth login` only opens a browser or takes a **service account**, and service accounts **cannot** activate licenses):

```bash
EDITOR=$(find "$HOME/Unity/Hub/Editor" -name Unity -type f | head -1)
xvfb-run -a "$EDITOR" -batchmode -nographics -quit \
  -username "$UNITY_EMAIL" -password "$UNITY_PASSWORD" \
  -logfile /tmp/unity-login.log
unity license activate --personal --accept-eula
unity license status
```

Then `bash apps/unity-client/scripts/bootstrap-unity.sh`.

If login still fails, Josef needs to provide a `Unity_lic.ulf` (from Hub → Licenses → Add Personal on any machine) as `UNITY_LICENSE`, or confirm the Unity ID email/password secrets are attached to the **new** agent run.

## What is already in this branch

- Viewer scripts that speak `GET /ws` `{ type: "snapshot", world }` (same payload as `apps/client/src/net.ts`). Server/shared **untouched**.
- Iso RTS camera, day/night, HUD (clock / phase / POP / lots / comms), resident interpolation, speech.
- CC0 vendor meshes in `ThirdParty/` (see CREDITS).
- Three.js client **kept**.

## What you must still do

1. License + install Unity 6 LTS URP project files into `apps/unity-client`.
2. Copy `ThirdParty/` → `Assets/Vendor/`, import, make prefabs.
3. Wire `TownBuilder` prefabs:
   - Houses: KayKit `building_home_A_{red,green,blue,yellow}` (roof colors ≈ coral/teal/navy/terracotta).
   - Town hall: `building_castle_*` or `building_church_*`.
   - Cafe: `building_tavern_*`. Workshop: `building_blacksmith_*`. Library: `building_church_*`.
   - Plaza water: KayKit `building_well_*` plus a water plane; assemble a **multi-tier fountain** from Quaternius modular bits if the well reads as a well.
   - Trees: Kenney Nature Kit rounded trees on the outer grass ring.
   - Roads/plaza: pale cream; prefer Quaternius floor/plaster or a light cobble material, not dark gravel.
4. Scale residents to ~⅓ of a storey vs doors (`ResidentView.residentScale`, start ~0.42).
5. URP renderer: soft shadows, SSAO, bloom, color grading, light fog only.
6. Run against the live server. Capture **day overview, close-up (≥2 yaws), night**. Self-review vs the reference. No blocky placeholders in the shipped shots.
7. WebGL: replace `TownSocket` (`ClientWebSocket` is not WebGL-safe).
8. Open/update the PR with screenshot artifacts. Title can be “Unity village client”. Base `main`.

## Do not

- Do not commit Synty or other paid packs.
- Do not change `apps/server` or `packages/shared`.
- Do not merge leftover Three.js work from `cursor/generals-visual-upgrade-8bd7` (stash exists on that branch: `wip threejs visual pass (abandoned; Unity rebuild)`).
