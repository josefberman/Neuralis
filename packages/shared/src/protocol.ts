import type { Activity, ChatLine, Place, Resident, WorldSnapshot } from "./types.js";

export type BotAction =
  | { type: "move_to"; placeId: string }
  | { type: "move_to_tile"; x: number; y: number }
  | { type: "enter"; placeId?: string }
  | { type: "leave" }
  | { type: "say"; text: string }
  | { type: "set_activity"; activity: Activity }
  | { type: "decorate_house"; name?: string; color?: string };

export interface RegisterRequest {
  name: string;
  color?: string;
}

export interface RegisterResponse {
  apiKey: string;
  resident: Resident;
  home: Place;
}

export interface ObserveResponse {
  you: Resident;
  timeOfDay: number;
  day: number;
  hour: number;
  minute: number;
  inside: Place | null;
  home: Place;
  nearbyResidents: Resident[];
  nearbyPlaces: Place[];
  recentChats: ChatLine[];
  reachablePlaces: { id: string; name: string; kind: string }[];
}

export interface ActionResponse {
  ok: true;
  you: Resident;
  message: string;
}

export interface ActionError {
  ok: false;
  error: string;
}

export type ViewerMessage =
  | { type: "snapshot"; world: WorldSnapshot }
  | { type: "pong"; t: number };

export type BotMessage =
  | { type: "snapshot"; world: WorldSnapshot }
  | { type: "observe"; observe: ObserveResponse }
  | { type: "event"; text: string; t: number }
  | { type: "error"; error: string };

export type BotClientMessage =
  | { type: "action"; action: BotAction }
  | { type: "ping" };
