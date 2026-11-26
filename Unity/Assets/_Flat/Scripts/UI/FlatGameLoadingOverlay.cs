using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// A persistent, scene-independent loading screen for staged Flat games.
/// It is created in code so every game uses the same UI and no game scene has
/// to contain loading objects.
/// </summary>
public sealed class FlatGameLoadingOverlay : MonoBehaviour
{
    private const int SortingOrder = 32000;

    private CanvasGroup canvasGroup;
    private TextMeshProUGUI statusLabel;
    private TextMeshProUGUI percentLabel;
    private RectTransform progressFill;

    public static FlatGameLoadingOverlay Create()
    {
        var root = new GameObject("Flat Game Loading Screen");
        DontDestroyOnLoad(root);

        var overlay = root.AddComponent<FlatGameLoadingOverlay>();
        overlay.Build(root);
        overlay.Hide();
        return overlay;
    }

    public void Show(string message, float progress)
    {
        canvasGroup.alpha = 1f;
        canvasGroup.blocksRaycasts = true;
        canvasGroup.interactable = true;
        Set(message, progress);
    }

    public void Set(string message, float progress)
    {
        float clamped = Mathf.Clamp01(progress);
        statusLabel.text = message;
        percentLabel.text = Mathf.RoundToInt(clamped * 100f) + "%";
        progressFill.anchorMax = new Vector2(clamped, 1f);
    }

    public void ShowError(string message)
    {
        statusLabel.text = message;
        percentLabel.text = "";
        progressFill.anchorMax = new Vector2(0f, 1f);
    }

    public void Hide()
    {
        canvasGroup.alpha = 0f;
        canvasGroup.blocksRaycasts = false;
        canvasGroup.interactable = false;
    }

    private void Build(GameObject root)
    {
        var canvas = root.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = SortingOrder;

        var scaler = root.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;

        root.AddComponent<GraphicRaycaster>();
        canvasGroup = root.AddComponent<CanvasGroup>();

        var background = Rectangle("Background", root.transform, new Color32(5, 24, 43, 255));
        Stretch(background.rectTransform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);

        var panel = Rectangle("Panel", root.transform, new Color32(249, 247, 242, 255));
        SetRect(panel.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(760f, 310f));

        statusLabel = Label("Status", panel.transform, 46f, new Color32(9, 45, 78, 255));
        SetRect(statusLabel.rectTransform, new Vector2(0.5f, 0.67f), new Vector2(650f, 90f));

        var track = Rectangle("Progress Track", panel.transform, new Color32(207, 220, 230, 255));
        SetRect(track.rectTransform, new Vector2(0.5f, 0.38f), new Vector2(620f, 34f));

        var fill = Rectangle("Progress Fill", track.transform, new Color32(42, 184, 116, 255));
        progressFill = fill.rectTransform;
        Stretch(progressFill, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        progressFill.anchorMax = new Vector2(0f, 1f);

        percentLabel = Label("Percent", panel.transform, 30f, new Color32(9, 45, 78, 255));
        SetRect(percentLabel.rectTransform, new Vector2(0.5f, 0.18f), new Vector2(250f, 55f));
    }

    private static Image Rectangle(string name, Transform parent, Color color)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var image = go.AddComponent<Image>();
        image.color = color;
        image.raycastTarget = false;
        return image;
    }

    private static TextMeshProUGUI Label(string name, Transform parent, float size, Color color)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var label = go.AddComponent<TextMeshProUGUI>();
        label.fontSize = size;
        label.color = color;
        label.alignment = TextAlignmentOptions.Center;
        label.enableWordWrapping = true;
        label.raycastTarget = false;
        return label;
    }

    private static void SetRect(RectTransform rect, Vector2 anchor, Vector2 size)
    {
        rect.anchorMin = anchor;
        rect.anchorMax = anchor;
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = Vector2.zero;
        rect.sizeDelta = size;
    }

    private static void Stretch(RectTransform rect, Vector2 min, Vector2 max, Vector2 offsetMin, Vector2 offsetMax)
    {
        rect.anchorMin = min;
        rect.anchorMax = max;
        rect.offsetMin = offsetMin;
        rect.offsetMax = offsetMax;
    }
}
