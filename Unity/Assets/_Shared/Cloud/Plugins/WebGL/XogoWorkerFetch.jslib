mergeInto(LibraryManager.library, {
  XogoWorkerFetch: function (methodPtr, urlPtr, bodyPtr, objectNamePtr, requestId) {
    var method = UTF8ToString(methodPtr);
    var url = UTF8ToString(urlPtr);
    var body = UTF8ToString(bodyPtr);
    var objectName = UTF8ToString(objectNamePtr);
    var opts = {
      method: method,
      credentials: "include",
      headers: {}
    };
    if (method !== "GET" && method !== "HEAD" && body) {
      opts.headers["Content-Type"] = "application/json";
      opts.body = body;
    }
    fetch(url, opts)
      .then(function (res) {
        return res.text().then(function (text) {
          var payload = JSON.stringify({
            id: requestId,
            status: res.status,
            body: text || "",
            networkError: false,
            message: ""
          });
          SendMessage(objectName, "OnWebGlWorkerResponse", payload);
        });
      })
      .catch(function (err) {
        var payload = JSON.stringify({
          id: requestId,
          status: 0,
          body: "",
          networkError: true,
          message: String(err && err.message ? err.message : err)
        });
        SendMessage(objectName, "OnWebGlWorkerResponse", payload);
      });
  },

  XogoRegisterPageLifecycle: function (objectNamePtr) {
    var objectName = UTF8ToString(objectNamePtr);
    document.addEventListener("visibilitychange", function () {
      if (document.visibilityState === "hidden") {
        SendMessage(objectName, "OnPageHidden");
      }
    });
    window.addEventListener("pagehide", function () {
      SendMessage(objectName, "OnPageClosing");
    });
  },

  // keepalive lets the request outlive the closing page. Browsers cap such a body
  // at 64 KiB, and the caller checks the size first.
  XogoWorkerBeacon: function (urlPtr, bodyPtr) {
    fetch(UTF8ToString(urlPtr), {
      method: "POST",
      credentials: "include",
      keepalive: true,
      headers: { "Content-Type": "application/json" },
      body: UTF8ToString(bodyPtr)
    }).catch(function () {});
  },

  XogoReportCloudState: function (jsonPtr) {
    var json = UTF8ToString(jsonPtr);
    try {
      window.__xogoCloud = JSON.parse(json);
    } catch (e) {
      window.__xogoCloud = { raw: json, parseError: true };
    }
  }
});
