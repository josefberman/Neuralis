mergeInto(LibraryManager.library, {
  TownWsConnect: function (urlPtr) {
    function resolve(url) {
      if (!url || url.charAt(0) === "/") {
        var path = url || "/ws";
        var proto = (typeof location !== "undefined" && location.protocol === "https:") ? "wss:" : "ws:";
        var host = (typeof location !== "undefined" && location.host) ? location.host : "127.0.0.1:8787";
        return proto + "//" + host + path;
      }
      return url;
    }
    function open(url) {
      try {
        if (typeof window._neuralisWs !== "undefined" && window._neuralisWs) {
          try {
            window._neuralisWs.onclose = null;
            window._neuralisWs.close();
          } catch (e) {}
        }
        var ws = new WebSocket(url);
        window._neuralisWs = ws;
        window._neuralisWsUrl = url;
        ws.onopen = function () {
          SendMessage("Neuralis", "WebGlOpen");
        };
        ws.onmessage = function (ev) {
          SendMessage("Neuralis", "WebGlMessage", typeof ev.data === "string" ? ev.data : "");
        };
        ws.onclose = function () {
          SendMessage("Neuralis", "WebGlClose");
          setTimeout(function () {
            if (window._neuralisWsUrl) open(window._neuralisWsUrl);
          }, 800);
        };
        ws.onerror = function () {
          try { ws.close(); } catch (e) {}
        };
      } catch (err) {
        SendMessage("Neuralis", "WebGlClose");
      }
    }
    open(resolve(UTF8ToString(urlPtr)));
  }
});
