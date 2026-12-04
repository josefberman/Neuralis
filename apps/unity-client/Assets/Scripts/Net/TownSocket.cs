using System;
using System.Net.WebSockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;

namespace Neuralis
{
    /// <summary>
    /// Viewer socket for GET /ws. Uses System.Net.WebSockets (Editor + standalone).
    /// WebGL needs a JS websocket plugin such as NativeWebSocket (Apache-2.0).
    /// </summary>
    public class TownSocket : MonoBehaviour
    {
        [SerializeField] string url = "ws://127.0.0.1:8787/ws";
        public event Action<WorldSnapshot> Snapshot;
        public event Action<string> Status;

        ClientWebSocket _ws;
        CancellationTokenSource _cts;
        readonly StringBuilder _buf = new();

        public string Url
        {
            get => url;
            set => url = value;
        }

        public void Connect()
        {
            _ = RunLoop();
        }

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

        void Handle(string json)
        {
            if (string.IsNullOrEmpty(json)) return;
            ViewerMessage msg;
            try
            {
                msg = JsonUtility.FromJson<ViewerMessage>(json);
            }
            catch (Exception e)
            {
                Debug.LogWarning($"TownSocket parse: {e.Message}");
                return;
            }

            if (msg != null && msg.type == "snapshot" && msg.world != null)
                Snapshot?.Invoke(msg.world);
        }

        void OnDestroy()
        {
            _cts?.Cancel();
            try { _ws?.Abort(); } catch { /* ignore */ }
        }
    }
}
