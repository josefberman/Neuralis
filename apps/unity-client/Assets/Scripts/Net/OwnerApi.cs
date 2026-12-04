using System;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Networking;

namespace Neuralis
{
    public class OwnerApi
    {
        public string BaseUrl = OriginUrls.LocalHttp;
        public string OwnerToken = "";

        public static OwnerApi FromPrefs()
        {
            var http = PlayerPrefs.GetString("neuralis.http", "");
            var token = PlayerPrefs.GetString("neuralis.ownerToken", "");
            var envToken = Environment.GetEnvironmentVariable("NEURALIS_OWNER_TOKEN");
            if (string.IsNullOrEmpty(token) && !string.IsNullOrEmpty(envToken))
                token = envToken;
            if (string.IsNullOrEmpty(token))
            {
                var q = OriginUrls.QueryParam("owner");
                if (string.IsNullOrEmpty(q)) q = OriginUrls.QueryParam("token");
                if (!string.IsNullOrEmpty(q)) token = q;
            }
            var envHttp = Environment.GetEnvironmentVariable("NEURALIS_HTTP");
            if (!string.IsNullOrEmpty(envHttp)) http = envHttp;
            return new OwnerApi { BaseUrl = OriginUrls.ResolveHttp(http), OwnerToken = token ?? "" };
        }

        public void SavePrefs()
        {
            PlayerPrefs.SetString("neuralis.http", BaseUrl ?? "");
            PlayerPrefs.SetString("neuralis.ownerToken", OwnerToken ?? "");
            PlayerPrefs.Save();
        }

        public Task<string> Get(string path) => Send("GET", path, null);

        public Task<string> Post(string path, string json) => Send("POST", path, json);

        public Task<string> Patch(string path, string json) => Send("PATCH", path, json);

        public Task<string> Delete(string path) => Send("DELETE", path, null);

        Task<string> Send(string method, string path, string json)
        {
            var tcs = new TaskCompletionSource<string>();
            var url = string.IsNullOrEmpty(BaseUrl) ? path : BaseUrl.TrimEnd('/') + path;
            UnityWebRequest req;
            if (method == "GET") req = UnityWebRequest.Get(url);
            else if (method == "DELETE")
            {
                req = UnityWebRequest.Delete(url);
                req.downloadHandler = new DownloadHandlerBuffer();
            }
            else
            {
                req = new UnityWebRequest(url, method);
                var bytes = Encoding.UTF8.GetBytes(json ?? "{}");
                req.uploadHandler = new UploadHandlerRaw(bytes);
                req.downloadHandler = new DownloadHandlerBuffer();
                req.SetRequestHeader("Content-Type", "application/json");
            }

            if (!string.IsNullOrEmpty(OwnerToken))
                req.SetRequestHeader("Authorization", "Bearer " + OwnerToken);
            req.timeout = 30;
            var op = req.SendWebRequest();
            op.completed += _ =>
            {
                try
                {
                    var body = req.downloadHandler != null ? req.downloadHandler.text : "";
                    if (req.result != UnityWebRequest.Result.Success || req.responseCode >= 400)
                        tcs.TrySetException(new InvalidOperationException($"{req.responseCode} {body}"));
                    else
                        tcs.TrySetResult(body);
                }
                catch (Exception e)
                {
                    tcs.TrySetException(e);
                }
                finally
                {
                    req.Dispose();
                }
            };
            return tcs.Task;
        }
    }

    [Serializable]
    public class BotsResponse
    {
        public PublicBot[] bots;
        public long syncedAt;
    }

    [Serializable]
    public class CreateBotResponse
    {
        public string apiKey;
        public PublicBot bot;
        public Place home;
    }

    [Serializable]
    public class MessagesResponse
    {
        public ChatConversation conversation;
        public ChatMessageDto[] messages;
    }

    [Serializable]
    public class SendMessageResponse
    {
        public ChatConversation conversation;
        public ChatMessageDto message;
    }

    [Serializable]
    public class ChatConversation
    {
        public string id;
        public string kind;
        public string botId;
        public string peerBotId;
    }

    public static class OwnerJson
    {
        public static BotsResponse Bots(string json)
        {
            var wrap = JsonUtility.FromJson<BotsResponse>(SnapshotJson.Sanitize(json));
            if (wrap?.bots == null) wrap = new BotsResponse { bots = Array.Empty<PublicBot>() };
            return wrap;
        }

        public static CreateBotResponse Created(string json)
        {
            return JsonUtility.FromJson<CreateBotResponse>(SnapshotJson.Sanitize(json));
        }

        public static MessagesResponse Messages(string json)
        {
            var wrap = JsonUtility.FromJson<MessagesResponse>(SnapshotJson.Sanitize(json));
            if (wrap?.messages == null) wrap = new MessagesResponse { messages = Array.Empty<ChatMessageDto>() };
            return wrap;
        }

        public static SendMessageResponse Sent(string json)
        {
            return JsonUtility.FromJson<SendMessageResponse>(SnapshotJson.Sanitize(json));
        }

        public static string CreateBotBody(string name, string title, string color, string model, string webhook, string secret)
        {
            var sb = new StringBuilder();
            sb.Append("{\"name\":").Append(Q(name));
            sb.Append(",\"title\":").Append(Q(title ?? ""));
            sb.Append(",\"color\":").Append(Q(color ?? "#c4456a"));
            sb.Append(",\"model\":").Append(Q(model ?? "Mage"));
            if (!string.IsNullOrWhiteSpace(webhook) && !string.IsNullOrWhiteSpace(secret))
            {
                sb.Append(",\"brain\":{");
                sb.Append("\"webhook_url\":").Append(Q(webhook.Trim()));
                sb.Append(",\"webhook_secret\":").Append(Q(secret.Trim()));
                sb.Append(",\"signature_header\":\"X-Neuralis-Signature\"}");
            }
            sb.Append('}');
            return sb.ToString();
        }

        public static string Q(string s)
        {
            if (s == null) return "\"\"";
            return "\"" + s.Replace("\\", "\\\\").Replace("\"", "\\\"").Replace("\n", "\\n").Replace("\r", "") + "\"";
        }
    }
}
