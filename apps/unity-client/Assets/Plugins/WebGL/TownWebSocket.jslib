mergeInto(LibraryManager.library, {
  TownWsConnect: function (urlPtr) {
    var url = UTF8ToString(urlPtr);
    try {
      if (typeof window._neuralisWs !== "undefined" && window._neuralisWs) {
        try { window._neuralisWs.close(); } catch (e) {}
      }
      var ws = new WebSocket(url);
      window._neuralisWs = ws;
      ws.onopen = function () {
        SendMessage("Neuralis", "WebGlOpen");
      };
      ws.onmessage = function (ev) {
        SendMessage("Neuralis", "WebGlMessage", typeof ev.data === "string" ? ev.data : "");
      };
      ws.onclose = function () {
        SendMessage("Neuralis", "WebGlClose");
        setTimeout(function () {
          TownWsConnect(urlPtr);
        }, 800);
      };
      ws.onerror = function () {
        try { ws.close(); } catch (e) {}
      };
    } catch (err) {
      SendMessage("Neuralis", "WebGlClose");
    }
  }
});
