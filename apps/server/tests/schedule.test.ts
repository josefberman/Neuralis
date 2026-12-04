import { describe, expect, it } from "vitest";
import { DEMO_ROLES, desiredState } from "../src/schedule.js";

const mira = { id: "mira", homePlaceId: "house_cedar" };

describe("desiredState", () => {
  it("sends residents home to sleep after 22:00", () => {
    const d = desiredState(mira, 22 * 60 + 15, DEMO_ROLES.mira);
    expect(d.placeId).toBe("house_cedar");
    expect(d.activity).toBe("sleeping");
    expect(d.enter).toBe(true);
  });

  it("keeps them in bed before 7:00", () => {
    const d = desiredState(mira, 2 * 60, DEMO_ROLES.mira);
    expect(d.activity).toBe("sleeping");
    expect(d.placeId).toBe("house_cedar");
  });

  it("sends the mayor to town hall in the morning", () => {
    const d = desiredState(mira, 10 * 60, DEMO_ROLES.mira);
    expect(d.placeId).toBe("town_hall");
    expect(d.activity).toBe("working");
  });

  it("breaks for lunch at the cafe", () => {
    const d = desiredState(mira, 12 * 60 + 20, DEMO_ROLES.mira);
    expect(d.placeId).toBe("cafe");
    expect(d.activity).toBe("eating");
  });

  it("sends Willa to the park in the evening", () => {
    const willa = { id: "willa", homePlaceId: "house_river" };
    const d = desiredState(willa, 18 * 60, DEMO_ROLES.willa);
    expect(d.placeId).toBe("park");
    expect(d.activity).toBe("relaxing");
    expect(d.enter).toBe(false);
  });
});
