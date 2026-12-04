import type { ViewerMessage, WorldSnapshot } from "@neuralis/shared";

export function connectWorld(onSnapshot: (world: WorldSnapshot) => void, onStatus: (s: string) => void): () => void {
  const proto = location.protocol === "https:" ? "wss" : "ws";
  const url = `${proto}://${location.host}/ws`;
  let ws: WebSocket | null = null;
  let closed = false;
  let delay = 500;

  const open = () => {
    if (closed) return;
    onStatus("Connecting to town…");
    ws = new WebSocket(url);
    ws.onopen = () => {
      delay = 500;
      onStatus("Live");
    };
    ws.onmessage = (ev) => {
      try {
        const msg = JSON.parse(String(ev.data)) as ViewerMessage;
        if (msg.type === "snapshot") onSnapshot(msg.world);
      } catch {
        /* ignore */
      }
    };
    ws.onclose = () => {
      if (closed) return;
      onStatus("Reconnecting…");
      setTimeout(open, delay);
      delay = Math.min(delay * 1.6, 4000);
    };
    ws.onerror = () => ws?.close();
  };

  open();
  return () => {
    closed = true;
    ws?.close();
  };
}
