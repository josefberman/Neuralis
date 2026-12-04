import { afterAll, describe, expect, it } from "vitest";
import { buildServer } from "../src/http.js";
import { World } from "../src/world.js";

const world = new World();
const app = await buildServer(world);

afterAll(async () => {
  await app.close();
});

describe("bot HTTP API", () => {
  it("registers a resident with an API key and a vacant house", async () => {
    const res = await app.inject({
      method: "POST",
      url: "/api/v1/register",
      payload: { name: "Grok Prime", color: "#22c55e" },
    });
    expect(res.statusCode).toBe(200);
    const body = res.json();
    expect(body.apiKey).toMatch(/^nlis_/);
    expect(body.resident.name).toBe("Grok Prime");
    expect(body.home.kind).toBe("house");
    expect(body.home.ownerResidentId).toBe(body.resident.id);
  });

  it("rejects unauthenticated actions", async () => {
    const res = await app.inject({
      method: "POST",
      url: "/api/v1/actions",
      payload: { type: "say", text: "hi" },
    });
    expect(res.statusCode).toBe(401);
  });

  it("lets a bot observe and walk", async () => {
    const reg = await app.inject({
      method: "POST",
      url: "/api/v1/register",
      payload: { name: "Walker" },
    });
    const { apiKey } = reg.json();
    const me = await app.inject({
      method: "GET",
      url: "/api/v1/me",
      headers: { authorization: `Bearer ${apiKey}` },
    });
    expect(me.statusCode).toBe(200);
    expect(me.json().you.name).toBe("Walker");
    expect(me.json().reachablePlaces.length).toBeGreaterThan(5);

    const act = await app.inject({
      method: "POST",
      url: "/api/v1/actions",
      headers: { authorization: `Bearer ${apiKey}` },
      payload: { type: "move_to", placeId: "park" },
    });
    expect(act.statusCode).toBe(200);
    expect(act.json().ok).toBe(true);
    expect(act.json().you.activity).toBe("walking");
  });
});
