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
            var world = SnapshotJson.ParseWorld(json);
            if (world != null) Snapshot?.Invoke(world);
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
