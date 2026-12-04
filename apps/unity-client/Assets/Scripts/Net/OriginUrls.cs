using System;
using UnityEngine;

namespace Neuralis
{
    /// <summary>
    /// Editor/standalone talk to local Node. WebGL uses the page origin so a
    /// build served from the Neuralis server (or an https tunnel) hits /api and
    /// /ws on that host with http(s) / ws(s) matching the page.
    /// </summary>
    public static class OriginUrls
    {
        public const string LocalHttp = "http://127.0.0.1:8787";
        public const string LocalWs = "ws://127.0.0.1:8787/ws";

        public static bool WebGlPlayer =>
#if UNITY_WEBGL && !UNITY_EDITOR
            true;
#else
            false;
#endif

        public static string DefaultHttp()
        {
            if (!WebGlPlayer) return LocalHttp;
            var origin = PageOrigin();
            return string.IsNullOrEmpty(origin) ? "" : origin;
        }

        public static string DefaultWs()
        {
            if (!WebGlPlayer) return LocalWs;
            var http = DefaultHttp();
            var wsBase = HttpToWs(http);
            return string.IsNullOrEmpty(wsBase) ? "/ws" : wsBase + "/ws";
        }

        public static string ResolveHttp(string saved)
        {
            if (WebGlPlayer && (string.IsNullOrEmpty(saved) || IsLoopback(saved)))
                return DefaultHttp();
            if (string.IsNullOrEmpty(saved)) return LocalHttp;
            return saved.Trim().TrimEnd('/');
        }

        public static string ResolveWs(string savedHttp, string savedWs)
        {
            if (!string.IsNullOrEmpty(savedWs) && !(WebGlPlayer && IsLoopback(savedWs)))
                return savedWs.Trim();
            var http = ResolveHttp(savedHttp);
            var wsBase = HttpToWs(http);
            return string.IsNullOrEmpty(wsBase) ? "/ws" : wsBase + "/ws";
        }

        public static string HttpToWs(string http)
        {
            if (string.IsNullOrEmpty(http)) return "";
            var t = http.Trim().TrimEnd('/');
            if (t.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
                return "wss://" + t.Substring("https://".Length);
            if (t.StartsWith("http://", StringComparison.OrdinalIgnoreCase))
                return "ws://" + t.Substring("http://".Length);
            return t;
        }

        public static bool IsLoopback(string s)
        {
            if (string.IsNullOrEmpty(s)) return false;
            return s.IndexOf("127.0.0.1", StringComparison.OrdinalIgnoreCase) >= 0
                || s.IndexOf("localhost", StringComparison.OrdinalIgnoreCase) >= 0;
        }

        public static string PageOrigin()
        {
            var abs = Application.absoluteURL;
            if (string.IsNullOrEmpty(abs)) return "";
            try
            {
                var uri = new Uri(abs);
                if (string.IsNullOrEmpty(uri.Host)) return "";
                return uri.GetLeftPart(UriPartial.Authority);
            }
            catch
            {
                return "";
            }
        }

        public static string QueryParam(string key)
        {
            var abs = Application.absoluteURL;
            if (string.IsNullOrEmpty(abs) || string.IsNullOrEmpty(key)) return "";
            try
            {
                var uri = new Uri(abs);
                var q = (uri.Query ?? "").TrimStart('?');
                if (q.Length == 0) return "";
                foreach (var part in q.Split('&'))
                {
                    var eq = part.IndexOf('=');
                    var k = eq < 0 ? part : part.Substring(0, eq);
                    var v = eq < 0 ? "" : part.Substring(eq + 1);
                    if (string.Equals(Uri.UnescapeDataString(k), key, StringComparison.OrdinalIgnoreCase))
                        return Uri.UnescapeDataString(v);
                }
            }
            catch
            {
                /* ignore */
            }
            return "";
        }
    }
}
