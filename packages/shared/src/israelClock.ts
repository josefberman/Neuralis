export const JERUSALEM_TZ = "Asia/Jerusalem";
export const ROSH_HAAYIN_LAT = 32.1;
export const ROSH_HAAYIN_LON = 34.96;

export type ClockMode = "israel" | "sim";

export interface JerusalemLocal {
  year: number;
  month: number;
  day: number;
  hour: number;
  minute: number;
  date: string;
  minutes: number;
}

export function resolveClockMode(env?: string | null): ClockMode {
  return env === "sim" ? "sim" : "israel";
}

export function envNow(iso?: string | null): Date {
  if (iso?.trim()) {
    const d = new Date(iso.trim());
    if (!Number.isNaN(d.getTime())) return d;
  }
  return new Date();
}

export function jerusalemLocal(at: Date): JerusalemLocal {
  const parts = Object.fromEntries(
    new Intl.DateTimeFormat("en-GB", {
      timeZone: JERUSALEM_TZ,
      year: "numeric",
      month: "2-digit",
      day: "2-digit",
      hour: "2-digit",
      minute: "2-digit",
      hourCycle: "h23",
    })
      .formatToParts(at)
      .filter((p) => p.type !== "literal")
      .map((p) => [p.type, p.value]),
  );
  const year = Number(parts.year);
  const month = Number(parts.month);
  const day = Number(parts.day);
  const hour = Number(parts.hour);
  const minute = Number(parts.minute);
  return {
    year,
    month,
    day,
    hour,
    minute,
    date: `${year}-${String(month).padStart(2, "0")}-${String(day).padStart(2, "0")}`,
    minutes: hour * 60 + minute,
  };
}

export function jerusalemOffsetHours(at: Date): number {
  const local = jerusalemLocal(at);
  const asIfUtc = Date.UTC(local.year, local.month - 1, local.day, local.hour, local.minute);
  const utc = Date.UTC(
    at.getUTCFullYear(),
    at.getUTCMonth(),
    at.getUTCDate(),
    at.getUTCHours(),
    at.getUTCMinutes(),
  );
  return (asIfUtc - utc) / 3_600_000;
}

export function dayOfYear(year: number, month: number, day: number): number {
  const t = Date.UTC(year, month - 1, day);
  const start = Date.UTC(year, 0, 0);
  return Math.round((t - start) / 86_400_000);
}

export function sunriseSunsetMinutes(
  at: Date,
  lat = ROSH_HAAYIN_LAT,
  lon = ROSH_HAAYIN_LON,
): { sunrise: number; sunset: number } {
  const local = jerusalemLocal(at);
  const n = dayOfYear(local.year, local.month, local.day);
  const decl = 23.44 * Math.sin(((2 * Math.PI) / 365) * (n - 81));
  const latR = (lat * Math.PI) / 180;
  const declR = (decl * Math.PI) / 180;
  const cosHa = clamp(-Math.tan(latR) * Math.tan(declR), -1, 1);
  const haHours = (Math.acos(cosHa) * 180) / Math.PI / 15;
  const solarNoon = 12 - lon / 15 + jerusalemOffsetHours(at);
  return {
    sunrise: wrapMinutes((solarNoon - haHours) * 60),
    sunset: wrapMinutes((solarNoon + haHours) * 60),
  };
}

export type LightPhase = "night" | "dawn" | "morning" | "afternoon" | "dusk";

export function lightPhase(minutes: number, sunrise: number, sunset: number): LightPhase {
  const m = wrapMinutes(minutes);
  if (m < sunrise - 40 || m >= sunset + 40) return "night";
  if (m < sunrise + 20) return "dawn";
  if (m < 12 * 60) return "morning";
  if (m < sunset - 20) return "afternoon";
  return "dusk";
}

export function isNight(minutes: number, sunrise: number, sunset: number): boolean {
  return lightPhase(minutes, sunrise, sunset) === "night";
}

export function calendarDaysBetween(fromDate: string, toDate: string): number {
  const a = parseIsoDate(fromDate);
  const b = parseIsoDate(toDate);
  return Math.round((b.getTime() - a.getTime()) / 86_400_000);
}

export function addCalendarDays(isoDate: string, days: number): string {
  const d = parseIsoDate(isoDate);
  d.setUTCDate(d.getUTCDate() + days);
  return d.toISOString().slice(0, 10);
}

function parseIsoDate(iso: string): Date {
  const bits = iso.split("-");
  const y = Number(bits[0] ?? 2026);
  const m = Number(bits[1] ?? 1);
  const d = Number(bits[2] ?? 1);
  return new Date(Date.UTC(y, m - 1, d));
}

function wrapMinutes(n: number): number {
  const day = 24 * 60;
  return ((Math.round(n) % day) + day) % day;
}

function clamp(n: number, lo: number, hi: number): number {
  return Math.min(hi, Math.max(lo, n));
}
