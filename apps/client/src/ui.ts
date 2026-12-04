import { formatClock, type Place, type Resident, type WorldSnapshot } from "@neuralis/shared";

export type Selection =
  | { kind: "resident"; id: string }
  | { kind: "place"; id: string }
  | null;

export function bindUi() {
  const clock = document.querySelector("#clock")!;
  const phaseEl = document.querySelector("#phase")!;
  const dayEl = document.querySelector("#res-day")!;
  const popEl = document.querySelector("#res-pop")!;
  const lotsEl = document.querySelector("#res-lots")!;
  const ticker = document.querySelector("#ticker")!;
  const status = document.querySelector("#status")!;
  const title = document.querySelector("#cmd-title")!;
  const meta = document.querySelector("#cmd-meta")!;
  const log = document.querySelector("#cmd-log")!;
  const portrait = document.querySelector<HTMLDivElement>("#portrait")!;
  const cap = document.querySelector("#portrait-cap")!;
  const buttons = [...document.querySelectorAll<HTMLButtonElement>("#cmd-grid button")];

  return {
    setStatus(text: string) {
      status.textContent = text;
    },
    setClock(world: WorldSnapshot, phase: string) {
      clock.textContent = formatClock(world.timeOfDay);
      phaseEl.textContent = phase;
      dayEl.textContent = String(world.day);
      popEl.textContent = String(world.residents.filter((r) => r.activity !== "sleeping").length);
      lotsEl.textContent = String(world.places.filter((p) => p.kind === "house").length);
    },
    setTicker(world: WorldSnapshot) {
      const last = world.chats.at(-1);
      ticker.textContent = last ? `COMMS  ${last.name}: ${last.text}` : "";
    },
    show(selection: Selection, world: WorldSnapshot) {
      buttons.forEach((b) => b.classList.remove("active"));
      if (!selection) {
        title.textContent = "Select a resident or structure";
        meta.textContent = "WASD pan · scroll zoom · Q/E rotate · R reset";
        log.textContent = "";
        portrait.classList.remove("has-unit");
        portrait.style.background = "";
        cap.textContent = "Nobody yet";
        return;
      }
      if (selection.kind === "resident") {
        const r = world.residents.find((x) => x.id === selection.id);
        if (!r) return;
        const home = world.places.find((p) => p.id === r.homePlaceId);
        const loc = r.insidePlaceId
          ? world.places.find((p) => p.id === r.insidePlaceId)?.name
          : "the street";
        title.textContent = r.name;
        meta.textContent = `${r.activity.toUpperCase()}  ·  ${home?.name ?? "unhoused"}  ·  ${loc ?? "town"}  ·  ${r.kind === "agent" ? "AGENT" : "DEMO"}`;
        log.innerHTML = r.memory
          .slice()
          .reverse()
          .slice(0, 4)
          .map((m) => escapeHtml(m.text))
          .join("<br>");
        portrait.classList.add("has-unit");
        portrait.style.background = `radial-gradient(circle at 40% 30%, ${r.color}, #12150e 72%)`;
        cap.textContent = r.activity.toUpperCase();
        lightButtons(buttons, r.activity);
      } else {
        const p = world.places.find((x) => x.id === selection.id);
        if (!p) return;
        const inside = p.occupantIds
          .map((id) => world.residents.find((r) => r.id === id))
          .filter((r): r is Resident => Boolean(r));
        title.textContent = p.name;
        meta.textContent = `${p.kind.replace("_", " ").toUpperCase()}  ·  ${inside.length} inside`;
        log.innerHTML = `${escapeHtml(p.description)}<br>${
          inside.length
            ? inside.map((r) => `${escapeHtml(r.name)} · ${r.activity}`).join("<br>")
            : "Empty"
        }`;
        portrait.classList.add("has-unit");
        portrait.style.background = `radial-gradient(circle at 40% 30%, ${p.accentColor}, #12150e 72%)`;
        cap.textContent = p.kind.replace("_", " ").toUpperCase();
      }
    },
  };
}

function lightButtons(buttons: HTMLButtonElement[], activity: string): void {
  const map: Record<string, string> = {
    walking: "MOVE",
    chatting: "SAY",
    eating: "SAY",
    working: "WORK",
    reading: "WORK",
    sleeping: "HOLD",
    idle: "HOLD",
    relaxing: "HOLD",
  };
  const want = map[activity];
  for (const b of buttons) {
    if (b.textContent === want) b.classList.add("active");
  }
}

export function drawMinimap(
  canvas: HTMLCanvasElement,
  world: WorldSnapshot,
  look: { x: number; z: number },
): void {
  const ctx = canvas.getContext("2d");
  if (!ctx) return;
  const { width, height, tiles } = world.map;
  const s = canvas.width / width;
  ctx.fillStyle = "#dff3c8";
  ctx.fillRect(0, 0, canvas.width, canvas.height);
  for (let y = 0; y < height; y++) {
    for (let x = 0; x < width; x++) {
      const t = tiles[y * width + x];
      ctx.fillStyle =
        t === "road" ? "#e9eef4" : t === "plaza" ? "#f4f7fb" : t === "water" ? "#8ed8dc" : "#8fd45c";
      ctx.fillRect(x * s, y * s, s + 0.5, s + 0.5);
    }
  }
  for (const p of world.places) {
    ctx.fillStyle = p.kind === "house" ? p.accentColor : "#e07a7a";
    ctx.fillRect(p.tile.x * s + 1, p.tile.y * s + 1, s - 2, s - 2);
  }
  for (const r of world.residents) {
    if (r.activity === "sleeping") continue;
    ctx.fillStyle = r.color;
    ctx.beginPath();
    ctx.arc(r.position.x * s, r.position.y * s, 2.6, 0, Math.PI * 2);
    ctx.fill();
  }
  ctx.strokeStyle = "#4eae90";
  ctx.lineWidth = 1;
  ctx.strokeRect((look.x / 4) * s - 8, (look.z / 4) * s - 8, 16, 16);
}

export function pickFromMinimap(
  canvas: HTMLCanvasElement,
  ev: MouseEvent,
  world: WorldSnapshot,
): { x: number; z: number } | null {
  const rect = canvas.getBoundingClientRect();
  const x = ((ev.clientX - rect.left) / rect.width) * world.map.width;
  const y = ((ev.clientY - rect.top) / rect.height) * world.map.height;
  return { x: x * 4, z: y * 4 };
}

function escapeHtml(s: string): string {
  return s.replaceAll("&", "&amp;").replaceAll("<", "&lt;").replaceAll(">", "&gt;");
}

export type { Place };
