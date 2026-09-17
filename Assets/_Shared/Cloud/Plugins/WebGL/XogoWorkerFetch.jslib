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

  XogoReportCloudState: function (jsonPtr) {
    var json = UTF8ToString(jsonPtr);
    try {
      window.__xogoCloud = JSON.parse(json);
    } catch (e) {
      window.__xogoCloud = { raw: json, parseError: true };
    }
  }
});
