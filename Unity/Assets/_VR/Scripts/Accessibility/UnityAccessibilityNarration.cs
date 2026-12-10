using System.Collections.Generic;
using System.Globalization;
using System.Text.RegularExpressions;
using TMPro;
using UnityEngine;
using UnityEngine.Accessibility;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Experimental OS screen-reader adapter. Real controls have persistent nodes;
/// informational text is dispatched without creating nodes or changing focus.
/// No references to Overtone and no fallback speech provider.
/// </summary>
public sealed class UnityAccessibilityNarration : MonoBehaviour
{
    private static UnityAccessibilityNarration instance;
    private readonly Dictionary<GameObject, AccessibilityNode> nodes = new Dictionary<GameObject, AccessibilityNode>();
    private readonly List<GameObject> removed = new List<GameObject>();
    private AccessibilityHierarchy hierarchy;
    private GameObject lastRequested;
    private GameObject observedAppFocus, observedEventFocus;
    private string lastDescription;
    private bool screenChanged = true;
    private float nextScan;
    private bool subscribed;
    private bool unavailableLogged;

    public static bool IsSupportedPlatform
    {
        get
        {
            // 6000.3 lists Android, iOS, macOS and Windows. OS integration is
            // not exercised in the Editor; Windows is not a custom TTS backend.
            return !Application.isEditor &&
                (Application.platform == RuntimePlatform.Android ||
                 Application.platform == RuntimePlatform.IPhonePlayer ||
                 Application.platform == RuntimePlatform.OSXPlayer ||
                 Application.platform == RuntimePlatform.WindowsPlayer);
        }
    }

    public static bool IsScreenReaderEnabled => IsSupportedPlatform && AssistiveSupport.isScreenReaderEnabled;
    public static bool IsAvailable => Narration.UsesUnityAccessibility && GameManager.isTTSOn &&
        IsScreenReaderEnabled && AssistiveSupport.notificationDispatcher != null;

    public static void EnsureInitialized()
    {
        // Outside play mode there is nothing to narrate, and DontDestroyOnLoad would throw.
        if (!Narration.UsesUnityAccessibility || instance != null || !Application.isPlaying) return;
        var host = new GameObject("Unity Accessibility Narration");
        DontDestroyOnLoad(host);
        instance = host.AddComponent<UnityAccessibilityNarration>();
    }

    private void Awake()
    {
        instance = this;
        hierarchy = new AccessibilityHierarchy();
        SceneManager.sceneLoaded += OnSceneLoaded;
        SceneManager.sceneUnloaded += OnSceneUnloaded;
        if (IsSupportedPlatform)
        {
            AssistiveSupport.screenReaderStatusChanged += OnScreenReaderStatusChanged;
            subscribed = true;
        }
        Debug.Log("[Accessibility] Provider: Unity Accessibility; Overtone inactive. Platform: " + Application.platform);
        OnScreenReaderStatusChanged(IsScreenReaderEnabled);
    }

    private void OnDestroy()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneUnloaded -= OnSceneUnloaded;
        if (subscribed) AssistiveSupport.screenReaderStatusChanged -= OnScreenReaderStatusChanged;
        Detach();
        if (instance == this) instance = null;
    }

    private void OnScreenReaderStatusChanged(bool enabled)
    {
        Debug.Log("[Accessibility] Screen reader enabled: " + enabled.ToString().ToLowerInvariant());
        if (!IsSupportedPlatform) Debug.Log("[Accessibility] Native screen-reader experiment unavailable in this runtime.");
        lastRequested = null;
        unavailableLogged = false;
        nextScan = 0;
        UpdateAvailability();
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        screenChanged = true;
        lastRequested = null;
        nextScan = 0;
    }

    private void OnSceneUnloaded(Scene scene) { nextScan = 0; }

    public static void RefreshEnabledState()
    {
        EnsureInitialized();
        if (instance == null) return;
        instance.lastRequested = null;
        instance.unavailableLogged = false;
        instance.UpdateAvailability();
    }

    private void Detach()
    {
        if (IsSupportedPlatform && AssistiveSupport.activeHierarchy == hierarchy)
            AssistiveSupport.activeHierarchy = null;
    }

    private bool UpdateAvailability()
    {
        if (!IsAvailable)
        {
            Detach();
            return false;
        }
        if (AssistiveSupport.activeHierarchy == null)
        {
            AssistiveSupport.activeHierarchy = hierarchy;
            screenChanged = true;
            lastRequested = null;
            Debug.Log("[Accessibility] Hierarchy active");
        }
        if (AssistiveSupport.activeHierarchy != hierarchy)
        {
            if (!unavailableLogged) Debug.LogWarning("[Accessibility] Another accessibility hierarchy is active; not replacing it.");
            unavailableLogged = true;
            return false;
        }
        return true;
    }

    private void LateUpdate()
    {
        if (!UpdateAvailability()) return;
        // Also observes focus assignments that do not call SpeakCurrentButton,
        // and updates localized labels / slider / toggle values after UI callbacks.
        if (Time.unscaledTime >= nextScan)
        {
            RefreshControls();
            nextScan = Time.unscaledTime + 0.25f;
        }
        var appFocus = GameManager.currentButton;
        var eventFocus = EventSystem.current != null ? EventSystem.current.currentSelectedGameObject : null;
        var focused = lastRequested != null ? lastRequested : appFocus;
        if (appFocus != observedAppFocus) focused = appFocus;
        else if (eventFocus != observedEventFocus && eventFocus != null) focused = eventFocus;
        if (!IsVisible(focused)) focused = IsVisible(appFocus) ? appFocus : eventFocus;
        observedAppFocus = appFocus;
        observedEventFocus = eventFocus;
        FocusControl(focused);
    }

    private void RefreshControls()
    {
        foreach (var control in FindObjectsByType<BaseButton>(FindObjectsSortMode.InstanceID)) Register(control.gameObject);
        foreach (var control in FindObjectsByType<Selectable>(FindObjectsSortMode.InstanceID)) Register(control.gameObject);
        removed.Clear();
        foreach (var pair in nodes)
        {
            if (pair.Key == null) { removed.Add(pair.Key); continue; }
            UpdateNode(pair.Key, pair.Value);
        }
        foreach (var key in removed)
        {
            hierarchy.RemoveNode(nodes[key]);
            nodes.Remove(key);
        }
    }

    public static bool IsVisible(GameObject target)
    {
        if (target == null || !target.activeInHierarchy) return false;
        foreach (var group in target.GetComponentsInParent<CanvasGroup>())
            if (group.alpha <= 0.01f) return false;
        return true;
    }

    private AccessibilityNode Register(GameObject target)
    {
        if (!IsVisible(target)) return null;
        if (nodes.TryGetValue(target, out var existing)) return existing;
        if (target.GetComponent<BaseButton>() == null && target.GetComponent<Selectable>() == null) return null;
        var node = hierarchy.AddNode(Describe(target).Label);
        nodes.Add(target, node);
        node.frameGetter = () => GetFrame(target);
        node.invoked += () => InvokeControl(target);
        node.incremented += () => AdjustSlider(target, 1);
        node.decremented += () => AdjustSlider(target, -1);
        node.focusChanged += (_, focused) =>
        {
            if (!focused || !IsVisible(target)) return;
            lastRequested = target;
            lastDescription = Describe(target).Signature;
            // OS focus joins existing navigation; no speech and no re-dispatch here.
            var previous = GameManager.currentButton;
            if (previous != target)
            {
                if (previous != null) previous.GetComponent<BaseButton>()?.DeHighlighted();
                GameManager.currentButton = target;
                target.GetComponent<BaseButton>()?.Highlighted();
            }
            if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(target);
            Debug.Log("[Accessibility] OS focus confirmed -> " + node.label);
        };
        UpdateNode(target, node);
        return node;
    }

    private static void UpdateNode(GameObject target, AccessibilityNode node)
    {
        var info = Describe(target);
        node.label = info.Label;
        node.role = info.Role;
        node.value = info.Value;
        node.state = info.State;
        node.isActive = IsVisible(target);
    }

    public static void Focus(GameObject target)
    {
        EnsureInitialized();
        if (instance == null || !GameManager.isTTSOn) return;
        if (!instance.UpdateAvailability())
        {
            if (!instance.unavailableLogged) Debug.Log("[Accessibility] No active accessibility hierarchy; focus unavailable.");
            instance.unavailableLogged = true;
            return;
        }
        instance.FocusControl(target);
    }

    private void FocusControl(GameObject target)
    {
        if (!IsVisible(target)) { lastRequested = null; return; }
        var node = Register(target);
        if (node == null) return;
        UpdateNode(target, node);
        var signature = Describe(target).Signature;
        if (lastRequested == target && lastDescription == signature && !screenChanged) return;
        lastRequested = target;
        lastDescription = signature;
        if (screenChanged) AssistiveSupport.notificationDispatcher.SendScreenChanged(node);
        else AssistiveSupport.notificationDispatcher.SendLayoutChanged(node);
        screenChanged = false;
        Debug.Log("[Accessibility] Focus -> " + node.label + " (" + node.role + ", " + node.value + ")");
    }

    public static void Announce(string text)
    {
        if (string.IsNullOrWhiteSpace(text)) return;
        EnsureInitialized();
        if (!IsAvailable)
        {
            Debug.Log("[Accessibility] Announcement unavailable (narration setting / OS screen reader / platform): " + CleanText(text));
            return;
        }
        // Deliberately no Focus, AddNode, SendScreenChanged or hierarchy mutation.
        AssistiveSupport.notificationDispatcher.SendAnnouncement(CleanText(text));
        Debug.Log("[Accessibility] Announcement -> \"" + CleanText(text) + "\"");
    }

    public readonly struct ControlDescription
    {
        public readonly string Label, Value;
        public readonly AccessibilityRole Role;
        public readonly AccessibilityState State;
        public string Signature => Label + "|" + Role + "|" + Value + "|" + State;
        public ControlDescription(string label, string value, AccessibilityRole role, AccessibilityState state)
        { Label = label; Value = value; Role = role; State = state; }
    }

    public static ControlDescription Describe(GameObject target)
    {
        var legacy = target.GetComponent<BaseButton>();
        var selectable = target.GetComponent<Selectable>();
        var input = target.GetComponent<InputField>();
        var tmpInput = target.GetComponent<TMP_InputField>();
        string label = legacy != null ? legacy.tag : null;
        // Never derive an input's label from its editable contents (including passwords).
        if (string.IsNullOrWhiteSpace(label) && input != null)
            label = (input.placeholder as Text)?.text ?? target.name;
        if (string.IsNullOrWhiteSpace(label) && tmpInput != null)
            label = (tmpInput.placeholder as TMP_Text)?.text ?? target.name;
        if (string.IsNullOrWhiteSpace(label) && (input != null || tmpInput != null)) label = target.name;
        if (string.IsNullOrWhiteSpace(label)) label = target.GetComponentInChildren<TMP_Text>()?.text;
        if (string.IsNullOrWhiteSpace(label)) label = target.GetComponentInChildren<Text>()?.text;
        if (string.IsNullOrWhiteSpace(label)) label = target.name;
        var role = AccessibilityRole.Button;
        var state = (selectable != null && !selectable.IsInteractable()) || (legacy != null && !legacy.isSelectable)
            ? AccessibilityState.Disabled : AccessibilityState.None;
        string value = "";
        var slider = target.GetComponent<Slider>();
        var toggle = target.GetComponent<Toggle>();
        if (slider != null)
        {
            role = AccessibilityRole.Slider;
            value = slider.value.ToString("0.##", CultureInfo.CurrentCulture);
        }
        else if (toggle != null || SettingToggleValue(target).HasValue)
        {
            bool on = toggle != null ? toggle.isOn : SettingToggleValue(target).Value;
            role = AccessibilityRole.Toggle;
            value = on ? "On" : "Off";
            if (on) state |= AccessibilityState.Selected;
        }
        else if (selectable is InputField || selectable is TMP_InputField)
        {
            // Never expose password contents; editing remains with the existing UI.
            role = AccessibilityRole.TextField;
        }
        return new ControlDescription(CleanText(label), value, role, state);
    }

    private static bool? SettingToggleValue(GameObject target)
    {
        if (target.GetComponent<RaySelectionToggle>() != null)
        {
            return RaySelection.Enabled;
        }
        var button = target.GetComponent<Button>();
        if (button == null) return null;
        for (int i = 0; i < button.onClick.GetPersistentEventCount(); i++)
        {
            switch (button.onClick.GetPersistentMethodName(i))
            {
                case nameof(UIButton.NarratorButton): return GameManager.isTTSOn;
                case nameof(UIButton.DesaturateButton): return GameManager.instance != null && GameManager.instance.IsDesaturated;
                case nameof(UIButton.HighContrastButton): return GameManager.instance != null && GameManager.instance.isColorEnhencedMode;
            }
        }
        return null;
    }

    private static readonly Regex ButtonIcon =
        new Regex(@"<sprite(?:=""([^""]*)"")?[^>]*\bname=""([^""]+)""[^>]*>");

    /// <summary>
    /// The text to read aloud: rich text removed, and every button icon replaced by
    /// that button's name, so "Press [Enter icon] to make it rain" is read with the key.
    /// </summary>
    public static string CleanText(string text)
    {
        string spoken = ButtonIcon.Replace(text ?? "",
            match => " " + InputGlyphResolver.SpokenName(match.Groups[2].Value, match.Groups[1].Value) + " ");
        spoken = Regex.Replace(spoken, "<[^>]*>", "");
        return Regex.Replace(spoken, " {2,}", " ").Trim();
    }

    private static bool InvokeControl(GameObject target)
    {
        if (!IsVisible(target) || (Describe(target).State & AccessibilityState.Disabled) != 0) return false;
        var toggle = target.GetComponent<Toggle>();
        if (toggle != null) { toggle.isOn = !toggle.isOn; return true; }
        var legacy = target.GetComponent<BaseButton>();
        if (legacy != null) { legacy.GoConfirm(); return true; }
        var button = target.GetComponent<Button>();
        if (button != null) { button.onClick.Invoke(); return true; }
        return false;
    }

    private static void AdjustSlider(GameObject target, int direction)
    {
        if (!IsVisible(target)) return;
        var slider = target.GetComponent<Slider>();
        if (slider == null || !slider.IsInteractable()) return;
        float step = slider.wholeNumbers ? 1 : (slider.maxValue - slider.minValue) / 10f;
        slider.value += direction * step;
    }

    private static Rect GetFrame(GameObject target)
    {
        if (!IsVisible(target)) return Rect.zero;
        var rect = target.transform as RectTransform;
        var canvas = target.GetComponentInParent<Canvas>();
        var camera = canvas != null && canvas.renderMode == RenderMode.ScreenSpaceOverlay
            ? null : (canvas != null && canvas.worldCamera != null ? canvas.worldCamera : Camera.main);
        var points = new Vector3[4];
        if (rect != null) rect.GetWorldCorners(points);
        else
        {
            var renderer = target.GetComponent<Renderer>();
            if (renderer == null || camera == null) return Rect.zero;
            var bounds = renderer.bounds;
            // World-space gameplay controls: project all eight bounds corners.
            points = new Vector3[8];
            for (int i = 0; i < 8; i++) points[i] = bounds.center + Vector3.Scale(bounds.extents,
                new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1));
        }
        var min = new Vector2(float.MaxValue, float.MaxValue);
        var max = new Vector2(float.MinValue, float.MinValue);
        foreach (var point in points)
        {
            Vector2 screen = RectTransformUtility.WorldToScreenPoint(camera, point);
            min = Vector2.Min(min, screen);
            max = Vector2.Max(max, screen);
        }
        return Rect.MinMaxRect(min.x, min.y, max.x, max.y);
    }
}
