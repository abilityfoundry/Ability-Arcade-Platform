using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Flat-screen replacement for the VR project's BaseButton/UIButton pair: it owns
/// the highlight/press scaling and the radial "hold" indicator, without the XR and
/// DOTween dependencies.
/// </summary>
[RequireComponent(typeof(RectTransform))]
public class CalibrationButton : MonoBehaviour
{
    [Header("References")]
    public Image background;
    public TextMeshProUGUI label;

    [Tooltip("Radial-fill image shown while the button charges up.")]
    public Image holdIndicator;

    [Tooltip("Optional extra element revealed after a long press, e.g. the release hint.")]
    public GameObject bonusElement;

    [Tooltip("VR HoldIndicator controller; plays the checkmark on ButtonChargeFinish.")]
    [SerializeField] private RuntimeAnimatorController holdFinishController;

    [Tooltip("Checkmark sprite swapped in by ButtonChargeFinish.")]
    [SerializeField] private Sprite checkmarkSprite;

    [Header("Feel")]
    public float highlightScale = CalibrationPalette.HighlightScale;
    public float pressedScale = CalibrationPalette.PressedScale;
    public float scaleDuration = CalibrationPalette.ScaleDuration;

    private Vector3 baseScale;
    private Coroutine scaleRoutine;
    private Color labelBaseColor = Color.white;
    private Sprite ringSprite;
    private Vector3 ringScale = Vector3.one;
    private bool holdFinishPlayed;

    private void Awake()
    {
        baseScale = transform.localScale;
        if (label != null)
        {
            labelBaseColor = label.color;
        }
        if (holdIndicator != null)
        {
            ringSprite = holdIndicator.sprite;
            ringScale = holdIndicator.transform.localScale;
            holdIndicator.raycastTarget = false;
            holdIndicator.maskable = false;
        }
        SetIndicatorVisible(false);
        if (bonusElement != null)
        {
            bonusElement.SetActive(false);
        }

        // BindingCalibrator owns the press. Keep the Button from eating Submit
        // (Space / Enter / gamepad South) without switching to DisabledColor —
        // a greyed-out prompt reads as "you cannot do this step".
        Button uiButton = GetComponent<Button>();
        if (uiButton != null)
        {
            uiButton.transition = Selectable.Transition.None;
            ColorBlock colors = uiButton.colors;
            colors.disabledColor = Color.white;
            uiButton.colors = colors;
            uiButton.navigation = new Navigation { mode = Navigation.Mode.None };
            uiButton.onClick = new Button.ButtonClickedEvent();
            uiButton.interactable = false;
        }
    }

    public void SetHighlighted(bool highlighted)
    {
        ScaleTo(highlighted ? highlightScale : 1f);
    }

    public void AnimateDown()
    {
        ScaleTo(pressedScale);
    }

    public void AnimateUp()
    {
        ScaleTo(1f);
    }

    public void SetIndicatorVisible(bool visible)
    {
        if (holdIndicator == null)
        {
            return;
        }
        holdIndicator.gameObject.SetActive(visible);
        if (visible)
        {
            RestoreRing();
            holdIndicator.fillAmount = 0f;
        }
    }

    /// <summary>Drives the radial indicator; <paramref name="progress"/> is 0..1.</summary>
    public void SetChargeProgress(float progress)
    {
        if (holdIndicator == null)
        {
            return;
        }
        RestoreRing();
        BringIndicatorToFront(100);
        if (!holdIndicator.gameObject.activeSelf)
        {
            holdIndicator.gameObject.SetActive(true);
        }
        holdIndicator.color = CalibrationPalette.IndicatorIdle;
        holdIndicator.fillAmount = Mathf.Clamp01(progress);
    }

    public void ShowSuccess()
    {
        // Confirm must always be allowed to replay the tick, even if a prior
        // charge path left holdFinishPlayed set.
        holdFinishPlayed = false;
        PlayHoldFinish();
    }

    public void PlayHoldFinish()
    {
        if (holdIndicator == null || holdFinishPlayed)
        {
            return;
        }
        holdFinishPlayed = true;
        BringIndicatorToFront(400);
        holdIndicator.gameObject.SetActive(true);
        holdIndicator.type = Image.Type.Simple;
        holdIndicator.fillAmount = 1f;
        holdIndicator.color = CalibrationPalette.IndicatorSuccess;
        if (checkmarkSprite != null)
        {
            holdIndicator.sprite = checkmarkSprite;
        }
        Animator animator = holdIndicator.GetComponent<Animator>();
        if (animator == null && holdFinishController != null)
        {
            animator = holdIndicator.gameObject.AddComponent<Animator>();
        }
        if (animator != null && holdFinishController != null)
        {
            animator.enabled = true;
            animator.runtimeAnimatorController = holdFinishController;
            animator.speed = 1f;
            animator.Play("ButtonChargeFinish", 0, 0f);
        }
    }

    public void ResetIndicator()
    {
        if (holdIndicator == null)
        {
            return;
        }
        RestoreRing();
        holdIndicator.color = CalibrationPalette.IndicatorIdle;
        holdIndicator.fillAmount = 0f;
        holdIndicator.gameObject.SetActive(false);
    }

    private void RestoreRing()
    {
        holdFinishPlayed = false;
        RestoreChargeRing(holdIndicator, ringSprite, ringScale);
    }

    /// <summary>
    /// Puts a hold ring back to radial-fill after <see cref="PlayHoldFinish"/> swapped
    /// in the checkmark (and possibly left ButtonChargeFinish enabled).
    /// </summary>
    public static void RestoreChargeRing(Image indicator, Sprite ringSprite, Vector3 ringScale)
    {
        if (indicator == null)
        {
            return;
        }
        Animator animator = indicator.GetComponent<Animator>();
        if (animator != null)
        {
            animator.enabled = false;
        }
        indicator.transform.localScale = ringScale;
        if (ringSprite != null)
        {
            indicator.sprite = ringSprite;
            indicator.type = Image.Type.Filled;
            indicator.fillMethod = Image.FillMethod.Radial360;
            indicator.fillClockwise = true;
            indicator.fillOrigin = 0;
        }
    }

    /// <summary>Marks the hold attempt as too short, mirroring the red label in the VR flow.</summary>
    public void FlagRetry()
    {
        if (label != null)
        {
            label.color = CalibrationPalette.TextError;
        }
        if (holdIndicator != null)
        {
            RestoreRing();
            holdIndicator.fillAmount = 0f;
        }
    }

    public void ClearRetryFlag()
    {
        if (label != null)
        {
            label.color = labelBaseColor;
        }
    }

    public void ShowBonusElement(bool visible)
    {
        if (bonusElement == null)
        {
            return;
        }
        bonusElement.SetActive(visible);
        if (visible)
        {
            OverlayInFront(bonusElement.transform, 350);
        }
    }

    /// <summary>
    /// Draws <paramref name="target"/> above sibling buttons. Nested canvases with
    /// the same sorting order still follow hierarchy, so a later Skip button can
    /// cover Another's checkmark unless the finishing button itself is last.
    /// </summary>
    public static void OverlayInFront(Component target, int sortingOrder)
    {
        if (target == null)
        {
            return;
        }
        target.transform.SetAsLastSibling();
        MaskableGraphic graphic = target.GetComponent<MaskableGraphic>();
        if (graphic != null)
        {
            graphic.maskable = false;
            graphic.raycastTarget = false;
        }
        Canvas overlay = target.GetComponent<Canvas>();
        if (overlay == null)
        {
            overlay = target.gameObject.AddComponent<Canvas>();
        }
        overlay.overrideSorting = true;
        overlay.sortingOrder = sortingOrder;
    }

    private void BringIndicatorToFront(int sortingOrder)
    {
        OverlayInFront(holdIndicator, sortingOrder);
        if (holdIndicator == null || !holdIndicator.transform.IsChildOf(transform))
        {
            return;
        }
        if (transform.parent != null && transform.parent.GetComponent<LayoutGroup>() == null)
        {
            transform.SetAsLastSibling();
        }
    }

    /// <summary>Plays the same checkmark on another ring, e.g. a menu panel.</summary>
    public void PlayHoldFinishOn(Image target)
    {
        if (target == null)
        {
            return;
        }
        Image previous = holdIndicator;
        bool previousPlayed = holdFinishPlayed;
        holdIndicator = target;
        holdFinishPlayed = false;
        PlayHoldFinish();
        holdIndicator = previous;
        holdFinishPlayed = previousPlayed;
    }

    private void ScaleTo(float multiplier)
    {
        if (scaleRoutine != null)
        {
            StopCoroutine(scaleRoutine);
        }
        if (!gameObject.activeInHierarchy || scaleDuration <= 0f)
        {
            transform.localScale = baseScale * multiplier;
            return;
        }
        scaleRoutine = StartCoroutine(ScaleRoutine(baseScale * multiplier));
    }

    private IEnumerator ScaleRoutine(Vector3 target)
    {
        Vector3 from = transform.localScale;
        float elapsed = 0f;
        while (elapsed < scaleDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            transform.localScale = Vector3.Lerp(from, target, elapsed / scaleDuration);
            yield return null;
        }
        transform.localScale = target;
        scaleRoutine = null;
    }
}
