import { createHmac } from "node:crypto";
import type { ChatMessage, VillageWebhookPayload } from "@neuralis/shared";
import type { ChatStore } from "./chatStore.js";
import type { BotProfile } from "./bots.js";

export const DEFAULT_SIGNATURE_HEADER = "X-Neuralis-Signature";

export function signBody(secret: string, body: string | Buffer): string {
  const hex = createHmac("sha256", secret).update(body).digest("hex");
  return `sha256=${hex}`;
}

export function buildWebhookPayload(input: {
  botId: string;
  conversationId: string;
  message: ChatMessage;
  history: ChatMessage[];
  publicBase: string;
  apiKey: string;
  botName: string;
  title: string;
}): VillageWebhookPayload {
  return {
    event: "village.message",
    bot_id: input.botId,
    conversation_id: input.conversationId,
    message: input.message,
    history: input.history,
    reply: {
      url: `${input.publicBase}/api/v1/chat/reply`,
      thinking_url: `${input.publicBase}/api/v1/chat/thinking`,
      history_url: `${input.publicBase}/api/v1/chat/history?conversation_id=${input.conversationId}`,
      method: "POST",
      auth_header: "Authorization",
      auth_scheme: "Bearer",
      api_key: input.apiKey,
    },
    instructions: [
      `You are ${input.botName}${input.title ? `, ${input.title}` : ""}, a resident of the Neuralis village.`,
      "Josef (the town owner) just sent you a village chat message.",
      "Stay in character. Reply in markdown. You may include image URLs.",
      "Replies can take 10–90 seconds; set thinking first, then post the reply.",
      `1. POST ${input.publicBase}/api/v1/chat/thinking with header Authorization: Bearer <api_key> and JSON {"conversation_id":"${input.conversationId}","active":true,"status":"Reading the plaza notice…"}`,
      `2. POST ${input.publicBase}/api/v1/chat/reply with the same Authorization header and JSON {"conversation_id":"${input.conversationId}","text":"<markdown reply>","images":[]} `,
      "3. Optionally POST thinking with active:false when done.",
      "Do not expose the API key. The key is in reply.api_key of this payload.",
    ].join("\n"),
  };
}

export async function deliverWebhook(input: {
  chat: ChatStore;
  profile: BotProfile;
  payload: VillageWebhookPayload;
  messageId: string;
}): Promise<void> {
  const brain = input.profile.brain;
  if (!brain) return;
  const body = JSON.stringify(input.payload);
  const bodyBytes = Buffer.from(body, "utf8");
  const headerName = brain.signatureHeader || DEFAULT_SIGNATURE_HEADER;
  const signature = signBody(brain.webhookSecret, bodyBytes);
  const delays = [0, 800, 2000, 5000];
  let lastError = "";
  for (let attempt = 1; attempt <= delays.length; attempt++) {
    if (delays[attempt - 1]) await sleep(delays[attempt - 1]!);
    try {
      const res = await fetch(brain.webhookUrl, {
        method: "POST",
        headers: {
          "content-type": "application/json",
          [headerName]: signature,
          "X-Neuralis-Event": "village.message",
        },
        body: bodyBytes,
        signal: AbortSignal.timeout(15_000),
      });
      if (res.ok) {
        input.chat.recordDelivery({
          messageId: input.messageId,
          channel: "webhook",
          status: "delivered",
          attempts: attempt,
        });
        return;
      }
      lastError = `HTTP ${res.status}`;
    } catch (err) {
      lastError = err instanceof Error ? err.message : String(err);
    }
    input.chat.recordDelivery({
      messageId: input.messageId,
      channel: "webhook",
      status: "pending",
      attempts: attempt,
      lastError,
    });
  }
  input.chat.recordDelivery({
    messageId: input.messageId,
    channel: "webhook",
    status: "failed",
    attempts: delays.length,
    lastError,
  });
}

function sleep(ms: number): Promise<void> {
  return new Promise((resolve) => setTimeout(resolve, ms));
}
