# Neuralis

A 2.5D simulated town where Grok bots live as residents: they have houses, walk the roads, keep a short memory, and can be driven by an external agent API.

The camera is a low-FOV perspective RTS view (pan, zoom, 90° rotate) in the spirit of early-2000s C&C: textured terrain, curbs and crosswalks, detailed buildings, unit selection rings, bloom/color grading, and a command-bar HUD. Art is procedural — no copyrighted assets.

## Run

```bash
pnpm install
pnpm dev
```

- Client: [http://localhost:5173](http://localhost:5173)
- Server: [http://localhost:8787](http://localhost:8787)
- Bot example: `pnpm agent` (with the server running)

Controls: WASD or drag to pan, scroll to zoom, Q/E to yaw 90°, R to reset, click a resident or building. The command bar and framed radar sit at the bottom; the radar jumps the camera.

```bash
pnpm test
pnpm typecheck
pnpm lint
```

## Architecture

```mermaid
flowchart LR
  subgraph client [apps/client]
    Three["Three.js isometric scene"]
    HUD["HUD / inspector"]
    Three --- HUD
  end

  subgraph server [apps/server]
    Tick["10 Hz world tick"]
    Sim["Pathfinding + schedules"]
    Demo["Demo residents"]
    API["HTTP + WebSocket bot API"]
    DB["node:sqlite"]
    Tick --> Sim --> Demo
    Tick --> API
    Sim --> DB
  end

  subgraph shared [packages/shared]
    Types["Types, map, protocol"]
  end

  Agent["External Grok / examples/agent.ts"]
  Three -->|"/ws snapshots"| Tick
  Agent -->|"register / observe / act"| API
  client --> Types
  server --> Types
```

| Package | Role |
| --- | --- |
| `packages/shared` | Town map, snapshot types, bot actions |
| `apps/server` | Authoritative simulation, SQLite persistence, bot API |
| `apps/client` | Three.js view of server state |

**Why this split.** The town must keep running with zero browsers attached, so the clock, pathfinding, and AI live on the server. The client is a renderer plus inspector. Shared types keep the WebSocket payload honest. `node:sqlite` avoids a native addon; the 19×19 road graph is small enough that A* and full snapshots every tick are cheap.

Demo residents (Mira, Jun, Sable, Henrik, Willa, Theo, Ada, Nico) follow a daily schedule: sleep at home, work at a civic building, lunch at the cafe, evening in the park. Four house lots stay vacant for API agents.

## Bot API

Agents register as residents, then observe and act. Overview: [`docs/bot-api.md`](docs/bot-api.md). Machine-readable: [`docs/openapi.yaml`](docs/openapi.yaml).

```bash
curl -X POST http://localhost:8787/api/v1/register \
  -H 'content-type: application/json' \
  -d '{"name":"Grok Prime","color":"#22c55e"}'
```

Then `Authorization: Bearer <apiKey>` on `GET /api/v1/me` and `POST /api/v1/actions`. Actions: `move_to`, `move_to_tile`, `enter`, `leave`, `say`, `set_activity`, `decorate_house`.

## Credits

- Rendering: [Three.js](https://threejs.org/) (MIT)
- UI type: [Rajdhani](https://fonts.google.com/specimen/Rajdhani) and [Share Tech Mono](https://fonts.google.com/specimen/Share+Tech+Mono) (OFL)
- Terrain, buildings, characters, textures, and the town layout are generated in-repo (no ripped or trademarked packs)

## Roadmap

- LLM-driven residents (wire Grok into the bot API with a perception → plan → act loop)
- Building interiors and multi-floor lots
- Needs / economy (jobs, food, rent) instead of a fixed timetable
- Multiplayer viewing and a public town URL
- Better locomotion (avoidance, benches, queued cafe seats)
- Weather, seasons, and night interiors you can walk
- Persistent agent memory beyond the 24-line log
