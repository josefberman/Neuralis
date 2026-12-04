using System;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;
#if !UNITY_WEBGL || UNITY_EDITOR
using System.Net.WebSockets;
#endif

namespace Neuralis
{
    /// <summary>
    /// Viewer socket for GET /ws. Editor/standalone uses System.Net.WebSockets.
    /// WebGL uses Assets/Plugins/WebGL/TownWebSocket.jslib (browser WebSocket).
    /// </summary>
    public class TownSocket : MonoBehaviour
    {
        [SerializeField] string url = "ws://127.0.0.1:8787/ws";
        public event Action<WorldSnapshot> Snapshot;
        public event Action<string> Status;
        public event Action<string, ChatMessageDto> ChatMessage;
        public event Action<string, bool, string> Typing;
        public event Action<PublicBot> BotUpsert;
        public event Action<string> BotRemoved;
        public event Action<long> RosterSync;

        readonly StringBuilder _buf = new();
#if !UNITY_WEBGL || UNITY_EDITOR
        ClientWebSocket _ws;
        CancellationTokenSource _cts;
#endif

        public string Url
        {
            get => url;
            set => url = value;
        }

        public void Connect()
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            Status?.Invoke("Connecting to town…");
            TownWsConnect(url);
#else
            _ = RunLoop();
#endif
        }

        public void InjectJson(string json) => Handle(json);

        // Called from TownWebSocket.jslib via SendMessage.
        public void WebGlOpen() => Status?.Invoke("Live");
        public void WebGlClose() => Status?.Invoke("Reconnecting…");
        public void WebGlMessage(string json) => Handle(json);

#if UNITY_WEBGL && !UNITY_EDITOR
        [DllImport("__Internal")]
        static extern void TownWsConnect(string url);
#else
        async Task RunLoop()
        {
            _cts = new CancellationTokenSource();
            var delay = 500;
            while (!_cts.IsCancellationRequested)
            {
                _ws = new ClientWebSocket();
                try
                {
                    Status?.Invoke("Connecting to town…");
                    await _ws.ConnectAsync(new Uri(url), _cts.Token);
                    delay = 500;
                    Status?.Invoke("Live");
                    var bytes = new byte[64 * 1024];
                    while (_ws.State == WebSocketState.Open && !_cts.IsCancellationRequested)
                    {
                        var result = await _ws.ReceiveAsync(bytes, _cts.Token);
                        if (result.MessageType == WebSocketMessageType.Close) break;
                        _buf.Append(Encoding.UTF8.GetString(bytes, 0, result.Count));
                        if (result.EndOfMessage)
                        {
                            Handle(_buf.ToString());
                            _buf.Clear();
                        }
                    }
                }
                catch (Exception e)
                {
                    if (!_cts.IsCancellationRequested)
                        Debug.LogWarning($"TownSocket: {e.Message}");
                }
                finally
                {
                    try { _ws?.Dispose(); } catch { /* ignore */ }
                    _ws = null;
                }

                if (_cts.IsCancellationRequested) break;
                Status?.Invoke("Reconnecting…");
                await Task.Delay(delay, _cts.Token).ContinueWith(_ => { });
                delay = Math.Min((int)(delay * 1.6f), 4000);
            }
        }
#endif

        void Handle(string json)
        {
            if (string.IsNullOrEmpty(json)) return;
            var type = PeekType(json);
            if (type == "chat_message" || type == "typing" || type == "bot_upsert" || type == "bot_removed" || type == "roster_sync")
            {
                try
                {
                    var msg = JsonUtility.FromJson<ViewerMessage>(SnapshotJson.Sanitize(json));
                    if (msg == null) return;
                    if (type == "chat_message" && msg.message != null) ChatMessage?.Invoke(msg.conversationId, msg.message);
                    else if (type == "typing") Typing?.Invoke(msg.botId, msg.active, msg.status);
                    else if (type == "bot_upsert" && msg.bot != null) BotUpsert?.Invoke(msg.bot);
                    else if (type == "bot_removed") BotRemoved?.Invoke(msg.botId);
                    else if (type == "roster_sync") RosterSync?.Invoke(msg.syncedAt);
                }
                catch (Exception e)
                {
                    Debug.LogWarning("TownSocket push: " + e.Message);
                }
                return;
            }
            var world = SnapshotJson.ParseWorld(json);
            if (world != null) Snapshot?.Invoke(world);
        }

        static string PeekType(string json)
        {
            var i = json.IndexOf("\"type\"", StringComparison.Ordinal);
            if (i < 0) return "";
            var c = json.IndexOf(':', i);
            var a = json.IndexOf('"', c + 1);
            var b = json.IndexOf('"', a + 1);
            if (a < 0 || b < 0) return "";
            return json.Substring(a + 1, b - a - 1);
        }

        void OnDestroy()
        {
#if !UNITY_WEBGL || UNITY_EDITOR
            _cts?.Cancel();
            try { _ws?.Abort(); } catch { /* ignore */ }
#endif
        }
    }
}
