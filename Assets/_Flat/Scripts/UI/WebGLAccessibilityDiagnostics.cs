using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
#if UNITY_WEBGL && !UNITY_EDITOR
using System.Runtime.InteropServices;
#endif

/// <summary>
/// Opt-in WebGL screen-reader probe. Add to an empty object in a temporary copy
/// of the Flat main menu. Its controls are real Unity UI mirrored in the DOM.
/// It does not use Narration or Overtone and does not affect shipped scenes.
/// </summary>
public sealed class WebGLAccessibilityDiagnostics : MonoBehaviour
{
    private const string FirstId = "aa-poc-first";
    private const string SecondId = "aa-poc-second";
    private const string VolumeId = "aa-poc-volume";

#if UNITY_WEBGL && !UNITY_EDITOR
    [DllImport("__Internal")] private static extern void AA_A11yRegister(string id, string label, string objectName);
    [DllImport("__Internal")] private static extern void AA_A11yRegisterRange(string id, string label, int min, int max, int value, string objectName);
    [DllImport("__Internal")] private static extern void AA_A11yFocus(string id);
    [DllImport("__Internal")] private static extern void AA_A11ySetValue(string id, int value);
    [DllImport("__Internal")] private static extern void AA_A11yAnnounce(string text);
    [DllImport("__Internal")] private static extern void AA_A11yClear();
#endif

    private readonly Dictionary<string, Selectable> controls = new Dictionary<string, Selectable>();
    private GameObject panel;
    private GameObject lastUnityFocus;
    private Coroutine sequence;
    private Slider volumeSlider;

    private IEnumerator Start()
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        if (EventSystem.current == null)
        {
            Debug.LogError("[Accessibility-WebGL] An EventSystem is required.", this);
            yield break;
        }

        panel = new GameObject("WebGL accessibility diagnostic controls",
            typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        panel.transform.SetParent(transform, false);
        panel.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
        panel.GetComponent<Canvas>().sortingOrder = 1000;

        AddButton(FirstId, "Button A", 0, () => Debug.Log("[Accessibility-WebGL] Unity Button A activated"));
        AddButton(SecondId, "Button B", 1, () =>
        {
            Debug.Log("[Accessibility-WebGL] Unity Button B activated");
            Announce("Tutorial step completed.");
        });
        AddSlider();

        // Run without browser/OS reader detection: lack of speech must remain
        // observable, and a user can still explore the DOM buttons manually.
        yield return null;
        sequence = StartCoroutine(DiagnosticSequence());
#else
        Debug.Log("[Accessibility-WebGL] Probe runs only in a WebGL player.");
        yield break;
#endif
    }

    private void AddButton(string id, string label, int index, UnityEngine.Events.UnityAction action)
    {
        var root = new GameObject(label, typeof(RectTransform), typeof(Image), typeof(Button));
        root.transform.SetParent(panel.transform, false);
        var rect = (RectTransform)root.transform;
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0f, 1f);
        rect.sizeDelta = new Vector2(260f, 54f);
        rect.anchoredPosition = new Vector2(16f, -16f - index * 64f);
        var image = root.GetComponent<Image>();
        image.color = new Color(0.06f, 0.21f, 0.28f, 1f);
        var button = root.GetComponent<Button>();
        button.targetGraphic = image;
        button.onClick.AddListener(action);

        var caption = new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI));
        caption.transform.SetParent(root.transform, false);
        var text = caption.GetComponent<TextMeshProUGUI>();
        text.text = label;
        text.fontSize = 23;
        text.color = Color.white;
        text.alignment = TextAlignmentOptions.Center;
        text.raycastTarget = false;
        var textRect = text.rectTransform;
        textRect.anchorMin = Vector2.zero;
        textRect.anchorMax = Vector2.one;
        textRect.offsetMin = textRect.offsetMax = Vector2.zero;

        controls.Add(id, button);
#if UNITY_WEBGL && !UNITY_EDITOR
        AA_A11yRegister(id, label, gameObject.name);
        Debug.Log("[Accessibility-WebGL] DOM button registered -> " + label);
#endif
    }

    private void AddSlider()
    {
        var root = new GameObject("Music Volume", typeof(RectTransform), typeof(Image), typeof(Slider));
        root.transform.SetParent(panel.transform, false);
        var rect = (RectTransform)root.transform;
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0f, 1f);
        rect.sizeDelta = new Vector2(260f, 54f);
        rect.anchoredPosition = new Vector2(16f, -144f);
        root.GetComponent<Image>().color = new Color(0.06f, 0.21f, 0.28f, 1f);

        var handle = new GameObject("Handle", typeof(RectTransform), typeof(Image));
        handle.transform.SetParent(root.transform, false);
        var handleRect = (RectTransform)handle.transform;
        handleRect.sizeDelta = new Vector2(20f, 52f);
        handle.GetComponent<Image>().color = Color.green;

        var caption = new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI));
        caption.transform.SetParent(root.transform, false);
        var text = caption.GetComponent<TextMeshProUGUI>();
        text.fontSize = 19;
        text.color = Color.white;
        text.alignment = TextAlignmentOptions.Center;
        text.raycastTarget = false;
        text.rectTransform.anchorMin = Vector2.zero;
        text.rectTransform.anchorMax = Vector2.one;
        text.rectTransform.offsetMin = text.rectTransform.offsetMax = Vector2.zero;

        volumeSlider = root.GetComponent<Slider>();
        volumeSlider.minValue = 0f;
        volumeSlider.maxValue = 10f;
        volumeSlider.wholeNumbers = true;
        volumeSlider.handleRect = handleRect;
        volumeSlider.value = 5f;
        text.text = "Music Volume: 5";
        volumeSlider.onValueChanged.AddListener(value =>
        {
            text.text = "Music Volume: " + value.ToString("0", CultureInfo.InvariantCulture);
#if UNITY_WEBGL && !UNITY_EDITOR
            AA_A11ySetValue(VolumeId, (int)value);
#endif
            Debug.Log("[Accessibility-WebGL] Unity slider value -> DOM " + value);
        });
        controls.Add(VolumeId, volumeSlider);
#if UNITY_WEBGL && !UNITY_EDITOR
        AA_A11yRegisterRange(VolumeId, "Music Volume", 0, 10, 5, gameObject.name);
        Debug.Log("[Accessibility-WebGL] DOM range registered -> Music Volume");
#endif
    }

    private void Update()
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        if (EventSystem.current == null) return;
        var selected = EventSystem.current.currentSelectedGameObject;
        if (selected == lastUnityFocus) return;
        lastUnityFocus = selected;
        foreach (var pair in controls)
        {
            if (pair.Value != null && pair.Value.gameObject == selected)
            {
                AA_A11yFocus(pair.Key);
                Debug.Log("[Accessibility-WebGL] Unity focus -> DOM " + pair.Key);
                break;
            }
        }
#endif
    }

    private IEnumerator DiagnosticSequence()
    {
        Debug.Log("[Accessibility-WebGL] Diagnostic start. Overtone is not used by this probe.");
        Select(FirstId);
        yield return new WaitForSecondsRealtime(3f);
        Select(SecondId);
        yield return new WaitForSecondsRealtime(3f);
        Announce("Tutorial step completed.");
        Debug.Log("[Accessibility-WebGL] Announcement submitted without changing Unity focus: " +
            (EventSystem.current != null && EventSystem.current.currentSelectedGameObject == controls[SecondId].gameObject));
        yield return new WaitForSecondsRealtime(3f);
        volumeSlider.value = 7f;
        Select(VolumeId);
        sequence = null;
    }

    private void Select(string id)
    {
        if (!controls.TryGetValue(id, out var control) || control == null || EventSystem.current == null) return;
        lastUnityFocus = control.gameObject;
        EventSystem.current.SetSelectedGameObject(control.gameObject);
#if UNITY_WEBGL && !UNITY_EDITOR
        AA_A11yFocus(id);
#endif
        Debug.Log("[Accessibility-WebGL] Unity focus -> DOM " + id);
    }

    private static void Announce(string text)
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        AA_A11yAnnounce(text);
#endif
        Debug.Log("[Accessibility-WebGL] ARIA live announcement -> " + text);
    }

    // Called by the mirrored DOM controls through the Unity WebGL SendMessage API.
    public void OnDomFocus(string id)
    {
        if (!controls.TryGetValue(id, out var control) || control == null || EventSystem.current == null) return;
        lastUnityFocus = control.gameObject;
        EventSystem.current.SetSelectedGameObject(control.gameObject);
        Debug.Log("[Accessibility-WebGL] DOM focus -> Unity " + id);
    }

    public void OnDomActivate(string id)
    {
        if (!controls.TryGetValue(id, out var control) || !(control is Button button) || !button.IsInteractable()) return;
        OnDomFocus(id);
        Debug.Log("[Accessibility-WebGL] DOM activation -> Unity " + id);
        button.onClick.Invoke();
    }

    public void OnDomValue(string data)
    {
        int separator = data.IndexOf('|');
        if (separator < 0 || data.Substring(0, separator) != VolumeId || volumeSlider == null ||
            !volumeSlider.IsInteractable() ||
            !float.TryParse(data.Substring(separator + 1), NumberStyles.Float,
                CultureInfo.InvariantCulture, out var value)) return;
        volumeSlider.value = Mathf.Clamp(value, volumeSlider.minValue, volumeSlider.maxValue);
        Debug.Log("[Accessibility-WebGL] DOM range value -> Unity " + volumeSlider.value);
    }

    private void OnDestroy()
    {
        if (sequence != null) StopCoroutine(sequence);
#if UNITY_WEBGL && !UNITY_EDITOR
        AA_A11yClear();
#endif
        if (panel != null) Destroy(panel);
    }
}
