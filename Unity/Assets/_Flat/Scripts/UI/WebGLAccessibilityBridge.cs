using System;
using System.Collections.Generic;
using System.Globalization;
using System.Runtime.InteropServices;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>Mirrors only active Flat controls into browser-native accessibility elements.</summary>
public sealed class WebGLAccessibilityBridge : MonoBehaviour
{
#if UNITY_WEBGL && !UNITY_EDITOR
    [DllImport("__Internal")] private static extern void AA_A11yRegister(string id, string label, string objectName);
    [DllImport("__Internal")] private static extern void AA_A11yRegisterRange(string id, string label, float min, float max, float value, string objectName);
    [DllImport("__Internal")] private static extern void AA_A11yRegisterToggle(string id, string label, int value, string objectName);
    [DllImport("__Internal")] private static extern void AA_A11ySetValue(string id, float value);
    [DllImport("__Internal")] private static extern void AA_A11yRemove(string id);
    [DllImport("__Internal")] private static extern void AA_A11yFocus(string id);
    [DllImport("__Internal")] private static extern void AA_A11yAnnounce(string text);
    [DllImport("__Internal")] private static extern void AA_A11ySetSpeechEnabled(int enabled);
    [DllImport("__Internal")] private static extern void AA_A11ySetSpeechLanguage(string locale);
    [DllImport("__Internal")] private static extern void AA_A11ySetReadPrompt(string text, string label);
    [DllImport("__Internal")] private static extern void AA_A11yClear();
#endif
    private static WebGLAccessibilityBridge instance;
    private readonly Dictionary<string, GameObject> controls = new Dictionary<string, GameObject>();
    private readonly HashSet<string> seen = new HashSet<string>();
    private readonly List<string> stale = new List<string>();
    private GameObject requestedFocus;
    private GameObject lastFocus;
    private GameObject lastAppFocus;
    private GameObject lastEventFocus;
    private float nextScan;
    private MainMenuUI menu;

    public static void EnsureInitialized()
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        if (instance != null) return;
        var host = new GameObject("Ability Arcade WebGL Accessibility");
        DontDestroyOnLoad(host);
        instance = host.AddComponent<WebGLAccessibilityBridge>();
        // Unity reads the keyboard wherever the browser's focus is: on the canvas,
        // on one of the accessibility buttons below, or nowhere yet. Capturing also
        // stops the browser acting on the same key (Enter or Space clicking a
        // button), so each key is handled once, by the game. Tab is the exception:
        // the page template keeps it from Unity so it still moves browser focus and
        // can leave the game. Screen readers activate buttons with a click.
        WebGLInput.captureAllKeyboardInput = true;
#endif
    }

    public static void Focus(GameObject target)
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        EnsureInitialized();
        if (instance == null || target == null) return;
        instance.requestedFocus = target;
        instance.nextScan = 0f;
#endif
    }

    public static void Announce(string message)
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        if (string.IsNullOrWhiteSpace(message)) return;
        EnsureInitialized();
        AA_A11yAnnounce(UnityAccessibilityNarration.CleanText(message));
#endif
    }

    public static void SetSpeechEnabled(bool enabled)
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        EnsureInitialized();
        AA_A11ySetSpeechEnabled(enabled ? 1 : 0);
#endif
    }

    public static void SetReadPrompt(string text, string label)
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        EnsureInitialized();
        AA_A11ySetReadPrompt(UnityAccessibilityNarration.CleanText(text ?? ""), label ?? "");
#endif
    }

    private void Awake()
    {
        instance = this;
        SceneManager.sceneLoaded += OnSceneLoaded;
        XogoLocale.Changed += OnLocaleChanged;
        OnSceneLoaded(SceneManager.GetActiveScene(), LoadSceneMode.Single);
    }

    private void OnDestroy()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        XogoLocale.Changed -= OnLocaleChanged;
#if UNITY_WEBGL && !UNITY_EDITOR
        AA_A11yClear();
#endif
        if (instance == this) instance = null;
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        controls.Clear();
        seen.Clear();
        requestedFocus = lastFocus = lastAppFocus = lastEventFocus = null;
        menu = null;
        nextScan = 0f;
#if UNITY_WEBGL && !UNITY_EDITOR
        AA_A11yClear();
        // Create the live region before any tutorial/status announcement, even on
        // screens whose controls are not mirrored (e.g. calibration prompts).
        AA_A11yRegister("__init", "Ability Arcade", gameObject.name);
        AA_A11yRemove("__init");
        AA_A11ySetSpeechEnabled(GameManager.isTTSOn ? 1 : 0);
        OnLocaleChanged();
#endif
    }

    private void OnLocaleChanged()
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        AA_A11ySetSpeechLanguage(XogoLocale.CurrentCode());
#endif
    }

    private static string Id(GameObject target) => "unity-" + target.GetInstanceID().ToString(CultureInfo.InvariantCulture);

    private void LateUpdate()
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        if (Time.unscaledTime >= nextScan)
        {
            RefreshControls();
            nextScan = Time.unscaledTime + 0.25f;
        }
        if (menu == null) menu = FindFirstObjectByType<MainMenuUI>();
        GameObject appFocus = menu != null && menu.isActiveAndEnabled ? menu.AccessibleFocusedObject : GameManager.currentButton;
        GameObject eventFocus = EventSystem.current != null ? EventSystem.current.currentSelectedGameObject : null;
        GameObject target = requestedFocus;
        if (appFocus != lastAppFocus) target = appFocus;
        else if (eventFocus != lastEventFocus && eventFocus != null && menu == null) target = eventFocus;
        if (target == null) target = appFocus != null ? appFocus : eventFocus;
        lastAppFocus = appFocus;
        lastEventFocus = eventFocus;
        requestedFocus = null;
        if (target == null || target == lastFocus) return;
        var id = Id(target);
        if (!controls.ContainsKey(id)) return;
        lastFocus = target;
        AA_A11yFocus(id);
#endif
    }

    private void RefreshControls()
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        seen.Clear();
        if (menu == null) menu = FindFirstObjectByType<MainMenuUI>();
        if (menu != null && menu.isActiveAndEnabled)
        {
            var open = menu.AccessibleOpenPanel;
            if (open != null)
            {
                foreach (var entry in open.entries)
                    if (entry != null && Visible(entry.gameObject)) RegisterButton(entry.gameObject, entry.label != null ? entry.label.text : entry.name);
            }
            else
            {
                foreach (var panel in menu.AccessiblePanels)
                    if (panel != null && panel.CurrentState != MenuPanel.State.Hidden && Visible(panel.gameObject))
                        RegisterButton(panel.gameObject, panel.compactTitle != null ? panel.compactTitle.text : panel.name);
            }
        }

        foreach (var selectable in FindObjectsByType<Selectable>(FindObjectsSortMode.InstanceID))
        {
            if (!Visible(selectable.gameObject) || selectable.GetComponentInParent<MenuPanel>() != null) continue;
            if (!selectable.IsInteractable()) continue;
            var target = selectable.gameObject;
            var label = UnityAccessibilityNarration.Describe(target).Label;
            if (selectable is Slider slider)
            {
                string id = Id(target);
                AA_A11yRegisterRange(id, label, slider.minValue, slider.maxValue, slider.value, gameObject.name);
                AA_A11ySetValue(id, slider.value);
                Track(target);
            }
            else if (selectable is Toggle toggle)
            {
                string id = Id(target);
                AA_A11yRegisterToggle(id, label, toggle.isOn ? 1 : 0, gameObject.name);
                AA_A11ySetValue(id, toggle.isOn ? 1 : 0);
                Track(target);
            }
            else if (selectable is Button) RegisterButton(target, label);
        }
        // Custom game buttons can be focused even without a uGUI Button.
        var focused = GameManager.currentButton;
        if (focused != null && Visible(focused) && focused.GetComponent<BaseButton>() != null &&
            focused.GetComponent<Selectable>() == null)
            RegisterButton(focused, UnityAccessibilityNarration.Describe(focused).Label);

        stale.Clear();
        foreach (var pair in controls) if (!seen.Contains(pair.Key)) stale.Add(pair.Key);
        foreach (var id in stale)
        {
            if (controls[id] == lastFocus) lastFocus = null;
            controls.Remove(id);
            AA_A11yRemove(id);
        }
#endif
    }

    private void RegisterButton(GameObject target, string label)
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        if (string.IsNullOrWhiteSpace(label)) label = target.name;
        string id = Id(target);
        AA_A11yRegister(id, UnityAccessibilityNarration.CleanText(label), gameObject.name);
        Track(target);
#endif
    }

    private void Track(GameObject target)
    {
        string id = Id(target);
        controls[id] = target;
        seen.Add(id);
    }

    private static bool Visible(GameObject target)
    {
        if (target == null || !target.activeInHierarchy) return false;
        foreach (var canvas in target.GetComponentsInParent<Canvas>())
            if (!canvas.enabled) return false;
        foreach (var group in target.GetComponentsInParent<CanvasGroup>())
            if (group.alpha <= 0.01f || !group.interactable) return false;
        return true;
    }

    // Called by the jslib's DOM event handlers.
    public void OnDomFocus(string id)
    {
        if (!controls.TryGetValue(id, out var target) || !Visible(target)) return;
        lastFocus = target;
        if (menu != null && menu.isActiveAndEnabled && target.GetComponentInParent<MenuPanel>() != null)
        {
            menu.FocusAccessible(target);
            return;
        }
        GameplayInput.FocusButton(target);
    }

    public void OnDomActivate(string id)
    {
        if (!controls.TryGetValue(id, out var target) || !Visible(target)) return;
        if (menu != null && menu.isActiveAndEnabled && target.GetComponentInParent<MenuPanel>() != null)
        {
            menu.ActivateAccessible(target);
            return;
        }
        OnDomFocus(id);
        if (target.GetComponent<BaseButton>() != null && GameplayInput.Instance != null)
            GameplayInput.Instance.InjectConfirm();
        else target.GetComponent<Button>()?.onClick.Invoke();
    }

    public void OnDomValue(string encoded)
    {
        int separator = encoded.IndexOf('|');
        if (separator < 0 || !controls.TryGetValue(encoded.Substring(0, separator), out var target) || !Visible(target)) return;
        if (!float.TryParse(encoded.Substring(separator + 1), NumberStyles.Float, CultureInfo.InvariantCulture, out float value)) return;
        OnDomFocus(encoded.Substring(0, separator));
        var slider = target.GetComponent<Slider>();
        if (slider != null) slider.value = Mathf.Clamp(value, slider.minValue, slider.maxValue);
        var toggle = target.GetComponent<Toggle>();
        if (toggle != null) toggle.isOn = value >= 0.5f;
    }
}
