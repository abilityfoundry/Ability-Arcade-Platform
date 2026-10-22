using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Opt-in, small real world-space UI for a headset smoke test. Add to an empty
/// object in a test scene; never auto-created in production scenes.
/// Runs once on entry so a missing OS reader cannot prevent starting the test.
/// Existing XR ray input can activate "Run again"; no input actions are replaced.
/// </summary>
public sealed class UnityAccessibilityDiagnostics : MonoBehaviour
{
    private GameObject panel, buttonA, buttonB;
    private Slider slider;
    private Coroutine running;

    private IEnumerator Start()
    {
        while (Camera.main == null) yield return null;
        var camera = Camera.main;
        panel = new GameObject("Accessibility diagnostic controls", typeof(RectTransform), typeof(Canvas));
        panel.transform.SetParent(transform, false);
        var canvas = panel.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;
        canvas.worldCamera = camera;
        panel.AddComponent<UnityEngine.XR.Interaction.Toolkit.UI.TrackedDeviceGraphicRaycaster>();
        var rect = (RectTransform)panel.transform;
        rect.sizeDelta = new Vector2(620, 520);
        panel.transform.SetPositionAndRotation(camera.transform.position + camera.transform.forward * 2,
            camera.transform.rotation);
        panel.transform.localScale = Vector3.one * 0.002f;
        buttonA = MakeButton("Button A", 190, () => Debug.Log("[Accessibility] Button A activated"));
        buttonB = MakeButton("Button B", 115, () => Debug.Log("[Accessibility] Button B activated"));
        var sliderObject = MakeControl("Music Volume", 40);
        slider = sliderObject.AddComponent<Slider>();
        slider.minValue = 0;
        slider.maxValue = 10;
        slider.wholeNumbers = true;
        slider.value = 5;
        // A real slider handle lets both XR dragging and OS increment/decrement work.
        var handle = new GameObject("Handle", typeof(RectTransform), typeof(Image));
        handle.transform.SetParent(sliderObject.transform, false);
        ((RectTransform)handle.transform).sizeDelta = new Vector2(18, 50);
        slider.handleRect = (RectTransform)handle.transform;
        slider.targetGraphic = handle.GetComponent<Image>();
        slider.onValueChanged.AddListener(value => sliderObject.GetComponentInChildren<TMP_Text>().text = "Music Volume: " + value);
        yield return null;
        RunSequence();
    }

    private GameObject MakeControl(string label, float y)
    {
        var control = new GameObject(label, typeof(RectTransform), typeof(Image));
        control.transform.SetParent(panel.transform, false);
        var rect = (RectTransform)control.transform;
        rect.sizeDelta = new Vector2(580, 64);
        rect.anchoredPosition = new Vector2(0, y);
        control.GetComponent<Image>().color = new Color(0.06f, 0.12f, 0.22f, 1);
        var caption = new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI));
        caption.transform.SetParent(control.transform, false);
        var text = caption.GetComponent<TextMeshProUGUI>();
        text.text = label;
        text.fontSize = 26;
        text.alignment = TextAlignmentOptions.Center;
        text.raycastTarget = false;
        text.rectTransform.sizeDelta = rect.sizeDelta;
        return control;
    }

    private GameObject MakeButton(string label, float y, UnityEngine.Events.UnityAction action)
    {
        var control = MakeControl(label, y);
        control.AddComponent<Button>().onClick.AddListener(action);
        return control;
    }

    public void RunSequence()
    {
        if (running != null) StopCoroutine(running);
        running = StartCoroutine(Sequence());
    }

    private IEnumerator Sequence()
    {
        Debug.Log("[Accessibility] Diagnostic start. Narration setting: " + GameManager.isTTSOn +
            "; screen reader enabled: " + UnityAccessibilityNarration.IsScreenReaderEnabled);
        Focus(buttonA);
        yield return new WaitForSecondsRealtime(3);
        Focus(buttonB);
        yield return new WaitForSecondsRealtime(3);
        Narration.Speak("Welcome to Ability Arcade");
        Debug.Log("[Accessibility] Announcement submitted; application focus remains Button B: " + (GameManager.currentButton == buttonB));
        yield return new WaitForSecondsRealtime(3);
        slider.value = 7;
        Focus(slider.gameObject);
        yield return new WaitForSecondsRealtime(3);
        Focus(buttonA);
        yield return new WaitForSecondsRealtime(3);
        Focus(buttonB);
        Debug.Log("[Accessibility] Diagnostic complete. Verify OS focus confirmations and actual audible speech on the headset.");
        running = null;
    }

    private static void Focus(GameObject target)
    {
        GameManager.currentButton = target;
        Narration.SpeakCurrentButton();
    }

    private void OnDestroy()
    {
        if (panel != null) Destroy(panel);
    }
}
