using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Friendly, scene-independent loading screen for staged Flat games. It uses
/// the artwork already present on the selected menu card, so the startup build
/// does not gain another copy of each game's art.
/// </summary>
public sealed class FlatGameLoadingOverlay : MonoBehaviour
{
    private const int SortingOrder = 32000;

    private readonly List<RectTransform> activityDots = new List<RectTransform>();
    private CanvasGroup canvasGroup;
    private TextMeshProUGUI gameTitleLabel;
    private TextMeshProUGUI statusLabel;
    private RectTransform iconBubble;
    private Image iconImage;
    private Image progressFillImage;
    private RectTransform progressFill;
    private Image cornerGlowLeft;
    private Image cornerGlowRight;
    private Sprite circleSprite;
    private Sprite roundedSprite;
    private Texture2D circleTexture;
    private Texture2D roundedTexture;
    private float targetProgress;
    private float shownProgress;
    private Vector2 iconBasePosition;
    private string announcedMessage;

    public static FlatGameLoadingOverlay Create()
    {
        var root = new GameObject("Flat Game Loading Screen");
        DontDestroyOnLoad(root);

        var overlay = root.AddComponent<FlatGameLoadingOverlay>();
        overlay.Build(root);
        overlay.Hide();
        return overlay;
    }

    public void Show(string sceneName, Sprite gameIcon, string gameTitle, string message, float progress)
    {
        ApplyPalette(sceneName);
        iconImage.sprite = gameIcon;
        iconImage.gameObject.SetActive(gameIcon != null);
        gameTitleLabel.text = string.IsNullOrWhiteSpace(gameTitle)
            ? FlatGameContent.DisplayName(sceneName)
            : gameTitle;

        shownProgress = Mathf.Clamp01(progress);
        targetProgress = shownProgress;
        ApplyProgress(shownProgress);
        announcedMessage = null;
        SetMessage(message);

        canvasGroup.alpha = 1f;
        canvasGroup.blocksRaycasts = true;
        canvasGroup.interactable = true;
    }

    public void Set(string message, float progress)
    {
        targetProgress = Mathf.Clamp01(progress);
        SetMessage(message);
    }

    public void ShowError(string message)
    {
        targetProgress = shownProgress;
        progressFillImage.color = new Color32(205, 73, 86, 255);
        SetMessage(message);
    }

    public void Hide()
    {
        canvasGroup.alpha = 0f;
        canvasGroup.blocksRaycasts = false;
        canvasGroup.interactable = false;
        announcedMessage = null;
    }

    private void Update()
    {
        if (canvasGroup == null || canvasGroup.alpha <= 0f)
        {
            return;
        }

        shownProgress = Mathf.MoveTowards(shownProgress, targetProgress, Time.unscaledDeltaTime * 0.7f);
        ApplyProgress(shownProgress);

        float time = Time.unscaledTime;
        iconBubble.anchoredPosition = iconBasePosition + Vector2.up * (Mathf.Sin(time * 2.2f) * 8f);
        iconBubble.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(time * 1.4f) * 1.5f);

        for (int i = 0; i < activityDots.Count; i++)
        {
            float pulse = 0.72f + 0.28f * (Mathf.Sin(time * 3.2f - i * 0.9f) * 0.5f + 0.5f);
            activityDots[i].localScale = Vector3.one * pulse;
        }
    }

    private void Build(GameObject root)
    {
        CreateRuntimeSprites();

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

        Image background = Rectangle("Background", root.transform, new Color32(8, 36, 62, 255));
        Stretch(background.rectTransform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);

        cornerGlowLeft = Circle("Left Color Bubble", root.transform, Color.white);
        SetRect(cornerGlowLeft.rectTransform, new Vector2(0f, 0f), new Vector2(520f, 520f));
        cornerGlowLeft.rectTransform.anchoredPosition = new Vector2(45f, 15f);

        cornerGlowRight = Circle("Right Color Bubble", root.transform, Color.white);
        SetRect(cornerGlowRight.rectTransform, new Vector2(1f, 1f), new Vector2(620f, 620f));
        cornerGlowRight.rectTransform.anchoredPosition = new Vector2(-50f, -30f);

        Image shadow = RoundedRectangle("Card Shadow", root.transform, new Color32(1, 17, 31, 95));
        SetRect(shadow.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(900f, 650f));
        shadow.rectTransform.anchoredPosition = new Vector2(0f, -18f);

        Image panel = RoundedRectangle("Game Card", root.transform, new Color32(251, 249, 244, 255));
        SetRect(panel.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(900f, 650f));

        TextMeshProUGUI brand = Label("Brand", panel.transform, 25f, new Color32(35, 73, 105, 255));
        brand.text = "ABILITY ARCADE";
        brand.fontStyle = FontStyles.Bold;
        brand.characterSpacing = 5f;
        SetRect(brand.rectTransform, new Vector2(0.5f, 0.91f), new Vector2(560f, 50f));

        Image bubble = Circle("Game Icon Bubble", panel.transform, Color.white);
        iconBubble = bubble.rectTransform;
        SetRect(iconBubble, new Vector2(0.5f, 0.68f), new Vector2(250f, 250f));
        iconBasePosition = Vector2.zero;

        iconImage = Rectangle("Game Icon", iconBubble, Color.white);
        SetRect(iconImage.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(165f, 165f));
        iconImage.preserveAspect = true;

        gameTitleLabel = Label("Game Title", panel.transform, 52f, new Color32(8, 42, 73, 255));
        gameTitleLabel.fontStyle = FontStyles.Bold;
        SetRect(gameTitleLabel.rectTransform, new Vector2(0.5f, 0.43f), new Vector2(760f, 80f));

        statusLabel = Label("Status", panel.transform, 32f, new Color32(54, 83, 107, 255));
        SetRect(statusLabel.rectTransform, new Vector2(0.5f, 0.31f), new Vector2(720f, 70f));

        Image track = RoundedRectangle("Progress Track", panel.transform, new Color32(218, 227, 234, 255));
        SetRect(track.rectTransform, new Vector2(0.5f, 0.19f), new Vector2(650f, 30f));

        progressFillImage = RoundedRectangle("Progress Fill", track.transform, Color.white);
        progressFill = progressFillImage.rectTransform;
        Stretch(progressFill, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        progressFill.pivot = new Vector2(0f, 0.5f);

        var dots = new GameObject("Activity Dots", typeof(RectTransform));
        dots.transform.SetParent(panel.transform, false);
        var dotsRect = dots.GetComponent<RectTransform>();
        SetRect(dotsRect, new Vector2(0.5f, 0.09f), new Vector2(150f, 28f));

        for (int i = 0; i < 3; i++)
        {
            Image dot = Circle("Dot " + (i + 1), dots.transform, new Color32(86, 112, 133, 255));
            SetRect(dot.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(18f, 18f));
            dot.rectTransform.anchoredPosition = new Vector2((i - 1) * 40f, 0f);
            activityDots.Add(dot.rectTransform);
        }
    }

    private void ApplyPalette(string sceneName)
    {
        Color accent = FlatGameContent.AccentColor(sceneName);
        Color soft = FlatGameContent.SoftColor(sceneName);
        progressFillImage.color = accent;
        iconBubble.GetComponent<Image>().color = soft;
        cornerGlowLeft.color = new Color(accent.r, accent.g, accent.b, 0.22f);
        cornerGlowRight.color = new Color(soft.r, soft.g, soft.b, 0.2f);
    }

    private void SetMessage(string message)
    {
        statusLabel.text = message;
        if (message == announcedMessage)
        {
            return;
        }

        announcedMessage = message;
#if UNITY_WEBGL && !UNITY_EDITOR
        WebGLAccessibilityBridge.Announce(gameTitleLabel.text + ". " + message);
#endif
    }

    private void ApplyProgress(float progress)
    {
        progressFill.anchorMax = new Vector2(Mathf.Clamp01(progress), 1f);
    }

    private Image Rectangle(string name, Transform parent, Color color)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var image = go.AddComponent<Image>();
        image.color = color;
        image.raycastTarget = false;
        return image;
    }

    private Image RoundedRectangle(string name, Transform parent, Color color)
    {
        Image image = Rectangle(name, parent, color);
        image.sprite = roundedSprite;
        image.type = Image.Type.Sliced;
        return image;
    }

    private Image Circle(string name, Transform parent, Color color)
    {
        Image image = Rectangle(name, parent, color);
        image.sprite = circleSprite;
        image.preserveAspect = true;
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
        label.textWrappingMode = TextWrappingModes.Normal;
        label.raycastTarget = false;
        return label;
    }

    private void CreateRuntimeSprites()
    {
        circleTexture = ShapeTexture(64, 32f);
        circleTexture.name = "Loading Circle";
        circleSprite = Sprite.Create(circleTexture, new Rect(0f, 0f, 64f, 64f), new Vector2(0.5f, 0.5f), 64f);
        circleSprite.name = "Loading Circle";

        roundedTexture = ShapeTexture(64, 15f);
        roundedTexture.name = "Loading Rounded Rectangle";
        roundedSprite = Sprite.Create(
            roundedTexture,
            new Rect(0f, 0f, 64f, 64f),
            new Vector2(0.5f, 0.5f),
            64f,
            0,
            SpriteMeshType.FullRect,
            new Vector4(16f, 16f, 16f, 16f));
        roundedSprite.name = "Loading Rounded Rectangle";
    }

    private static Texture2D ShapeTexture(int size, float radius)
    {
        var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
        texture.wrapMode = TextureWrapMode.Clamp;
        texture.filterMode = FilterMode.Bilinear;
        var pixels = new Color32[size * size];
        float half = size * 0.5f;
        float inner = half - radius;

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dx = Mathf.Max(Mathf.Abs(x + 0.5f - half) - inner, 0f);
                float dy = Mathf.Max(Mathf.Abs(y + 0.5f - half) - inner, 0f);
                byte alpha = dx * dx + dy * dy <= radius * radius ? (byte)255 : (byte)0;
                pixels[y * size + x] = new Color32(255, 255, 255, alpha);
            }
        }

        texture.SetPixels32(pixels);
        texture.Apply(false, true);
        return texture;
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

    private void OnDestroy()
    {
        if (circleSprite != null) Destroy(circleSprite);
        if (roundedSprite != null) Destroy(roundedSprite);
        if (circleTexture != null) Destroy(circleTexture);
        if (roundedTexture != null) Destroy(roundedTexture);
    }
}
