using System.Collections.Generic;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Music Cafe's timing zone, drawn behind the moving fruit, and the feedback for each judgement.
/// The bands use the same numbers as <see cref="MusicManager.GradeForSpan"/>: a fruit earns the
/// innermost band any of its visible pixels touch. The coloured slot is exactly the scoring
/// window; the wood-coloured rim sits just outside it, like the board's own frame.
/// Feedback stays gentle for rehabilitation players: no strobing, one soft flare per hit, a quiet
/// Miss. The bands stay still while fruit falls, so players are never told the grade early.
/// The judgement words themselves are MusicButton's existing pop-up. High contrast makes the
/// bands solid; focus mode drops the sparkles.
/// </summary>
public class MusicHitZoneView : MonoBehaviour
{
    // Grades as NoteMovement.EvaluateGrade returns them.
    private const int Good = 1, Great = 2, Perfect = 3;

    private const float RailWidth = 24f;      // wider than a fruit, so the fruit sits inside
    private const float LabelWidth = 11f;     // keeps the labels on the board beside the rail
    private const float Rim = 0.5f;           // wood rim just outside the scoring window
    private const float FlareSeconds = 0.35f;

    // Static fills that sit on the cream board. They step clearly in lightness as well as hue
    // (light mint, mid blue, deep honey), so neighbouring bands stay apart without any animation.
    // Labels use darker inks, each above 4.5:1 on the cream board.
    private static readonly Color[] Fill =
    {
        Color.clear, new Color(0.74f, 0.91f, 0.78f), new Color(0.40f, 0.65f, 0.95f), new Color(1f, 0.76f, 0.20f)
    };
    // Stronger shades for the hit ring and stars.
    private static readonly Color[] Accent =
    {
        Color.clear, new Color(0.30f, 0.76f, 0.52f), new Color(0.30f, 0.60f, 0.95f), new Color(1f, 0.70f, 0.12f)
    };
    private static readonly Color[] Bold =
    {
        Color.clear, new Color(0f, 0.86f, 0.74f), new Color(0.35f, 0.66f, 1f), new Color(1f, 0.86f, 0.2f)
    };
    private static readonly Color[] Ink =
    {
        Color.clear, new Color(0.09f, 0.38f, 0.22f), new Color(0.14f, 0.31f, 0.56f), new Color(0.50f, 0.30f, 0f)
    };
    private static readonly Color Wood = new Color(0.56f, 0.34f, 0.17f);       // the board frame's brown
    private static readonly Color Paper = new Color(0.99f, 0.95f, 0.87f);      // the board's cream
    private static readonly Color HoneyRim = new Color(0.80f, 0.50f, 0.08f);
    private static readonly Color MissColor = new Color(0.80f, 0.78f, 0.74f);  // warm grey

    private static Sprite roundedSprite, starSprite, ringSprite, glowSprite;

    private MusicManager manager;
    private RectTransform root, slot;
    private float center, perfectHalf;
    private Image frame, slotFill, perfectGlow, perfectRim;
    private readonly List<Image>[] bands = { null, new List<Image>(), new List<Image>(), new List<Image>() };
    private readonly List<Image> separators = new List<Image>();
    private readonly TextMeshProUGUI[] labels = new TextMeshProUGUI[4];
    private readonly float[] flare = new float[4];
    private float missDim;
    private bool highContrast, focusMode;
    private GameManager subscribed;

    public void Build(MusicManager owner)
    {
        manager = owner;
        root = (RectTransform)transform;
        center = manager.HitZoneCenterY;
        float half = manager.HitZoneHalfHeight;
        perfectHalf = half * NoteMovement.PerfectZoneRatio;
        float greatHalf = half * NoteMovement.GreatZoneRatio;

        // Children are placed relative to the judgement line.
        root.anchoredPosition = new Vector2(0f, center);
        root.sizeDelta = Vector2.zero;

        // A rounded slot set into the board: wood rim outside, the window itself inside.
        frame = AddImage(root, "Zone Rim", RoundedSprite(), 0f, 0f, RailWidth + 2f * Rim, 2f * (half + Rim));
        Round(frame, 1.6f);
        slotFill = AddImage(root, "Zone Slot", RoundedSprite(), 0f, 0f, RailWidth, 2f * half);
        Round(slotFill, 1.2f);
        // The slot masks the bands so they follow its rounded corners.
        slotFill.gameObject.AddComponent<Mask>().showMaskGraphic = true;
        slot = slotFill.rectTransform;

        foreach (float sign in new[] { 1f, -1f })
        {
            bands[Good].Add(AddImage(slot, "Good Zone", null, 0f, sign * (greatHalf + half) * 0.5f, RailWidth, half - greatHalf));
            bands[Great].Add(AddImage(slot, "Great Zone", null, 0f, sign * (perfectHalf + greatHalf) * 0.5f, RailWidth, greatHalf - perfectHalf));
        }
        bands[Perfect].Add(AddImage(slot, "Perfect Zone", null, 0f, 0f, RailWidth, 2f * perfectHalf));
        // Paper-coloured rules on the band boundaries, like printed stripes.
        foreach (float y in new[] { greatHalf, -greatHalf })
        {
            separators.Add(AddImage(slot, "Band Separator", null, 0f, y, RailWidth, 0.28f));
        }

        // The Perfect bar runs a little past the rim, like a judgement line across the slot.
        // It only grows sideways, so it never looks taller than the Perfect band.
        float barWidth = RailWidth + 2f * Rim + 2.4f;
        perfectGlow = AddImage(root, "Perfect Glow", GlowSprite(), 0f, 0f, barWidth + 8f, 2f * perfectHalf);
        perfectRim = AddImage(root, "Perfect Bar Rim", RoundedSprite(), 0f, 0f, barWidth, 2f * perfectHalf);
        Round(perfectRim, perfectHalf);
        Image bar = AddImage(root, "Perfect Bar", RoundedSprite(), 0f, 0f, barWidth - 0.6f, 2f * perfectHalf - 0.5f);
        Round(bar, perfectHalf - 0.25f);
        bands[Perfect].Add(bar);

        float labelX = RailWidth * 0.5f + Rim + 2.2f + LabelWidth * 0.5f;
        labels[Good] = AddText("Good Label", labelX, (greatHalf + half) * 0.5f, LabelWidth, half - greatHalf, 2.2f, TextAlignmentOptions.MidlineLeft);
        labels[Great] = AddText("Great Label", labelX, (perfectHalf + greatHalf) * 0.5f, LabelWidth, greatHalf - perfectHalf, 2.2f, TextAlignmentOptions.MidlineLeft);
        labels[Perfect] = AddText("Perfect Label", labelX, 0f, LabelWidth, 3f, 2.2f, TextAlignmentOptions.MidlineLeft);

        RefreshLabels();
        Subscribe();
        ApplyAccessibility();
    }

    // Sets a sliced rounded sprite's corner radius in track units.
    private static void Round(Image image, float radius)
    {
        image.type = Image.Type.Sliced;
        image.pixelsPerUnitMultiplier = 24f / (Mathf.Max(0.1f, radius) * image.pixelsPerUnit);
    }

    private void OnEnable()
    {
        XogoLocale.Changed += RefreshLabels;
        Subscribe();
    }

    private void OnDisable()
    {
        XogoLocale.Changed -= RefreshLabels;
        if (subscribed != null)
        {
            subscribed.OnContrastChanged -= OnContrastChanged;
            subscribed.OnDesaturationChanged -= OnDesaturationChanged;
            subscribed = null;
        }
    }

    private void Subscribe()
    {
        if (subscribed != null || GameManager.instance == null || root == null) return;
        subscribed = GameManager.instance;
        subscribed.OnContrastChanged += OnContrastChanged;
        subscribed.OnDesaturationChanged += OnDesaturationChanged;
    }

    private void OnContrastChanged(bool on) => ApplyAccessibility();
    private void OnDesaturationChanged(bool on) => ApplyAccessibility();

    private void ApplyAccessibility()
    {
        highContrast = GameManager.instance != null && GameManager.instance.isColorEnhencedMode;
        focusMode = GameManager.instance != null && GameManager.instance.IsDesaturated;

        frame.color = highContrast ? Color.black : Wood;
        slotFill.color = highContrast ? Color.black : Paper;
        perfectRim.color = highContrast ? Color.black : HoneyRim;
        // Dark rules in high contrast, so bands never rely on colour alone.
        foreach (Image separator in separators)
        {
            separator.color = highContrast ? Color.black : new Color(Paper.r, Paper.g, Paper.b, 0.9f);
        }
        for (int grade = Good; grade <= Perfect; grade++)
        {
            labels[grade].fontSize = highContrast ? 2.4f : 2.2f;
            labels[grade].fontStyle = FontStyles.Bold;
        }
        Update();
    }

    private void RefreshLabels()
    {
        if (labels[Good] == null) return;
        labels[Good].text = XogoCopy.Get(XogoCopy.Key.MusicZoneGood);
        labels[Great].text = XogoCopy.Get(XogoCopy.Key.MusicZoneGreat);
        labels[Perfect].text = XogoCopy.Get(XogoCopy.Key.MusicZonePerfect);
    }

    // The bands never react to where the fruit is; they only change briefly after a press.
    private void Update()
    {
        if (manager == null) return;

        float decay = Time.deltaTime / FlareSeconds;
        missDim = Mathf.Max(0f, missDim - decay);
        for (int grade = Good; grade <= Perfect; grade++)
        {
            flare[grade] = Mathf.Max(0f, flare[grade] - decay);
            Color color = highContrast ? Bold[grade] : Fill[grade];
            color = Color.Lerp(color, Color.white, flare[grade] * 0.55f);
            color = Color.Lerp(color, MissColor, missDim * 0.65f);
            foreach (Image band in bands[grade]) SetColor(band, color);
            SetColor(labels[grade], highContrast ? Color.black : Ink[grade]);
        }

        Color glowColor = highContrast ? Bold[Perfect] : Accent[Perfect];
        glowColor.a = Mathf.Clamp01((0.45f + flare[Perfect] * 0.4f) * (1f - 0.6f * missDim));
        SetColor(perfectGlow, glowColor);
    }

    // Only touch colours that changed, so idle frames do not rebuild the canvas.
    private static void SetColor(Graphic graphic, Color color)
    {
        if (graphic.color != color) graphic.color = color;
    }

    /// <summary>Feedback for a judged fruit. fruitCenterY and fruitHeight are in track space.</summary>
    public void PlayJudgement(int grade, float fruitCenterY, float fruitHeight)
    {
        if (grade <= 0)
        {
            PlayMiss();
            return;
        }

        flare[grade] = 1f;
        Vector2 at = new Vector2(0f, fruitCenterY - center);
        Color color = highContrast ? Bold[grade] : Accent[grade];

        // One soft ring that grows out of the fruit; never a full-screen flash.
        Image ring = AddImage(root, "Hit Ring", RingSprite(), at.x, at.y, fruitHeight * 1.1f, fruitHeight * 1.1f);
        ring.color = new Color(color.r, color.g, color.b, 0.8f);
        ring.transform.DOScale(grade == Perfect ? 1.7f : 1.5f, 0.4f).SetEase(Ease.OutCubic).SetLink(ring.gameObject);
        ring.DOFade(0f, 0.4f).SetEase(Ease.OutQuad).SetLink(ring.gameObject)
            .OnComplete(() => Destroy(ring.gameObject));

        // Little stars, like the ones on the game's own GOOD!/PERFECT! stickers.
        if (!focusMode)
        {
            int count = grade == Perfect ? 7 : grade == Great ? 5 : 3;
            float offset = Random.Range(0f, 360f);
            for (int i = 0; i < count; i++)
            {
                float angle = (offset + i * 360f / count + Random.Range(-15f, 15f)) * Mathf.Deg2Rad;
                Vector2 direction = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                float distance = fruitHeight * Random.Range(0.75f, 1.0f);
                float size = Random.Range(2.2f, 3.2f);
                Image star = AddImage(root, "Hit Star", StarSprite(), at.x, at.y, size, size);
                star.color = Color.Lerp(color, Color.white, 0.2f);
                star.rectTransform.localEulerAngles = new Vector3(0f, 0f, Random.Range(-20f, 20f));
                star.rectTransform.DOAnchorPos(at + direction * distance, 0.5f).SetEase(Ease.OutCubic).SetLink(star.gameObject);
                star.transform.DORotate(new Vector3(0f, 0f, Random.Range(-60f, 60f)), 0.5f, RotateMode.LocalAxisAdd).SetLink(star.gameObject);
                star.transform.DOScale(0.5f, 0.5f).SetEase(Ease.InQuad).SetLink(star.gameObject);
                star.DOFade(0f, 0.25f).SetDelay(0.25f).SetLink(star.gameObject)
                    .OnComplete(() => Destroy(star.gameObject));
            }
        }
    }

    /// <summary>A quiet Miss: the bands grey out briefly. No ring, no sparkles, no shake.</summary>
    public void PlayMiss()
    {
        missDim = 1f;
    }

    private static Image AddImage(Transform parent, string name, Sprite sprite, float x, float y, float width, float height)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        go.transform.SetParent(parent, false);
        RectTransform rect = (RectTransform)go.transform;
        rect.anchoredPosition = new Vector2(x, y);
        rect.sizeDelta = new Vector2(width, height);
        Image image = go.GetComponent<Image>();
        image.sprite = sprite;
        image.raycastTarget = false;
        return image;
    }

    private TextMeshProUGUI AddText(string name, float x, float y, float width, float height, float size, TextAlignmentOptions alignment)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
        go.transform.SetParent(root, false);
        RectTransform rect = (RectTransform)go.transform;
        rect.anchoredPosition = new Vector2(x, y);
        rect.sizeDelta = new Vector2(width, height);
        TextMeshProUGUI text = go.GetComponent<TextMeshProUGUI>();
        text.fontSize = size;
        text.alignment = alignment;
        text.textWrappingMode = TextWrappingModes.NoWrap;
        text.overflowMode = TextOverflowModes.Overflow;
        text.raycastTarget = false;
        return text;
    }

    // Procedural sprites keep this self-contained in both the VR and Flat builds.

    private static Sprite RoundedSprite()
    {
        if (roundedSprite != null) return roundedSprite;
        const int size = 64, radius = 24;
        roundedSprite = MakeSprite(size, size, (x, y) =>
        {
            float dx = Mathf.Max(0f, Mathf.Abs(x - (size - 1) * 0.5f) - (size * 0.5f - radius));
            float dy = Mathf.Max(0f, Mathf.Abs(y - (size - 1) * 0.5f) - (size * 0.5f - radius));
            return Mathf.Clamp01(radius - Mathf.Sqrt(dx * dx + dy * dy) + 0.5f);
        }, new Vector4(radius, radius, radius, radius));
        return roundedSprite;
    }

    private static Sprite StarSprite()
    {
        if (starSprite != null) return starSprite;
        const int size = 64;
        starSprite = MakeSprite(size, size, (x, y) =>
        {
            // Five-pointed star with softly rounded points.
            Vector2 p = new Vector2(x - (size - 1) * 0.5f, y - (size - 1) * 0.5f) / (size * 0.5f);
            float angle = Mathf.Atan2(p.y, p.x) + Mathf.PI * 0.5f;
            float wedge = Mathf.Repeat(angle, 2f * Mathf.PI / 5f) / (2f * Mathf.PI / 5f);
            // 1 at a point, 0 in the notch between two points.
            float tip = Mathf.Abs(wedge - 0.5f) * 2f;
            float radius = Mathf.Lerp(0.42f, 0.95f, tip * tip * (3f - 2f * tip));
            return Mathf.Clamp01((radius - p.magnitude) * size * 0.5f + 0.5f);
        }, Vector4.zero);
        return starSprite;
    }

    private static Sprite RingSprite()
    {
        if (ringSprite != null) return ringSprite;
        const int size = 128;
        ringSprite = MakeSprite(size, size, (x, y) =>
        {
            float r = Vector2.Distance(new Vector2(x, y), new Vector2(size - 1, size - 1) * 0.5f);
            // About 5 px thick at radius 54, anti-aliased on both sides.
            return Mathf.Clamp01(3f - Mathf.Abs(r - 54f) + 0.5f);
        }, Vector4.zero);
        return ringSprite;
    }

    private static Sprite GlowSprite()
    {
        if (glowSprite != null) return glowSprite;
        const int width = 64;
        // Solid across the rail, fading out to both sides.
        glowSprite = MakeSprite(width, 4, (x, y) =>
        {
            float t = Mathf.Abs(x - (width - 1) * 0.5f) / (width * 0.5f);
            return Mathf.SmoothStep(1f, 0f, Mathf.InverseLerp(0.65f, 1f, t));
        }, Vector4.zero);
        return glowSprite;
    }

    private static Sprite MakeSprite(int width, int height, System.Func<int, int, float> alpha, Vector4 border)
    {
        Texture2D texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
        texture.wrapMode = TextureWrapMode.Clamp;
        texture.filterMode = FilterMode.Bilinear;
        Color32[] pixels = new Color32[width * height];
        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                pixels[y * width + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(alpha(x, y) * 255f));
            }
        }
        texture.SetPixels32(pixels);
        texture.Apply(false, true);
        return Sprite.Create(texture, new Rect(0, 0, width, height), new Vector2(0.5f, 0.5f), 100f, 0,
            SpriteMeshType.FullRect, border);
    }
}
