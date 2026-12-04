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

export interface CreateBotRequest {
  name: string;
  title?: string;
  color?: string;
  model?: string;
  external_id?: string;
  brain?: {
    webhook_url: string;
    webhook_secret: string;
    signature_header?: string;
  };
}

export interface RosterEntry {
  external_id: string;
  name: string;
  description?: string;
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
  | { type: "pong"; t: number }
  | { type: "chat_message"; conversationId: string; message: ChatMessage }
  | { type: "typing"; botId: string; conversationId: string; active: boolean; status?: string }
  | { type: "bot_upsert"; bot: PublicBot }
  | { type: "bot_removed"; botId: string }
  | { type: "roster_sync"; syncedAt: number };

export type BotMessage =
  | { type: "snapshot"; world: WorldSnapshot }
  | { type: "observe"; observe: ObserveResponse }
  | { type: "event"; text: string; t: number }
  | { type: "error"; error: string }
  | { type: "village_message"; payload: VillageWebhookPayload };

export type ChatMessageSource = "village" | "app";

export interface ChatMessage {
  id: string;
  conversationId: string;
  senderId: string;
  senderKind: "owner" | "bot";
  senderName: string;
  text: string;
  images: string[];
  createdAt: number;
  peerBotId?: string;
  /** Where the line was written. Village chat vs Grok Bot app import. */
  source?: ChatMessageSource;
  /** App message id. Unique per conversation; used for idempotent imports. */
  externalId?: string;
  /** Village-origin id so an outbound sync can skip lines it already sent. */
  originId?: string;
}

export interface PublicBot {
  id: string;
  externalId: string;
  name: string;
  title: string;
  color: string;
  model: string;
  homePlaceId: string;
  presence: "online" | "idle" | "offline";
  thinking: boolean;
  thinkingStatus: string;
  hasBrain: boolean;
}

export interface VillageWebhookPayload {
  event: "village.message";
  bot_id: string;
  conversation_id: string;
  message: ChatMessage;
  history: ChatMessage[];
  reply: {
    url: string;
    thinking_url: string;
    history_url: string;
    method: "POST";
    auth_header: "Authorization";
    auth_scheme: "Bearer";
    api_key: string;
  };
  instructions: string;
}

export type BotClientMessage =
  | { type: "action"; action: BotAction }
  | { type: "ping" };
