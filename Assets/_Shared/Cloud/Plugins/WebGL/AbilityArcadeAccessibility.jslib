mergeInto(LibraryManager.library, {
  AA_A11yRegister: function (idPtr, labelPtr, objectNamePtr) {
    var id = UTF8ToString(idPtr);
    var label = UTF8ToString(labelPtr);
    var objectName = UTF8ToString(objectNamePtr);
    var state = window.__abilityArcadeAccessibility;
    if (!state) {
      var root = document.createElement("div");
      root.id = "ability-arcade-accessibility";
      root.setAttribute("role", "group");
      root.setAttribute("aria-label", "Ability Arcade game controls");
      // Visually clipped, but present in the accessibility tree and focusable.
      // display:none / aria-hidden would invalidate this screen-reader test.
      root.style.cssText = "position:absolute;width:1px;height:1px;padding:0;margin:-1px;overflow:hidden;clip-path:inset(50%);white-space:nowrap;border:0";
      var live = document.createElement("div");
      live.setAttribute("role", "status");
      live.setAttribute("aria-live", "polite");
      live.setAttribute("aria-atomic", "true");
      root.appendChild(live);
      document.body.appendChild(root);
      state = { root: root, live: live, controls: {}, focusFromUnity: false,
        speechEnabled: true, speechLanguage: "en-US", readPrompt: "", readButton: null };
      state.speak = function (text) {
        if (!state.speechEnabled || !text || !window.speechSynthesis ||
            typeof SpeechSynthesisUtterance === "undefined") return;
        window.speechSynthesis.cancel();
        var utterance = new SpeechSynthesisUtterance(text);
        utterance.lang = state.speechLanguage;
        window.speechSynthesis.speak(utterance);
      };
      window.__abilityArcadeAccessibility = state;
    }

    var button = state.controls[id];
    if (!button) {
      button = document.createElement("button");
      button.type = "button";
      button.dataset.unityId = id;
      button.addEventListener("focus", function () {
        if (state.focusFromUnity) return;
        state.speak(button.getAttribute("aria-label"));
        SendMessage(objectName, "OnDomFocus", id);
      });
      button.addEventListener("click", function () {
        SendMessage(objectName, "OnDomActivate", id);
      });
      state.root.insertBefore(button, state.live);
      state.controls[id] = button;
    }
    button.textContent = label;
    button.setAttribute("aria-label", label);
  },

  AA_A11yRegisterRange: function (idPtr, labelPtr, min, max, value, objectNamePtr) {
    var id = UTF8ToString(idPtr);
    var label = UTF8ToString(labelPtr);
    var objectName = UTF8ToString(objectNamePtr);
    var state = window.__abilityArcadeAccessibility;
    if (!state) return;
    var input = state.controls[id];
    if (!input) {
      input = document.createElement("input");
      input.type = "range";
      input.addEventListener("focus", function () {
        if (!state.focusFromUnity) {
          state.speak(input.getAttribute("aria-label"));
          SendMessage(objectName, "OnDomFocus", id);
        }
      });
      input.addEventListener("input", function () {
        SendMessage(objectName, "OnDomValue", id + "|" + input.value);
      });
      state.root.insertBefore(input, state.live);
      state.controls[id] = input;
    }
    input.min = min;
    input.max = max;
    input.step = "any";
    input.value = value;
    input.setAttribute("aria-label", label);
  },

  AA_A11yRegisterToggle: function (idPtr, labelPtr, value, objectNamePtr) {
    var id = UTF8ToString(idPtr), label = UTF8ToString(labelPtr);
    var objectName = UTF8ToString(objectNamePtr);
    var state = window.__abilityArcadeAccessibility;
    if (!state) return;
    var input = state.controls[id];
    if (!input) {
      input = document.createElement("input");
      input.type = "checkbox";
      input.addEventListener("focus", function () {
        if (!state.focusFromUnity) {
          state.speak(input.getAttribute("aria-label"));
          SendMessage(objectName, "OnDomFocus", id);
        }
      });
      input.addEventListener("change", function () {
        SendMessage(objectName, "OnDomValue", id + "|" + (input.checked ? "1" : "0"));
      });
      state.root.insertBefore(input, state.live);
      state.controls[id] = input;
    }
    input.checked = !!value;
    input.setAttribute("aria-label", label);
  },

  AA_A11yFocus: function (idPtr) {
    var id = UTF8ToString(idPtr);
    var state = window.__abilityArcadeAccessibility;
    var control = state && state.controls[id];
    if (!control) return;
    state.focusFromUnity = true;
    try {
      control.focus({ preventScroll: true });
    } finally {
      state.focusFromUnity = false;
    }
    state.speak(control.getAttribute("aria-label") || control.textContent);
  },

  AA_A11ySetSpeechEnabled: function (enabled) {
    var state = window.__abilityArcadeAccessibility;
    if (!state) return;
    state.speechEnabled = !!enabled;
    if (state.readButton) state.readButton.disabled = !state.speechEnabled;
    if (!state.speechEnabled && window.speechSynthesis) window.speechSynthesis.cancel();
  },

  AA_A11ySetReadPrompt: function (textPtr, labelPtr) {
    var state = window.__abilityArcadeAccessibility;
    if (!state) return;
    state.readPrompt = UTF8ToString(textPtr);
    if (!state.readButton && state.readPrompt) {
      var button = document.createElement("button");
      button.type = "button";
      button.id = "ability-arcade-read-instructions";
      button.style.cssText = "position:fixed;top:12px;right:12px;z-index:1000;" +
        "padding:10px 14px;border:2px solid #172840;border-radius:8px;" +
        "background:#fff;color:#172840;font:600 16px Arial,sans-serif;cursor:pointer";
      button.addEventListener("click", function () { state.speak(state.readPrompt); });
      document.body.appendChild(button);
      state.readButton = button;
    }
    if (state.readButton) {
      state.readButton.textContent = UTF8ToString(labelPtr);
      state.readButton.hidden = !state.readPrompt;
      state.readButton.disabled = !state.speechEnabled;
    }
  },

  AA_A11ySetSpeechLanguage: function (codePtr) {
    var state = window.__abilityArcadeAccessibility;
    if (!state) return;
    var code = UTF8ToString(codePtr);
    state.speechLanguage = code === "zh-Hans" ? "zh-CN" :
      code === "zh-Hant" ? "zh-TW" : code === "ja" ? "ja-JP" :
      code === "es" ? "es-ES" : "en-US";
  },

  AA_A11ySetValue: function (idPtr, value) {
    var state = window.__abilityArcadeAccessibility;
    var control = state && state.controls[UTF8ToString(idPtr)];
    if (!control) return;
    if (control.type === "range") control.value = value;
    if (control.type === "checkbox") control.checked = !!value;
  },

  AA_A11ySetEnabled: function (idPtr, enabled) {
    var state = window.__abilityArcadeAccessibility;
    var control = state && state.controls[UTF8ToString(idPtr)];
    if (control) control.disabled = !enabled;
  },

  AA_A11yRemove: function (idPtr) {
    var state = window.__abilityArcadeAccessibility;
    var id = UTF8ToString(idPtr);
    if (!state || !state.controls[id]) return;
    state.controls[id].remove();
    delete state.controls[id];
  },

  AA_A11yAnnounce: function (textPtr) {
    var state = window.__abilityArcadeAccessibility;
    if (!state) return;
    var text = UTF8ToString(textPtr);
    // Clearing first allows the same message to be announced more than once.
    state.live.textContent = "";
    setTimeout(function () {
      if (window.__abilityArcadeAccessibility === state) state.live.textContent = text;
    }, 50);
    state.speak(text);
  },

  AA_A11yClear: function () {
    var state = window.__abilityArcadeAccessibility;
    if (!state) return;
    if (window.speechSynthesis) window.speechSynthesis.cancel();
    if (state.readButton) state.readButton.remove();
    state.root.remove();
    delete window.__abilityArcadeAccessibility;
  }
});
