import { mkdtempSync, mkdirSync, writeFileSync, rmSync } from "node:fs";
import { tmpdir } from "node:os";
import { join } from "node:path";
import { describe, expect, it } from "vitest";
import { ChatStore } from "../src/chatStore.js";
import { buildServer } from "../src/http.js";
import { World } from "../src/world.js";

describe("Unity WebGL static files", () => {
  it("serves Brotli and gzip Unity assets with Content-Encoding and inner MIME types", async () => {
    const root = mkdtempSync(join(tmpdir(), "neuralis-web-"));
    mkdirSync(join(root, "Build"));
    writeFileSync(join(root, "index.html"), "<html>ok</html>");
    writeFileSync(join(root, "Build", "public.framework.js.br"), Buffer.from("fake-br-js"));
    writeFileSync(join(root, "Build", "public.wasm.br"), Buffer.from("fake-br-wasm"));
    writeFileSync(join(root, "Build", "public.data.br"), Buffer.from("fake-br-data"));
    writeFileSync(join(root, "Build", "public.loader.js.gz"), Buffer.from("fake-gz-js"));
    writeFileSync(join(root, "Build", "public.framework.js.unityweb"), Buffer.from("fake-unityweb-js"));
    writeFileSync(join(root, "plain.js"), "console.log(1)");

    const app = await buildServer(new World(), {
      ownerToken: "x",
      chat: new ChatStore(":memory:"),
      publicBase: "http://127.0.0.1",
      webRoot: root,
    });
    try {
      const jsBr = await app.inject({ method: "GET", url: "/Build/public.framework.js.br" });
      expect(jsBr.statusCode).toBe(200);
      expect(jsBr.headers["content-encoding"]).toBe("br");
      expect(jsBr.headers["vary"]).toMatch(/Accept-Encoding/i);
      expect(String(jsBr.headers["content-type"])).toMatch(/text\/javascript/);
      expect(Buffer.from(jsBr.rawPayload).toString()).toBe("fake-br-js");

      const wasmBr = await app.inject({ method: "GET", url: "/Build/public.wasm.br" });
      expect(wasmBr.statusCode).toBe(200);
      expect(wasmBr.headers["content-encoding"]).toBe("br");
      expect(wasmBr.headers["vary"]).toMatch(/Accept-Encoding/i);
      expect(String(wasmBr.headers["content-type"])).toMatch(/application\/wasm/);

      const dataBr = await app.inject({ method: "GET", url: "/Build/public.data.br" });
      expect(dataBr.statusCode).toBe(200);
      expect(dataBr.headers["content-encoding"]).toBe("br");
      expect(String(dataBr.headers["content-type"])).toMatch(/application\/octet-stream/);

      const gz = await app.inject({ method: "GET", url: "/Build/public.loader.js.gz" });
      expect(gz.statusCode).toBe(200);
      expect(gz.headers["content-encoding"]).toBe("gzip");
      expect(gz.headers["vary"]).toMatch(/Accept-Encoding/i);
      expect(String(gz.headers["content-type"])).toMatch(/text\/javascript/);

      const unityweb = await app.inject({
        method: "GET",
        url: "/Build/public.framework.js.unityweb",
      });
      expect(unityweb.statusCode).toBe(200);
      expect(unityweb.headers["content-encoding"]).toBe("br");
      expect(unityweb.headers["vary"]).toMatch(/Accept-Encoding/i);
      expect(String(unityweb.headers["content-type"])).toMatch(/text\/javascript/);

      const plain = await app.inject({ method: "GET", url: "/plain.js" });
      expect(plain.statusCode).toBe(200);
      expect(plain.headers["content-encoding"]).toBeUndefined();
      expect(String(plain.headers["content-type"])).toMatch(/text\/javascript/);
    } finally {
      await app.close();
      rmSync(root, { recursive: true, force: true });
    }
  });
});
