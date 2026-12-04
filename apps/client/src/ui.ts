import { formatClock, type Place, type Resident, type WorldSnapshot } from "@neuralis/shared";

export type Selection =
  | { kind: "resident"; id: string }
  | { kind: "place"; id: string }
  | null;

export function bindUi() {
  const inspector = document.querySelector("#inspector")!;
  const body = document.querySelector("#inspector-body")!;
  const clock = document.querySelector("#clock")!;
  const phaseEl = document.querySelector("#phase")!;
  const ticker = document.querySelector("#ticker")!;
  const status = document.querySelector("#status")!;
  document.querySelector("#close-inspector")!.addEventListener("click", () => {
    inspector.classList.add("hidden");
  });

  return {
    setStatus(text: string) {
      status.textContent = text;
    },
    setClock(world: WorldSnapshot, phase: string) {
      clock.textContent = `Day ${world.day} · ${formatClock(world.timeOfDay)}`;
      phaseEl.textContent = phase;
    },
    setTicker(world: WorldSnapshot) {
      const last = world.chats.at(-1);
      ticker.textContent = last ? `${last.name}: ${last.text}` : "";
    },
    show(selection: Selection, world: WorldSnapshot) {
      if (!selection) {
        inspector.classList.add("hidden");
        return;
      }
      inspector.classList.remove("hidden");
      if (selection.kind === "resident") {
        const r = world.residents.find((x) => x.id === selection.id);
        if (!r) return;
        const home = world.places.find((p) => p.id === r.homePlaceId);
        const loc = r.insidePlaceId
          ? world.places.find((p) => p.id === r.insidePlaceId)?.name
          : "the street";
        body.innerHTML = `
          <div class="kicker">Resident</div>
          <h2><span class="swatch" style="background:${r.color}"></span>${escapeHtml(r.name)}</h2>
          <div class="meta">
            <div>Activity: <strong>${r.activity}</strong></div>
            <div>Home: ${escapeHtml(home?.name ?? r.homePlaceId)}</div>
            <div>Now: ${escapeHtml(loc ?? "town")}</div>
            <div>Kind: ${r.kind === "agent" ? "API agent" : "demo AI"}</div>
          </div>
          <div class="kicker" style="margin-top:12px">Recent log</div>
          <ul class="log">${r.memory
            .slice()
            .reverse()
            .slice(0, 10)
            .map((m) => `<li>${escapeHtml(m.text)}</li>`)
            .join("")}</ul>
        `;
      } else {
        const p = world.places.find((x) => x.id === selection.id);
        if (!p) return;
        const inside = p.occupantIds
          .map((id) => world.residents.find((r) => r.id === id))
          .filter((r): r is Resident => Boolean(r));
        body.innerHTML = `
          <div class="kicker">${p.kind.replace("_", " ")}</div>
          <h2>${escapeHtml(p.name)}</h2>
          <div class="meta">${escapeHtml(p.description)}</div>
          <div class="kicker" style="margin-top:12px">Inside now</div>
          ${
            inside.length
              ? inside
                  .map(
                    (r) =>
                      `<div class="occupant"><span class="dot" style="background:${r.color}"></span>${escapeHtml(r.name)} · ${r.activity}</div>`,
                  )
                  .join("")
              : `<div class="meta">Empty</div>`
          }
        `;
      }
    },
  };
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
  ctx.fillStyle = "#1b2618";
  ctx.fillRect(0, 0, canvas.width, canvas.height);
  for (let y = 0; y < height; y++) {
    for (let x = 0; x < width; x++) {
      const t = tiles[y * width + x];
      ctx.fillStyle =
        t === "road" ? "#5a5b5e" : t === "plaza" ? "#c2b280" : t === "water" ? "#3a7ca5" : "#3c6a32";
      ctx.fillRect(x * s, y * s, s + 0.5, s + 0.5);
    }
  }
  for (const p of world.places) {
    ctx.fillStyle = p.kind === "house" ? p.accentColor : "#d7c27a";
    ctx.fillRect(p.tile.x * s + 1, p.tile.y * s + 1, s - 2, s - 2);
  }
  for (const r of world.residents) {
    if (r.insidePlaceId && r.insidePlaceId !== "park") continue;
    ctx.fillStyle = r.color;
    ctx.beginPath();
    ctx.arc(r.position.x * s, r.position.y * s, 2.4, 0, Math.PI * 2);
    ctx.fill();
  }
  ctx.strokeStyle = "#f4e4b3";
  ctx.strokeRect(look.x / 4 * s - 8, look.z / 4 * s - 8, 16, 16);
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
