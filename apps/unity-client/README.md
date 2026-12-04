# Neuralis Unity client

URP viewer for the existing Neuralis Node server. The simulation, SQLite store, WebSocket snapshot protocol, and bot API are unchanged. The Three.js client in `apps/client` stays in the repo.

## Status

Unity 6 LTS (`6000.3.30f1`) **is installed on the cloud VM**, and a 3D URP project (SSAO renderer feature, bloom / ACES volume, soft shadows) is checked in. **Personal license activation failed** (see below), so this agent could not import vendor meshes or capture screenshots.

### License failure (this run)

`UNITY_EMAIL` and `UNITY_PASSWORD` were present (email 17 chars with `@`, password 16 chars). They were **not** printed.

1. `unity install 6000.3.30f1 --headless` is not valid on Linux: *“Unity 6000.3.30f1 has no headless Editor for this platform.”* The regular Linux editor installs and is driven with `xvfb-run`.
2. Editor batch login (`-username` / `-password`) called `https://core.cloud.unity3d.com/api/login` and got **HTTP 401** — `UnityConnectLoginRequest: Failed to login - please check your username or password` (3 attempts).
3. `unity auth login` is **browser OAuth only** (no email/password flags; service-account keys cannot activate licenses). Non-interactive run: *Sign-in cancelled.*
4. `unity license activate --personal` then: *Sign in with unity auth login…*
5. `unity projects create` / Editor batchmode: **exit 198** (licensing failure). No Play Mode, no shots.

This matches a Unity ID with **2FA**, a **browser-only** login, or a password the old Connect API rejects.

**What Josef should provide**

- A `Unity_lic.ulf` from Hub → Licenses → Add Personal on any signed-in machine, set as cloud secret **`UNITY_LICENSE`** (file contents or path), **or**
- Confirm the Unity ID email/password work without 2FA for the legacy Connect login, **or**
- Open this project locally in a licensed Unity 6 LTS editor.

Then: `bash apps/unity-client/scripts/bootstrap-unity.sh` (license) and `bash apps/unity-client/scripts/capture-shots.sh` (shots against `http://127.0.0.1:8787`).

## Open and run

1. Start the town (repo root):

   ```bash
   pnpm install
   pnpm --filter @neuralis/server dev
   ```

   Server: `http://127.0.0.1:8787` — viewer socket `ws://127.0.0.1:8787/ws`.

2. Unity 6 LTS (6000.3.x) + Personal license. Open `apps/unity-client`. First import copies `ThirdParty/` → `Assets/Vendor/` via `Neuralis.Editor.ProjectSetup.Configure`.

3. Play `Assets/Scenes/Village.unity`. Controls: **WASD** pan, scroll zoom, **Q/E** 90° rotate, **R** reset.

Default websocket: `ws://127.0.0.1:8787/ws`. Change it on `AppBootstrap`.

## Build / capture

```bash
# Licensed machine, server already running:
bash apps/unity-client/scripts/capture-shots.sh
# Writes apps/unity-client/Shots/{day-overview,closeup-fountain,closeup-houses,night}.png
```

WebGL: `TownSocket` uses `System.Net.WebSockets` in the Editor/standalone and `Assets/Plugins/WebGL/TownWebSocket.jslib` in WebGL builds.

## Layout

| Path | Role |
| --- | --- |
| `Assets/Scripts/AppBootstrap.cs` | Connects `/ws`, URP volume, lights, HUD, day/night |
| `Assets/Scripts/Net/` | Snapshot DTOs + WebSocket (Editor + WebGL) |
| `Assets/Scripts/Camera/IsoRtsCamera.cs` | RTS pan/zoom/rotate |
| `Assets/Scripts/Town/` | Stylized village, fountain, vendor auto-wire, residents |
| `Assets/Settings/` | URP PC renderer (SSAO) + bloom/ACES volume |
| `ThirdParty/` | CC0 meshes (KayKit, Quaternius, Kenney) |

Map: 19×19, `TILE_SIZE = 4`, road axes 3/7/11/15, plaza 8–10, water 9,9. Resident `position` is tile-space; world `xz = position * 4`.

## Look target

Coral / teal / terracotta gabled roofs, tan plaster, pale cream cobbles, multi-tier fountain with water and a cube-canopy tree, Kenney rounded trees on the grass ring, KayKit adventurers at ~⅓ storey, soft shadows + SSAO + bloom + ACES + light fog. Iterate against the attached village reference.
