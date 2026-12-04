import { mkdirSync, writeFileSync } from "node:fs";
import { chromium, type Browser, type ConsoleMessage } from "playwright";
import { ChatStore } from "../../server/src/chatStore.js";
import { buildServer } from "../../server/src/http.js";
import { World } from "../../server/src/world.js";

const PORT = Number(process.env.VERIFY_PORT ?? 8787);
const OWNER = process.env.NEURALIS_OWNER_TOKEN ?? "nlis_own_verify";
const WEB_ROOT = process.env.NEURALIS_WEB_ROOT ?? new URL("../../server/public", import.meta.url).pathname;
const OUT = process.env.VERIFY_OUT ?? "/opt/cursor/artifacts";
const WAIT_MS = Number(process.env.VERIFY_WAIT_MS ?? 40_000);

const DAY = new Date("2026-12-04T11:00:00.000Z");
const NIGHT = new Date("2026-12-04T19:30:00.000Z");

function rid(n: number) {
  return `aaaaaaaa-aaaa-4aaa-8aaa-${n.toString(16).padStart(12, "0")}`;
}

async function main() {
  mkdirSync(OUT, { recursive: true });
  let now = DAY;
  const world = new World({ clock: "israel", now: () => now, foundedAt: "2026-12-01" });
  for (let i = 0; i < 80; i++) world.step();
  const chat = new ChatStore(":memory:");
  const app = await buildServer(world, {
    ownerToken: OWNER,
    chat,
    publicBase: `http://127.0.0.1:${PORT}`,
    webRoot: WEB_ROOT,
  });
  await app.listen({ port: PORT, host: "127.0.0.1" });
  const roster = await app.inject({
    method: "PUT",
    url: "/api/v1/owner/roster",
    headers: { authorization: `Bearer ${OWNER}` },
    payload: {
      bots: Array.from({ length: 6 }, (_, i) => ({
        external_id: rid(i + 1),
        name: `Grok ${i + 1}`,
        description: "roster bot",
      })),
    },
  });
  if (roster.statusCode >= 400) {
    console.error("roster", roster.statusCode, roster.body);
  }

  const browser = await chromium.launch({
    args: ["--use-angle=swiftshader", "--enable-unsafe-swiftshader", "--ignore-gpu-blocklist"],
  });

  const exceptions: string[] = [];
  const report: string[] = [];

  async function shot(label: string, viewport: { width: number; height: number }, dsf: number, openChat: boolean) {
    const page = await browser.newPage({
      viewport,
      deviceScaleFactor: dsf,
    });
    page.setDefaultTimeout(180_000);
    const logs: string[] = [];
    page.on("pageerror", (err) => {
      exceptions.push(`${label}: ${err.message}`);
      logs.push("PAGEERROR " + err.message);
    });
    page.on("console", (msg: ConsoleMessage) => {
      const t = `${msg.type()} ${msg.text()}`;
      logs.push(t);
      if (msg.type() === "error") exceptions.push(`${label}: ${msg.text()}`);
    });
    await page.goto(`http://127.0.0.1:${PORT}/`, { waitUntil: "domcontentloaded", timeout: 120_000 });
    await page.waitForTimeout(WAIT_MS);
    if (openChat) {
      await page.mouse.click(150, 210);
      await page.waitForTimeout(1500);
    }
    const info = await page.evaluate(() => (window as unknown as { neuralisCanvasInfo?: unknown }).neuralisCanvasInfo);
    report.push(`${label} canvas=${JSON.stringify(info)}`);
    writeFileSync(`${OUT}/${label}.console.txt`, logs.join("\n"));
    const path = `${OUT}/${label}.png`;
    await page.screenshot({ path, fullPage: false, timeout: 180_000 });
    if (openChat && viewport.width >= 1280) {
      const clip = { x: viewport.width - 400, y: 72, width: 384, height: 900 };
      await page.screenshot({ path: `${OUT}/${label}-chat-crop.png`, clip });
    }
    await page.close();
    return path;
  }

  try {
    now = DAY;
    world.syncWallClock();
    await shot("webgl-desktop-day", { width: 1920, height: 1080 }, 2, true);
    await shot("webgl-iphone-day", { width: 393, height: 852 }, 3, false);
    await shot("webgl-chat-dsf1", { width: 1920, height: 1080 }, 1, true);
    await shot("webgl-chat-dsf2", { width: 1920, height: 1080 }, 2, true);

    now = NIGHT;
    world.syncWallClock();
    await shot("webgl-desktop-night", { width: 1920, height: 1080 }, 2, true);
    await shot("webgl-iphone-night", { width: 393, height: 852 }, 3, false);
  } finally {
    await browser.close();
    await app.close();
  }

  const unique = [...new Set(exceptions)];
  writeFileSync(`${OUT}/webgl-verify-report.txt`, [`exceptions=${unique.length}`, ...unique, ...report].join("\n"));
  console.log(JSON.stringify({ exceptions: unique.length, report, out: OUT }, null, 2));
  if (unique.length) process.exitCode = 2;
}

main().catch((err) => {
  console.error(err);
  process.exit(1);
});
