# Neuralis Unity client

URP viewer for the existing Neuralis Node server. The simulation, SQLite store, WebSocket snapshot protocol, and bot API are unchanged. The Three.js client in `apps/client` stays in the repo.

This folder is a **scaffold**. The Unity 6 LTS project files (`Packages/`, `ProjectSettings/`) are created on the machine that has a Personal license. Scripts, HUD, camera, WebSocket client, and CC0 meshes are already here.

## Status

Blocked on this cloud VM: `UNITY_EMAIL` / `UNITY_PASSWORD` were not injected into the environment (Cursor secrets apply on agent **start**). No Editor was licensed, so there are no verified screenshots yet.

## Open and run

1. Start the town (repo root):

   ```bash
   pnpm install
   pnpm --filter @neuralis/server dev
   ```

   Server: `http://127.0.0.1:8787` — viewer socket `ws://127.0.0.1:8787/ws`.

2. On a machine with Unity credentials:

   ```bash
   export UNITY_EMAIL='…'
   export UNITY_PASSWORD='…'   # do not print
   bash apps/unity-client/scripts/bootstrap-unity.sh
   ```

   Or install Unity 6 LTS (6000.3.x) + URP + WebGL via the Unity CLI / Hub, then:

   ```bash
   unity projects create NeuralisVillage --no-cloud --path apps/unity-client
   ```

3. Move `ThirdParty/*` into `Assets/Vendor/` (or leave them and let the Editor import from `ThirdParty` if you add it as an Assets sibling — currently they sit next to `Assets/` so copy them in).

4. Open the project, wait for imports, create a URP scene, add an empty GameObject with `AppBootstrap` (or rely on `RuntimeInitializeOnLoadMethod`), assign KayKit prefabs on `TownBuilder` / `ResidentView`.

5. Play. Controls match the web client: **WASD** pan, scroll zoom, **Q/E** 90° rotate, **R** reset.

Default websocket: `ws://127.0.0.1:8787/ws`. Change it on `AppBootstrap`.

## Build

Editor standalone (Linux/macOS/Windows) once licensed:

```bash
unity build --project-path apps/unity-client -- -buildTarget StandaloneLinux64
```

WebGL is feasible (`-m webgl` on install) but the current `TownSocket` uses `System.Net.WebSockets`, which does **not** work in WebGL. Swap in NativeWebSocket (Apache-2.0) or a JS plugin before a browser build.

## Layout

| Path | Role |
| --- | --- |
| `Assets/Scripts/AppBootstrap.cs` | Connects `/ws`, lights, HUD, day/night |
| `Assets/Scripts/Net/` | Snapshot DTOs + WebSocket client |
| `Assets/Scripts/Camera/IsoRtsCamera.cs` | RTS pan/zoom/rotate |
| `Assets/Scripts/Town/` | Map, places, residents, clock |
| `ThirdParty/` | CC0 meshes (KayKit, Quaternius, Kenney) |

Map: 19×19, `TILE_SIZE = 4`, road axes 3/7/11/15, plaza 8–10, water 9,9. Resident `position` is tile-space; world `xz = position * 4`.

## Rendering target (once the Editor runs)

URP with soft shadows, SSAO, bloom, ACES/neutral color grading, light linear fog for depth, cream cobbles, coral/teal/slate roofs, residents ~⅓ of a storey relative to doors. Iterate against `neuralis-shots/style-reference.jpg`.
