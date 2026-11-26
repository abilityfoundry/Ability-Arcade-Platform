using System.Collections;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
#if UNITY_EDITOR || UNITY_STANDALONE
using UnityEngine.Localization.Settings;
using UnityEngine.ResourceManagement.AsyncOperations;
#endif

/// <summary>
/// One startup for VR and Flat. Copy always comes from <see cref="XogoCopyCatalog"/>.
/// Word-art sprites (Music Cafe / Mash) are shared via <see cref="XogoLocalizedSprite"/>.
/// VR also rewrites baked scene labels and injects the Settings Language row.
/// Flat desktop may wait on Unity Localization; WebGL and Quest never do.
/// </summary>
[DefaultExecutionOrder(-500)]
public class LocaleBootstrap : MonoBehaviour
{
    private const float InitTimeoutSeconds = 6f;

    private static LocaleBootstrap instance;
    private static bool injectedLanguage;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void SanitizeTmpFallbacks()
    {
        TmpFallbackSanitizer.Run();
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Ensure()
    {
        if (instance != null)
        {
            return;
        }
        var go = new GameObject("LocaleBootstrap");
        go.AddComponent<LocaleBootstrap>();
    }

    private static bool WantsUnityLocalization =>
        XogoShell.IsFlat && !XogoLocale.UseCatalogOnly;

    private void Awake()
    {
        if (instance != null && instance != this)
        {
            Destroy(gameObject);
            return;
        }
        instance = this;
        DontDestroyOnLoad(gameObject);
        if (WantsUnityLocalization && !XogoCopy.IsReady)
        {
            LocalizationViewGate.HideAll();
        }
        StartCoroutine(Boot());
    }

    private void OnEnable()
    {
        SceneManager.sceneLoaded += OnSceneLoaded;
        XogoLocale.Changed += OnLocaleChanged;
    }

    private void OnDisable()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        XogoLocale.Changed -= OnLocaleChanged;
    }

    private IEnumerator Boot()
    {
        if (WantsUnityLocalization)
        {
            yield return InitUnityLocalization();
        }

        XogoCopy.MarkReady();
        ApplyVrShell();
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        injectedLanguage = false;
        ApplyVrShell();
    }

    private static void OnLocaleChanged()
    {
        ApplyUnityLocale();
        if (XogoShell.IsFlat)
        {
            XogoSceneLocalizer.ApplyAll();
            return;
        }

        XogoSceneLocalizer.ApplyAll();
        var language = FindIncludingInactive("Language");
        if (language != null)
        {
            var button = language.GetComponent<UIButton>();
            if (button != null)
            {
                button.ApplyLanguageLabel();
            }
            ApplyLanguageIcon(language);
        }
    }

    private static void ApplyVrShell()
    {
        if (XogoShell.IsFlat)
        {
            XogoSceneLocalizer.ApplyAll();
            return;
        }

        XogoSceneLocalizer.ApplyAll();
        TryInjectLanguageButton();
    }

    private static IEnumerator InitUnityLocalization()
    {
#if UNITY_EDITOR || UNITY_STANDALONE
        AsyncOperationHandle init = default;
        bool started = false;
        try
        {
            init = LocalizationSettings.InitializationOperation;
            started = init.IsValid();
        }
        catch (System.Exception e)
        {
            Debug.LogWarning($"{nameof(LocaleBootstrap)}: {e.Message}");
        }

        if (started)
        {
            float deadline = Time.realtimeSinceStartup + InitTimeoutSeconds;
            while (!init.IsDone && Time.realtimeSinceStartup < deadline)
            {
                yield return null;
            }

            if (init.IsDone && init.Status == AsyncOperationStatus.Succeeded)
            {
                ApplyUnityLocale();
            }
        }
#else
        yield break;
#endif
    }

    private static void ApplyUnityLocale()
    {
        if (!WantsUnityLocalization)
        {
            return;
        }

#if UNITY_EDITOR || UNITY_STANDALONE
        string saved = XogoLocale.CurrentCode();
        if (string.IsNullOrEmpty(saved))
        {
            return;
        }

        try
        {
            var locale = LocalizationSettings.AvailableLocales.GetLocale(saved);
            if (locale != null)
            {
                LocalizationSettings.SelectedLocale = locale;
            }
        }
        catch (System.Exception e)
        {
            Debug.LogWarning($"{nameof(LocaleBootstrap)}: could not restore locale '{saved}' ({e.Message}).");
        }
#endif
    }

    private static void TryInjectLanguageButton()
    {
        if (injectedLanguage || FindIncludingInactive("Language") != null)
        {
            return;
        }

        var panel = FindSettingsHostPanel();
        Transform hostTransform = null;
        if (panel != null)
        {
            hostTransform = FindChild(panel.transform, "AR/VR")
                ?? FindChild(panel.transform, "AR/VR Switch")
                ?? FindChild(panel.transform, "Calibration");
        }

        if (hostTransform == null)
        {
            return;
        }

        var host = hostTransform.gameObject;
        var hostBtn = host.GetComponent<UIButton>();
        var hostUnity = host.GetComponent<Button>();
        var hostRt = host.GetComponent<RectTransform>();
        if (hostBtn == null || hostUnity == null || hostRt == null)
        {
            return;
        }

        var parent = host.transform.parent;
        var parentRt = parent as RectTransform;
        var clone = Object.Instantiate(host, parent);
        clone.name = "Language";
        clone.transform.SetSiblingIndex(host.transform.GetSiblingIndex());

        var cloneRt = clone.GetComponent<RectTransform>();
        cloneRt.localRotation = hostRt.localRotation;
        cloneRt.localScale = Vector3.one;
        cloneRt.sizeDelta = hostRt.sizeDelta;
        cloneRt.anchorMin = hostRt.anchorMin;
        cloneRt.anchorMax = hostRt.anchorMax;
        cloneRt.pivot = hostRt.pivot;

        StripNonLanguageBehaviours(clone);
        ApplyLanguageIcon(clone);

        var langBtn = clone.GetComponent<UIButton>();
        var langUnity = clone.GetComponent<Button>();
        langUnity.onClick = new Button.ButtonClickedEvent();
        langUnity.onClick.AddListener(langBtn.CycleLocale);
        langBtn.ApplyLanguageLabel();

        FitSettingsRow(parentRt);

        // Insert Language into the existing circular Next/Last chain:
        // ... -> previous <-> host -> ... becomes ... -> previous <-> Language <-> host -> ...
        GameObject previous = hostBtn.LastButton;
        langBtn.LastButton = previous;
        langBtn.NextButton = host;
        hostBtn.LastButton = clone;
        if (previous != null)
        {
            var prevBtn = previous.GetComponent<BaseButton>();
            if (prevBtn != null)
            {
                prevBtn.NextButton = clone;
            }
        }

        injectedLanguage = true;
    }

    private static GameObject FindIncludingInactive(string name)
    {
        foreach (var transform in Object.FindObjectsOfType<Transform>(true))
        {
            if (transform != null && transform.name == name)
            {
                return transform.gameObject;
            }
        }
        return null;
    }

    /// <summary>The settings card Language is added to. Null when this scene has no settings row.</summary>
    public static RectTransform SettingsCard()
    {
        GameObject panel = FindSettingsHostPanel();
        return panel != null ? panel.GetComponent<RectTransform>() : null;
    }

    /// <summary>Shrinks a newly added settings row so it stays on the visible card.</summary>
    public static void RefitSettingsCard(RectTransform panelRt)
    {
        FitSettingsRow(panelRt);
    }

    private static GameObject FindSettingsHostPanel()
    {
        GameObject fallback = null;
        foreach (var transform in Object.FindObjectsOfType<Transform>(true))
        {
            if (transform == null || transform.name != "SettingPanel")
            {
                continue;
            }
            fallback = transform.gameObject;
            if (transform.GetComponent<HorizontalLayoutGroup>() != null
                && transform.GetComponentInParent<MainMenuButton>(true) != null)
            {
                return transform.gameObject;
            }
        }
        return fallback;
    }

    // SettingPanel is larger than the visible Settings card (12×6, ExpandedRoot
    // opens at scale 0.5). Fit the five buttons to that card, via sizeDelta —
    // not localScale, which UIButton highlight tweens back to 1.
    private const float ExpandedRootOpenScale = 0.5f;
    private const float SettingsCardInset = 0.8f;

    private static void FitSettingsRow(RectTransform panelRt)
    {
        if (panelRt == null)
        {
            return;
        }

        var children = new List<RectTransform>();
        for (int i = 0; i < panelRt.childCount; i++)
        {
            var child = panelRt.GetChild(i) as RectTransform;
            if (child != null && child.gameObject.activeSelf)
            {
                children.Add(child);
            }
        }

        int n = children.Count;
        if (n == 0)
        {
            return;
        }

        var grid = panelRt.GetComponent<GridLayoutGroup>();
        if (grid != null)
        {
            FitSettingsGrid(panelRt, grid, n);
            return;
        }

        var hlg = panelRt.GetComponent<HorizontalLayoutGroup>();
        var menu = panelRt.GetComponentInParent<MainMenuButton>(true);
        if (menu != null && menu.expandedSize.x > 0.01f)
        {
            float cardInPanel = menu.expandedSize.x / ExpandedRootOpenScale;
            if (panelRt.sizeDelta.x > cardInPanel)
            {
                panelRt.sizeDelta = new Vector2(cardInPanel, panelRt.sizeDelta.y);
            }
        }

        float spacing = hlg != null ? hlg.spacing : 1f;
        float pad = hlg != null ? hlg.padding.horizontal : 0f;
        if (n > 4 && hlg != null)
        {
            spacing = Mathf.Min(spacing, 0.55f);
            hlg.spacing = spacing;
        }

        float buttonW = children[0].sizeDelta.x;
        if (buttonW < 0.01f)
        {
            buttonW = children[0].rect.width;
        }

        float budget = VisibleSettingsWidth(panelRt) - pad;
        float scale = (n * buttonW) > 0.01f
            ? Mathf.Min(1f, (budget - spacing * (n - 1)) / (n * buttonW))
            : 1f;
        if (scale >= 0.999f)
        {
            LayoutRebuilder.ForceRebuildLayoutImmediate(panelRt);
            return;
        }

        for (int i = 0; i < n; i++)
        {
            ShrinkSettingsButton(children[i], scale);
        }

        LayoutRebuilder.ForceRebuildLayoutImmediate(panelRt);
    }

    private static float VisibleSettingsWidth(RectTransform panelRt)
    {
        float panelW = panelRt.rect.width;
        if (panelW < 0.01f)
        {
            panelW = panelRt.sizeDelta.x;
        }

        var menu = panelRt.GetComponentInParent<MainMenuButton>(true);
        if (menu != null && menu.expandedSize.x > 0.01f)
        {
            float cardInPanel = menu.expandedSize.x / ExpandedRootOpenScale;
            panelW = Mathf.Min(panelW, cardInPanel);
        }

        return Mathf.Max(0.01f, panelW - SettingsCardInset);
    }

    private static void ShrinkSettingsButton(RectTransform button, float scale)
    {
        button.localScale = Vector3.one;
        button.sizeDelta = new Vector2(button.sizeDelta.x * scale, button.sizeDelta.y * scale);

        var layout = button.GetComponent<LayoutElement>();
        if (layout != null)
        {
            if (layout.preferredWidth > 0f)
            {
                layout.preferredWidth *= scale;
            }
            if (layout.preferredHeight > 0f)
            {
                layout.preferredHeight *= scale;
            }
        }

        for (int i = 0; i < button.childCount; i++)
        {
            var child = button.GetChild(i) as RectTransform;
            if (child == null)
            {
                continue;
            }
            bool stretchX = !Mathf.Approximately(child.anchorMin.x, child.anchorMax.x);
            bool stretchY = !Mathf.Approximately(child.anchorMin.y, child.anchorMax.y);
            if (!stretchX || !stretchY)
            {
                child.anchoredPosition = new Vector2(
                    stretchX ? child.anchoredPosition.x : child.anchoredPosition.x * scale,
                    stretchY ? child.anchoredPosition.y : child.anchoredPosition.y * scale);
                child.sizeDelta = new Vector2(
                    stretchX ? child.sizeDelta.x : child.sizeDelta.x * scale,
                    stretchY ? child.sizeDelta.y : child.sizeDelta.y * scale);
            }
        }
    }

    private static void FitSettingsGrid(RectTransform panelRt, GridLayoutGroup grid, int n)
    {
        float panelW = panelRt.sizeDelta.x;
        float panelH = panelRt.sizeDelta.y;
        int columns = Mathf.Max(1, Mathf.CeilToInt(n / 2f));
        if (columns < 3 && n >= 5)
        {
            columns = 3;
        }

        float spacingX = grid.spacing.x;
        float spacingY = grid.spacing.y;
        float cellW = (panelW - spacingX * (columns - 1)) / columns;
        int rows = Mathf.CeilToInt(n / (float)columns);
        float cellH = (panelH - spacingY * (rows - 1)) / rows;
        float aspect = grid.cellSize.y > 0.01f ? grid.cellSize.x / grid.cellSize.y : 1f;
        if (cellW / aspect < cellH)
        {
            cellH = cellW / aspect;
        }
        else
        {
            cellW = cellH * aspect;
        }

        grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
        grid.constraintCount = columns;
        grid.cellSize = new Vector2(Mathf.Max(0.2f, cellW), Mathf.Max(0.2f, cellH));
        LayoutRebuilder.ForceRebuildLayoutImmediate(panelRt);
    }

    private static Transform FindChild(Transform parent, string name)
    {
        if (parent == null)
        {
            return null;
        }
        for (int i = 0; i < parent.childCount; i++)
        {
            var child = parent.GetChild(i);
            if (child.name == name)
            {
                return child;
            }
        }
        return null;
    }

    private static void StripNonLanguageBehaviours(GameObject clone)
    {
        foreach (var leftover in clone.GetComponentsInChildren<UpdateFocusText>(true))
        {
            Object.Destroy(leftover);
        }
        foreach (var leftover in clone.GetComponentsInChildren<UpdateContrastText>(true))
        {
            Object.Destroy(leftover);
        }
        foreach (var leftover in clone.GetComponentsInChildren<UpdateSwitchText>(true))
        {
            Object.Destroy(leftover);
        }
    }

    private static Sprite cachedLanguageSprite;

    private static void ApplyLanguageIcon(GameObject clone)
    {
        if (clone == null)
        {
            return;
        }

        var decorative = clone.transform.Find("GameIcon");
        if (decorative != null)
        {
            decorative.gameObject.SetActive(false);
        }

        Sprite language = LoadLanguageSprite();
        if (language == null)
        {
            return;
        }

        bool applied = false;
        foreach (var image in clone.GetComponentsInChildren<Image>(true))
        {
            if (image == null)
            {
                continue;
            }

            string objectName = image.gameObject.name;
            string spriteName = image.sprite != null ? image.sprite.name : "";
            bool isIconSlot = objectName == "Icon" || objectName.StartsWith("Icon");
            bool isHeadsetGlyph = spriteName == "ARVR" || spriteName.IndexOf("ARVR") >= 0;
            if (!isIconSlot && !isHeadsetGlyph)
            {
                continue;
            }

            image.sprite = language;
            image.preserveAspect = true;
            image.enabled = true;
            image.gameObject.SetActive(true);
            applied = true;
        }

        if (!applied)
        {
            Debug.LogWarning("LocaleBootstrap: Language icon slot not found on " + clone.name);
        }
    }

    private static Sprite LoadLanguageSprite()
    {
        if (cachedLanguageSprite != null)
        {
            return cachedLanguageSprite;
        }

        cachedLanguageSprite = Resources.Load<Sprite>("UI/Language");
        if (cachedLanguageSprite == null)
        {
            var sprites = Resources.LoadAll<Sprite>("UI/Language");
            if (sprites != null && sprites.Length > 0)
            {
                cachedLanguageSprite = sprites[0];
            }
        }

        if (cachedLanguageSprite == null)
        {
            var tex = Resources.Load<Texture2D>("UI/Language");
            if (tex != null)
            {
                cachedLanguageSprite = Sprite.Create(
                    tex,
                    new Rect(0, 0, tex.width, tex.height),
                    new Vector2(0.5f, 0.5f),
                    100f);
            }
        }

        if (cachedLanguageSprite == null)
        {
            cachedLanguageSprite = BuildFallbackGlobeSprite();
            Debug.LogWarning("LocaleBootstrap: Resources/UI/Language missing; using fallback globe sprite.");
        }

        return cachedLanguageSprite;
    }

    private static Sprite BuildFallbackGlobeSprite()
    {
        const int size = 128;
        const int stroke = 8;
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Bilinear;
        var clear = new Color32(0, 0, 0, 0);
        var white = new Color32(255, 255, 255, 255);
        var pixels = new Color32[size * size];
        for (int i = 0; i < pixels.Length; i++)
        {
            pixels[i] = clear;
        }

        float cx = (size - 1) * 0.5f;
        float cy = (size - 1) * 0.5f;
        float r = size * 0.5f - 14f;

        void Stamp(int x, int y)
        {
            if (x < 0 || y < 0 || x >= size || y >= size)
            {
                return;
            }
            pixels[y * size + x] = white;
        }

        void Ring(float radius, float thickness)
        {
            float outer = radius + thickness * 0.5f;
            float inner = radius - thickness * 0.5f;
            float outerSq = outer * outer;
            float innerSq = Mathf.Max(0f, inner * inner);
            int min = Mathf.FloorToInt(cx - outer - 1);
            int max = Mathf.CeilToInt(cx + outer + 1);
            for (int y = min; y <= max; y++)
            {
                for (int x = min; x <= max; x++)
                {
                    float dx = x - cx;
                    float dy = y - cy;
                    float d = dx * dx + dy * dy;
                    if (d <= outerSq && d >= innerSq)
                    {
                        Stamp(x, y);
                    }
                }
            }
        }

        void EllipseRing(float rx, float ry, float thickness)
        {
            int minX = Mathf.FloorToInt(cx - rx - thickness);
            int maxX = Mathf.CeilToInt(cx + rx + thickness);
            int minY = Mathf.FloorToInt(cy - ry - thickness);
            int maxY = Mathf.CeilToInt(cy + ry + thickness);
            float invRx = 1f / Mathf.Max(0.01f, rx);
            float invRy = 1f / Mathf.Max(0.01f, ry);
            for (int y = minY; y <= maxY; y++)
            {
                for (int x = minX; x <= maxX; x++)
                {
                    float nx = (x - cx) * invRx;
                    float ny = (y - cy) * invRy;
                    float d = Mathf.Sqrt(nx * nx + ny * ny);
                    float edge = Mathf.Abs(d - 1f) * Mathf.Min(rx, ry);
                    if (edge <= thickness * 0.5f)
                    {
                        float dist = (x - cx) * (x - cx) + (y - cy) * (y - cy);
                        if (dist <= (r + 1f) * (r + 1f))
                        {
                            Stamp(x, y);
                        }
                    }
                }
            }
        }

        void HorizontalBand(float y, float thickness)
        {
            int y0 = Mathf.FloorToInt(y - thickness * 0.5f);
            int y1 = Mathf.CeilToInt(y + thickness * 0.5f);
            for (int yy = y0; yy <= y1; yy++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = x - cx;
                    float dy = yy - cy;
                    if (dx * dx + dy * dy <= r * r)
                    {
                        Stamp(x, yy);
                    }
                }
            }
        }

        Ring(r, stroke);
        EllipseRing(r * 0.45f, r, stroke - 2);
        HorizontalBand(cy, stroke - 2);
        float savedCy = cy;
        cy = savedCy - r * 0.38f;
        EllipseRing(r * 0.78f, r * 0.28f, stroke - 3);
        cy = savedCy + r * 0.38f;
        EllipseRing(r * 0.78f, r * 0.28f, stroke - 3);
        cy = savedCy;

        tex.SetPixels32(pixels);
        tex.Apply(false, true);
        return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
    }
}

/// <summary>
/// Replaces TMP labels and BaseButton narration tags whose text matches a
/// catalog entry in any locale.
/// </summary>
public static class XogoSceneLocalizer
{
    private static readonly Regex StepPattern = new Regex(
        @"^(?:Step|步骤|步驟|ステップ|Paso)\s+(\d+)\s*/\s*(\d+)$",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

    private static readonly Dictionary<int, Sprite> ImageOriginals = new Dictionary<int, Sprite>();
    private static readonly HashSet<int> HiddenWordArtLabels = new HashSet<int>();

    public static void ApplyAll()
    {
        HiddenWordArtLabels.Clear();
        ApplySprites();

        foreach (var icon in Object.FindObjectsOfType<DynamicButtonIcon>(true))
        {
            if (icon == null)
            {
                continue;
            }
            bool changed = false;
            if (!string.IsNullOrEmpty(icon.prefix))
            {
                string key = XogoCopy.KeyForEnglishOrAny(icon.prefix);
                if (key != null)
                {
                    icon.prefix = XogoCopy.Get(key);
                    changed = true;
                }
            }
            if (!string.IsNullOrEmpty(icon.suffix))
            {
                string key = XogoCopy.KeyForEnglishOrAny(icon.suffix);
                if (key != null)
                {
                    icon.suffix = XogoCopy.Get(key);
                    changed = true;
                }
            }
            if (changed)
            {
                icon.UpdateButtonText();
            }
        }

        foreach (var label in Object.FindObjectsOfType<TMP_Text>(true))
        {
            if (label == null)
            {
                continue;
            }
            if (!XogoShell.IsFlat)
            {
                XogoTextFit.Apply(label);
            }
            if (HiddenWordArtLabels.Contains(label.GetInstanceID()))
            {
                continue;
            }
            if (label.GetComponent<DynamicButtonIcon>() != null)
            {
                continue;
            }
            if (label.GetComponentInParent<ProfileButton>(true) != null ||
                label.GetComponentInParent<AddAccountButton>(true) != null)
            {
                continue;
            }
            if (!string.IsNullOrEmpty(label.text) && label.text.IndexOf("<sprite") >= 0)
            {
                continue;
            }
            Match step = StepPattern.Match(label.text ?? "");
            if (step.Success)
            {
                label.text = XogoCopy.Format(XogoCopy.Key.Step, step.Groups[1].Value, step.Groups[2].Value);
                continue;
            }
            string key = XogoCopy.KeyForEnglishOrAny(label.text);
            if (key != null)
            {
                label.text = XogoCopy.Get(key);
            }
        }

        foreach (var button in Object.FindObjectsOfType<BaseButton>(true))
        {
            if (button == null || string.IsNullOrEmpty(button.tag) || button.tag.Trim().Length == 0)
            {
                continue;
            }
            string key = XogoCopy.KeyForEnglishOrAny(button.tag);
            if (key != null)
            {
                button.tag = XogoCopy.Get(key);
            }
        }
    }

    public static void ApplySprites()
    {
        foreach (var image in Object.FindObjectsOfType<Image>(true))
        {
            if (image == null || image.sprite == null)
            {
                continue;
            }
            int id = image.GetInstanceID();
            if (!ImageOriginals.ContainsKey(id))
            {
                ImageOriginals[id] = image.sprite;
            }
            Sprite original = ImageOriginals[id];
            Sprite resolved = XogoLocalizedSprite.Resolve(original);
            if (resolved != null)
            {
                image.sprite = resolved;
            }
            bool swapped = resolved != null && resolved != original;
            if (XogoLocalizedSprite.IsWordArt(original))
            {
                SetWordArtOverlayVisible(image.transform, !swapped);
            }
        }

        foreach (var renderer in Object.FindObjectsOfType<SpriteRenderer>(true))
        {
            if (renderer == null || renderer.sprite == null)
            {
                continue;
            }
            int id = renderer.GetInstanceID();
            if (!ImageOriginals.ContainsKey(id))
            {
                ImageOriginals[id] = renderer.sprite;
            }
            Sprite original = ImageOriginals[id];
            Sprite resolved = XogoLocalizedSprite.Resolve(original);
            if (resolved != null)
            {
                renderer.sprite = resolved;
            }
            bool swapped = resolved != null && resolved != original;
            if (XogoLocalizedSprite.IsWordArt(original))
            {
                SetWordArtOverlayVisible(renderer.transform, !swapped);
            }
        }
    }

    private static void SetWordArtOverlayVisible(Transform root, bool visible)
    {
        if (root == null)
        {
            return;
        }
        var labels = root.GetComponentsInChildren<TMP_Text>(true);
        for (int i = 0; i < labels.Length; i++)
        {
            TMP_Text label = labels[i];
            if (label == null ||
                label.GetComponent<DynamicButtonIcon>() != null ||
                label.GetComponent<DynamicButtonLabel>() != null)
            {
                continue;
            }
            if (visible)
            {
                label.enabled = true;
            }
            else
            {
                label.enabled = false;
                HiddenWordArtLabels.Add(label.GetInstanceID());
            }
        }
    }
}
