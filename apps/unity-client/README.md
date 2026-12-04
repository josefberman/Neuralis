# Neuralis Unity client

URP viewer for the existing Neuralis Node server. The simulation, SQLite store, WebSocket snapshot protocol, and bot API are unchanged. The Three.js client in `apps/client` stays in the repo.

## Status

Unity 6 LTS (`6000.3.30f1`) + URP (SSAO, bloom / ACES, soft shadows). CC0 meshes (KayKit, Quaternius, Kenney) live in `ThirdParty/` on Git LFS. A clean clone needs Git LFS + `fetch-vendor.sh` (also run by capture) so `Assets/Vendor/` matches. Personal license on this VM is activated via `Unity.Licensing.Client`.

## Open and run

1. Start the town (repo root):

   ```bash
   pnpm install
   pnpm --filter @neuralis/server dev
   ```

   Server: `http://127.0.0.1:8787` — viewer socket `ws://127.0.0.1:8787/ws`.

2. Unity 6 LTS (6000.3.x) + Personal license. From a clean clone:

   ```bash
   git lfs install
   bash apps/unity-client/scripts/fetch-vendor.sh
   ```

   That pulls CC0 meshes from Git LFS and copies `ThirdParty/` → `Assets/Vendor/`. Opening the project (or `ProjectSetup.Configure` / capture) also copies them if `Assets/Vendor` is missing.

3. Play `Assets/Scenes/Village.unity`. Controls: **WASD** pan, scroll zoom, **Q/E** 90° rotate, **R** reset.

Default websocket: `ws://127.0.0.1:8787/ws`. Change it on `AppBootstrap`, or paste the HTTP URL and owner token in the in-game **Settings** panel (stored in PlayerPrefs). The left roster is a read-only mirror of the Grok Bot app (last-sync shown). Click a bot to open village chat. **Look** edits model/colour. Docs: [`docs/CONNECTING_GROK_BOTS.md`](../../docs/CONNECTING_GROK_BOTS.md).

## Build / capture

```bash
# Licensed machine, server already running:
bash apps/unity-client/scripts/capture-shots.sh
# Writes apps/unity-client/Shots/{day-overview,street-toward-gate,closeup-fountain,closeup-houses,night}.png
```

WebGL: `TownSocket` uses `System.Net.WebSockets` in the Editor/standalone and `Assets/Plugins/WebGL/TownWebSocket.jslib` in WebGL builds.

```bash
bash apps/unity-client/scripts/build-player.sh   # WebGL → apps/server/public/ (gitignored)
bash scripts/start.sh                            # Node serves that build at http://localhost:8787/
```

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
