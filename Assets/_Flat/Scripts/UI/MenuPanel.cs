using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// One of the three big rounded panels on the main menu, and the flat-screen port of
/// the VR project's <c>MainMenuButton</c>. It grows when focused and grows again to
/// reveal its contents when confirmed:
///
/// <list type="bullet">
/// <item><description><b>Compact</b> - resting size, just the title.</description></item>
/// <item><description><b>Preview</b> - focused, noticeably larger.</description></item>
/// <item><description><b>Expanded</b> - opened, full size with its rows faded in.</description></item>
/// <item><description><b>Hidden</b> - collapsed to nothing while a sibling is open.</description></item>
/// </list>
///
/// Sizing goes through <see cref="LayoutElement"/> under the parent's layout group,
/// exactly as the VR version does, so the siblings slide out of the way for free.
/// The VR version tweens with DOTween, which this project does not have; the
/// coroutine below is the same animation without the dependency.
/// </summary>
[RequireComponent(typeof(RectTransform))]
public class MenuPanel : MonoBehaviour, IMenuFocusable
{
    public enum State { Compact, Preview, Expanded, Hidden }

    [Header("References")]
    [Tooltip("Drives the panel's size inside the parent layout group.")]
    public LayoutElement layout;

    [Tooltip("Panel background, recoloured on focus.")]
    public Image fill;

    [Tooltip("Holds the resting title.")]
    public CanvasGroup compactGroup;

    [Tooltip("Holds the rows revealed once the panel is open.")]
    public GameObject expandedRoot;

    public CanvasGroup expandedGroup;

    [Tooltip("Radial fill showing confirm-hold progress.")]
    public Image holdIndicator;

    [Tooltip("Unity String Table key for the panel title.")]
    public string copyKey = "";

    [Tooltip("Compact-state title.")]
    public TextMeshProUGUI compactTitle;

    [Tooltip("Expanded-state title, if it is a separate label.")]
    public TextMeshProUGUI expandedTitle;

    [Header("Contents")]
    [Tooltip("Rows revealed when open, in move-next order. The last one should close " +
             "the panel, so a setup with no 'previous' can still get out.")]
    public List<MenuEntry> entries = new List<MenuEntry>();

    [Header("Sizes")]
    public Vector2 compactSize = CalibrationPalette.MenuPanelCompact;
    public Vector2 previewSize = CalibrationPalette.MenuPanelPreview;
    public Vector2 expandedSize = CalibrationPalette.MenuPanelExpanded;

    [Header("Timing")]
    public float tweenDuration = CalibrationPalette.MenuTweenDuration;
    public float fadeDuration = CalibrationPalette.MenuFadeDuration;

    public State CurrentState { get; private set; } = State.Compact;

    /// <summary>A panel with no rows acts on confirm instead of opening.</summary>
    public bool HasEntries => entries != null && entries.Count > 0;

    private RectTransform layoutParent;
    private Coroutine transition;
    private Sprite ringSprite;
    private Vector3 ringScale = Vector3.one;

    private void Awake()
    {
        layoutParent = transform.parent as RectTransform;
        if (holdIndicator != null)
        {
            ringSprite = holdIndicator.sprite;
            ringScale = holdIndicator.transform.localScale;
        }
        ApplyImmediate(compactSize, 1f, 0f, false, CalibrationPalette.MenuPanelFill);
        ClearCharge();
        ApplyCopy();
    }

    private void OnEnable()
    {
        XogoLocale.Changed += OnLocaleChanged;
        ApplyCopy();
    }

    private void OnDisable()
    {
        XogoLocale.Changed -= OnLocaleChanged;
    }

    private void OnLocaleChanged()
    {
        ApplyCopy();
    }

    public void ApplyCopy()
    {
        if (string.IsNullOrEmpty(copyKey))
        {
            return;
        }
        string text = XogoCopy.Get(copyKey);
        if (compactTitle != null)
        {
            compactTitle.text = text;
        }
        if (expandedTitle != null)
        {
            expandedTitle.text = text;
        }
    }

    #region Focus

    public void SetFocused(bool focused)
    {
        if (CurrentState == State.Expanded || CurrentState == State.Hidden)
        {
            return;
        }
        if (focused)
        {
            GoTo(State.Preview, previewSize, 1f, 0f, false, CalibrationPalette.MenuPanelFocused);
        }
        else
        {
            ClearCharge();
            GoTo(State.Compact, compactSize, 1f, 0f, false, CalibrationPalette.MenuPanelFill);
        }
    }

    public void SetCharge(float progress)
    {
        if (holdIndicator == null)
        {
            return;
        }
        CalibrationButton.RestoreChargeRing(holdIndicator, ringSprite, ringScale);
        OverlayCharge(holdIndicator);
        if (!holdIndicator.gameObject.activeSelf)
        {
            holdIndicator.gameObject.SetActive(true);
        }
        holdIndicator.color = CalibrationPalette.IndicatorIdle;
        holdIndicator.fillAmount = Mathf.Clamp01(progress);
    }

    public void ShowSuccess()
    {
        OverlayCharge(holdIndicator);
        CalibrationButton style = ChargeStyle();
        if (style != null)
        {
            style.PlayHoldFinishOn(holdIndicator);
            return;
        }
        SetCharge(1f);
    }

    private static void OverlayCharge(Image indicator)
    {
        if (indicator == null)
        {
            return;
        }
        indicator.maskable = false;
        indicator.transform.SetAsLastSibling();
        Canvas overlay = indicator.GetComponent<Canvas>();
        if (overlay == null)
        {
            overlay = indicator.gameObject.AddComponent<Canvas>();
        }
        overlay.overrideSorting = true;
        overlay.sortingOrder = 100;
    }

    private CalibrationButton ChargeStyle()
    {
        if (entries == null)
        {
            return null;
        }
        for (int i = 0; i < entries.Count; i++)
        {
            if (entries[i] != null && entries[i].button != null)
            {
                return entries[i].button;
            }
        }
        return null;
    }

    public void ClearCharge()
    {
        if (holdIndicator == null)
        {
            return;
        }
        CalibrationButton.RestoreChargeRing(holdIndicator, ringSprite, ringScale);
        holdIndicator.fillAmount = 0f;
        holdIndicator.gameObject.SetActive(false);
    }

    #endregion

    #region State changes

    /// <summary>Opens the panel and fades its rows in.</summary>
    public void Expand()
    {
        ClearCharge();
        GoTo(State.Expanded, expandedSize, 0f, 1f, true, CalibrationPalette.MenuPanelFocused);
    }

    /// <summary>Closes the panel back to the focused size.</summary>
    public void Collapse()
    {
        ClearCharge();
        GoTo(State.Preview, previewSize, 1f, 0f, false, CalibrationPalette.MenuPanelFocused);
    }

    /// <summary>Shrinks the panel away while another one is open.</summary>
    public void Hide()
    {
        ClearCharge();
        GoTo(State.Hidden, Vector2.zero, 0f, 0f, false, CalibrationPalette.MenuPanelFill);
    }

    /// <summary>Brings a hidden panel back to its resting size.</summary>
    public void Restore()
    {
        GoTo(State.Compact, compactSize, 1f, 0f, false, CalibrationPalette.MenuPanelFill);
    }

    private void GoTo(State state, Vector2 size, float compactAlpha, float expandedAlpha,
                      bool expandedActive, Color fillColor)
    {
        CurrentState = state;

        if (transition != null)
        {
            StopCoroutine(transition);
            transition = null;
        }

        if (!gameObject.activeInHierarchy || tweenDuration <= 0f)
        {
            ApplyImmediate(size, compactAlpha, expandedAlpha, expandedActive, fillColor);
            return;
        }

        transition = StartCoroutine(
            Transition(size, compactAlpha, expandedAlpha, expandedActive, fillColor));
    }

    private IEnumerator Transition(Vector2 size, float compactAlpha, float expandedAlpha,
                                   bool expandedActive, Color fillColor)
    {
        // Reveal before fading in, hide only after fading out, so the rows are never
        // drawn at full alpha inside a panel that has not grown yet.
        if (expandedActive && expandedRoot != null && !expandedRoot.activeSelf)
        {
            if (expandedGroup != null)
            {
                expandedGroup.alpha = 0f;
            }
            expandedRoot.SetActive(true);
        }

        Vector2 fromSize = layout != null
            ? new Vector2(layout.preferredWidth, layout.preferredHeight)
            : size;
        float fromCompact = compactGroup != null ? compactGroup.alpha : compactAlpha;
        float fromExpanded = expandedGroup != null ? expandedGroup.alpha : expandedAlpha;
        Color fromFill = fill != null ? fill.color : fillColor;

        float elapsed = 0f;
        while (elapsed < tweenDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / tweenDuration);
            // Ease out, matching DOTween's default on the VR panels.
            float eased = 1f - (1f - t) * (1f - t);

            SetSize(Vector2.Lerp(fromSize, size, eased));

            float fadeT = fadeDuration > 0f ? Mathf.Clamp01(elapsed / fadeDuration) : 1f;
            SetAlphas(Mathf.Lerp(fromCompact, compactAlpha, fadeT),
                      Mathf.Lerp(fromExpanded, expandedAlpha, fadeT));

            if (fill != null)
            {
                fill.color = Color.Lerp(fromFill, fillColor, eased);
            }

            RebuildLayout();
            yield return null;
        }

        ApplyImmediate(size, compactAlpha, expandedAlpha, expandedActive, fillColor);
        transition = null;
    }

    private void ApplyImmediate(Vector2 size, float compactAlpha, float expandedAlpha,
                                bool expandedActive, Color fillColor)
    {
        SetSize(size);
        SetAlphas(compactAlpha, expandedAlpha);
        if (fill != null)
        {
            fill.color = fillColor;
        }
        if (expandedRoot != null && expandedRoot.activeSelf != expandedActive)
        {
            expandedRoot.SetActive(expandedActive);
        }
        RebuildLayout();
    }

    private void SetSize(Vector2 size)
    {
        if (layout == null)
        {
            return;
        }
        layout.preferredWidth = size.x;
        layout.preferredHeight = size.y;
    }

    private void SetAlphas(float compactAlpha, float expandedAlpha)
    {
        if (compactGroup != null)
        {
            compactGroup.alpha = compactAlpha;
        }
        if (expandedGroup != null)
        {
            expandedGroup.alpha = expandedAlpha;
        }
    }

    private void RebuildLayout()
    {
        if (layoutParent != null)
        {
            LayoutRebuilder.ForceRebuildLayoutImmediate(layoutParent);
        }
    }

    #endregion
}
