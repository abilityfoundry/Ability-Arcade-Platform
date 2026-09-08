using UnityEngine;

/// <summary>
/// Colours and layout metrics lifted from the VR project's Calibration scene.
/// The VR canvas is world space and measures 20x12 units; every value below is
/// that number multiplied by <see cref="PixelsPerUnit"/> so the flat-screen
/// layout keeps the original proportions.
/// </summary>
public static class CalibrationPalette
{
    /// <summary>World-space canvas units to reference-resolution pixels.</summary>
    public const float PixelsPerUnit = 96f;

    // Colours, taken verbatim from the VR scene.
    public static readonly Color PanelBackground = new Color(0.09019608f, 0.09019608f, 0.09019608f, 1f);
    public static readonly Color ButtonFill = new Color(0.34117648f, 0.29803923f, 0.8352942f, 1f);
    public static readonly Color ProgressFill = new Color(0f, 0.75294125f, 0.4784314f, 1f);
    public static readonly Color IndicatorIdle = new Color(0.2784314f, 0.8313726f, 0.40784317f, 1f);
    public static readonly Color IndicatorSuccess = new Color(0.27058825f, 0.8313726f, 0.39607847f, 1f);
    public static readonly Color TextPrimary = Color.white;
    public static readonly Color TextHint = new Color(1f, 0.73666245f, 0.2216981f, 1f);
    public static readonly Color TextError = Color.red;

    // Layout, in reference-resolution pixels.
    public static readonly Vector2 StepPanelSize = new Vector2(20f, 10f) * PixelsPerUnit;
    public static readonly Vector2 ButtonSize = new Vector2(5f, 2.5f) * PixelsPerUnit;
    public static readonly Vector2 ButtonLabelSize = new Vector2(4f, 2.5f) * PixelsPerUnit;
    public static readonly Vector2 IndicatorSize = new Vector2(1.5f, 1.5f) * PixelsPerUnit;
    public static readonly Vector2 BodyTextSize = new Vector2(13f, 5f) * PixelsPerUnit;
    public static readonly Vector2 LineTextSize = new Vector2(13f, 2f) * PixelsPerUnit;

    public static readonly Vector2 ButtonSlotCentre = new Vector2(0f, -3.5f) * PixelsPerUnit;
    public static readonly Vector2 ButtonSlotRight = new Vector2(6f, -3.5f) * PixelsPerUnit;
    public static readonly Vector2 ButtonSlotLeft = new Vector2(-6f, -3.5f) * PixelsPerUnit;

    /// <summary>Body copy size: 0.8 canvas units in the VR scene.</summary>
    public const float FontSizeBody = 0.8f * PixelsPerUnit;

    // Button feel, from BaseButton/UIButton in the VR project.
    public const float HighlightScale = 1.08f;
    public const float PressedScale = 0.9f;
    public const float ScaleDuration = 0.1f;

    // Main menu. The VR panels are #1A164D, which sits only 1.10:1 against this
    // project's near-black background and would be all but invisible; these are the
    // nearest indigos that clear 3:1 against the background and 4.5:1 under white
    // text. Focus is carried by the size change, not by the colour step, which is
    // too small to stand on its own.
    public static readonly Color MenuPanelFill = new Color(0.35686275f, 0.3137255f, 0.87843138f, 1f);
    public static readonly Color MenuPanelFocused = new Color(0.43137255f, 0.39215687f, 0.9098039f, 1f);
    public static readonly Color MenuEntryFill = new Color(0.078431375f, 0.07058824f, 0.18039216f, 1f);

    /// <summary>
    /// Panel sizes, in reference-resolution pixels. The VR <c>MainMenuButton</c> is
    /// 3×4 compact, 10×5 preview, 12×6 expanded, laid out in a HorizontalLayoutGroup
    /// with spacing 1; those world units times <see cref="PixelsPerUnit"/> land on a
    /// 1920×1080 overlay. Expanded is a bit wider (16 rather than 12) so the six
    /// game cards still fit in one row — the VR original paginated them three at a
    /// time, which this menu does not.
    ///
    /// Three compact panels plus two gaps: 3×288 + 2×96 = 1056. Focused plus two
    /// siblings: 960 + 2×288 + 2×96 = 1728, which still fits the 1920 canvas.
    /// </summary>
    public static readonly Vector2 MenuPanelCompact = new Vector2(3f, 4f) * PixelsPerUnit;
    public static readonly Vector2 MenuPanelPreview = new Vector2(10f, 5f) * PixelsPerUnit;
    public static readonly Vector2 MenuPanelExpanded = new Vector2(16f, 6f) * PixelsPerUnit;

    public const float MenuEntryHeight = 3.3333f * PixelsPerUnit;
    public const float MenuPanelSpacing = 1f * PixelsPerUnit;

    /// <summary>Corner rounding for Button.png: its 134px border divided by this.</summary>
    public const float MenuCornerMultiplier = 3.5f;

    // Timings taken from MainMenuButton in the VR project.
    public const float MenuTweenDuration = 0.3f;
    public const float MenuFadeDuration = 0.1f;

    /// <summary>Compact panel title size: 0.6 canvas units, from the VR prefab.</summary>
    public const float FontSizeMenuTitle = 0.6f * PixelsPerUnit;

    /// <summary>Row label size: 0.45 canvas units.</summary>
    public const float FontSizeMenuEntry = 0.45f * PixelsPerUnit;
}
