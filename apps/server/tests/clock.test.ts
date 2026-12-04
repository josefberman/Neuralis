import { describe, expect, it } from "vitest";
import {
  isNight,
  jerusalemLocal,
  jerusalemOffsetHours,
  lightPhase,
  sunriseSunsetMinutes,
} from "@neuralis/shared";
import { World } from "../src/world.js";
import { desiredState, DEMO_ROLES } from "../src/schedule.js";

describe("Israel wall clock", () => {
  it("maps 02:00 Asia/Jerusalem to night and 13:00 to day", () => {
    const twoAm = new Date("2026-12-04T00:00:00.000Z");
    const local2 = jerusalemLocal(twoAm);
    expect(local2.hour).toBe(2);
    expect(local2.minutes).toBe(2 * 60);
    const sun = sunriseSunsetMinutes(twoAm);
    expect(isNight(local2.minutes, sun.sunrise, sun.sunset)).toBe(true);
    expect(lightPhase(local2.minutes, sun.sunrise, sun.sunset)).toBe("night");

    const onePm = new Date("2026-12-04T11:00:00.000Z");
    const local13 = jerusalemLocal(onePm);
    expect(local13.hour).toBe(13);
    expect(isNight(local13.minutes, sunriseSunsetMinutes(onePm).sunrise, sunriseSunsetMinutes(onePm).sunset)).toBe(
      false,
    );
    expect(lightPhase(local13.minutes, sun.sunrise, sun.sunset)).toBe("afternoon");
  });

  it("jumps 02:00 → 03:00 on the 2026 Israel DST spring-forward", () => {
    const before = jerusalemLocal(new Date("2026-03-26T23:30:00.000Z"));
    expect(before.date).toBe("2026-03-27");
    expect(before.hour).toBe(1);
    expect(before.minute).toBe(30);
    expect(jerusalemOffsetHours(new Date("2026-03-26T23:30:00.000Z"))).toBe(2);

    const after = jerusalemLocal(new Date("2026-03-27T00:30:00.000Z"));
    expect(after.date).toBe("2026-03-27");
    expect(after.hour).toBe(3);
    expect(after.minute).toBe(30);
    expect(jerusalemOffsetHours(new Date("2026-03-27T00:30:00.000Z"))).toBe(3);
  });

  it("drives world timeOfDay from a frozen Jerusalem clock", () => {
    let now = new Date("2026-12-04T00:00:00.000Z");
    const world = new World({ clock: "israel", now: () => now, foundedAt: "2026-12-01" });
    expect(world.clockMode).toBe("israel");
    expect(world.timeOfDay).toBe(2 * 60);
    expect(world.date).toBe("2026-12-04");
    expect(world.day).toBe(4);
    expect(world.snapshot().sunrise).toBeGreaterThan(5 * 60);
    expect(world.snapshot().sunset).toBeLessThan(18 * 60);

    now = new Date("2026-12-04T11:00:00.000Z");
    world.step();
    expect(world.timeOfDay).toBe(13 * 60);
    expect(isNight(world.timeOfDay, world.sunrise, world.sunset)).toBe(false);
  });

  it("keeps demo schedules on the Israel clock", () => {
    const world = new World({
      clock: "israel",
      now: () => new Date("2026-12-04T00:00:00.000Z"),
      foundedAt: "2026-12-04",
    });
    const mira = world.residents.get("mira");
    expect(mira).toBeTruthy();
    const want = desiredState(mira!, world.timeOfDay, DEMO_ROLES.mira);
    expect(want.activity).toBe("sleeping");
    expect(want.placeId).toBe(mira!.homePlaceId);
  });
});
