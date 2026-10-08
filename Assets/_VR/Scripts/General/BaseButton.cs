using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class BaseButton : MonoBehaviour
{
    // UI elements
    public TextMeshProUGUI txt;
    public Image img, bgImage;

    public new string tag;
    public GameObject childrenPanel;
    public GameObject fatherPanel;
    public GameObject ButtonParent;
    public GameObject LastButton;
    public GameObject NextButton;
    public GameObject HoldIndicator;
    public GameObject BonusElement;
    protected Image progressCircle;
    private Sprite chargeRingSprite;
    private Vector3 chargeRingScale;
    private Color chargeRingColor;
    private bool chargeRingCaptured;
    protected bool isTweening = false;

    public float scaleMultiplier = 1.08f;
    public float transitionDuration = 0.1f;
    public float moveDistance = 0.4f;
    public float animationDuration = 0.2f;
    public bool isCharging = false;
    public bool isSelectable = true;
    protected Vector2 initialPosition;

    private LayoutGroup parentLayoutGroup;
    protected Vector3 originalScale;
    public float scaleFactor = 0.9f; // Scale factor for button down animation

    /// <summary>
    /// Subclasses that need their own Awake must override this and call
    /// <c>base.Awake()</c>. A private Awake in a subclass hides this one and
    /// leaves progressCircle, originalScale and initialPosition unset.
    /// </summary>
    protected virtual void Awake()
    {
        // Find and assign HoldIndicator and progressCircle if they exist
        if (this.transform.Find("HoldIndicator"))
        {
            HoldIndicator = this.transform.Find("HoldIndicator").gameObject;
        }

        if (HoldIndicator)
        {
            progressCircle = HoldIndicator.GetComponent<Image>();
        }
        CaptureChargeRing();

        // Assign parent and initial positions
        if (ButtonParent == null && transform.parent != null)
        {
            ButtonParent = this.transform.parent.gameObject;
        }

        originalScale = transform.localScale;

        // Buttons that live in world space have no RectTransform.
        var rect = GetComponent<RectTransform>();
        if (rect != null)
        {
            initialPosition = rect.anchoredPosition;
        }

        parentLayoutGroup = GetComponentInParent<LayoutGroup>();
    }

    private void MoveButton(Vector3 targetLocalPosition)
    {
        RectTransform rectTransform = GetComponent<RectTransform>();

        if (parentLayoutGroup != null)
        {
            parentLayoutGroup.enabled = false; // Disable layout group to allow custom positioning
        }

        rectTransform.localPosition = targetLocalPosition;

        if (parentLayoutGroup != null)
        {
            parentLayoutGroup.enabled = true; // Re-enable layout group after moving
        }
    }

    public void AnimateButtonUp()
    {
        Debug.Log("Button up animation");


        if (parentLayoutGroup != null)
        {
            transform.localScale = originalScale;
        }
        else
        {
            transform.localScale = originalScale;
        }
    }

    public void AnimateButtonDown()
    {

        if (parentLayoutGroup != null)
        {
            transform.localScale = originalScale * scaleFactor;
        }
        else
        {
            transform.localScale = originalScale * scaleFactor;
        }
    }

    public void BeginCharge()
    {
        SetChargeProgress(InputProfile.EffectiveHoldTime > 0f
            ? InputProfile.timePressed / InputProfile.EffectiveHoldTime
            : 0f);
    }

    public void CancelCharge()
    {
        isCharging = false;
        SetChargeProgress(0f, hideWhenEmpty: true);
    }

    /// <summary>
    /// Drives the radial HoldIndicator. The animator is disabled while filling so
    /// it cannot reset the bar every frame.
    /// </summary>
    public void SetChargeProgress(float progress, bool hideWhenEmpty = false)
    {
        ResolveHoldIndicator();
        if (HoldIndicator == null || progressCircle == null)
        {
            return;
        }

        float clamped = Mathf.Clamp01(progress);
        if (clamped <= 0f && hideWhenEmpty)
        {
            RestoreChargeRing();
            progressCircle.fillAmount = 0f;
            HoldIndicator.SetActive(false);
            isCharging = false;
            return;
        }

        HoldIndicator.SetActive(true);
        RestoreChargeRing();
        progressCircle.fillAmount = clamped;
        isCharging = clamped > 0f && clamped < 1f;
    }

    public void PlayHoldFinish()
    {
        ResolveHoldIndicator();
        if (HoldIndicator == null)
        {
            return;
        }
        HoldIndicator.SetActive(true);
        if (progressCircle != null)
        {
            progressCircle.fillAmount = 1f;
        }
        var animator = HoldIndicator.GetComponent<Animator>();
        if (animator != null)
        {
            animator.enabled = true;
            animator.speed = 1f;
            // Main menu HoldIndicator 2 uses ButtonSelected (with AnimationFinish);
            // calibration / Flat HoldIndicator 1 uses ButtonChargeFinish.
            if (!TryPlayHoldFinishState(animator, "ButtonChargeFinish") &&
                !TryPlayHoldFinishState(animator, "ButtonSelected") &&
                !TryPlayHoldFinishState(animator, "ButtonCheck"))
            {
                animator.Play(0, 0, 0f);
            }
        }
        isCharging = false;
    }

    private static bool TryPlayHoldFinishState(Animator animator, string stateName)
    {
        int hash = Animator.StringToHash(stateName);
        if (!animator.HasState(0, hash))
        {
            return false;
        }
        animator.Play(hash, 0, 0f);
        return true;
    }

    private void ResolveHoldIndicator()
    {
        if (HoldIndicator == null)
        {
            var found = transform.Find("HoldIndicator");
            if (found != null)
            {
                HoldIndicator = found.gameObject;
            }
        }
        if (progressCircle == null && HoldIndicator != null)
        {
            progressCircle = HoldIndicator.GetComponent<Image>()
                ?? HoldIndicator.GetComponentInChildren<Image>(true);
        }
        CaptureChargeRing();
    }

    private void CaptureChargeRing()
    {
        if (chargeRingCaptured || progressCircle == null)
        {
            return;
        }
        chargeRingSprite = progressCircle.sprite;
        chargeRingScale = progressCircle.transform.localScale;
        chargeRingColor = progressCircle.color;
        chargeRingCaptured = true;
    }

    private void RestoreChargeRing()
    {
        var animator = HoldIndicator.GetComponent<Animator>();
        if (animator != null)
        {
            animator.enabled = false;
        }
        if (chargeRingCaptured)
        {
            progressCircle.sprite = chargeRingSprite;
            progressCircle.transform.localScale = chargeRingScale;
            progressCircle.color = chargeRingColor;
        }
        progressCircle.type = Image.Type.Filled;
        progressCircle.fillMethod = Image.FillMethod.Radial360;
    }

    public Transform GetFirstActiveChild(GameObject parent)
    {

        foreach (Transform child in parent.transform)
        {
            if (child.gameObject.activeSelf)
            {
                if (child.GetComponent<BaseButton>() != null)
                {
                    return child;
                }

                Transform result = GetFirstActiveChild(child.gameObject);
                if (result != null)
                {
                    return result;
                }
            }
        }
        return null;
    }

    public virtual void Highlighted()
    {
        Debug.Log($"Highlighted called on {name} by {new System.Diagnostics.StackTrace(1, true)}");

    }

    public virtual void DeHighlighted()
    {
        Debug.Log($"Dehighlighted called on {name} by {new System.Diagnostics.StackTrace(1, true)}");

    }

    public virtual void GoNext()
    {
        if (isTweening || NextButton == null)
        {
            return;
        }

        var next = NextButton.GetComponent<BaseButton>();
        if (next == null)
        {
            return;
        }

        if (next.isSelectable)
        {
            DeHighlighted();
            GameManager.currentButton = NextButton;
            EventSystem.current.SetSelectedGameObject(NextButton);
            next.Highlighted();
        }
        else
        {
            DeHighlighted();
            next.GoNext();
        }
    }

    public virtual void GoLast()
    {
        if (isTweening || LastButton == null)
        {
            return;
        }

        var last = LastButton.GetComponent<BaseButton>();
        if (last == null)
        {
            return;
        }

        if (last.isSelectable)
        {
            DeHighlighted();
            GameManager.currentButton = LastButton;
            EventSystem.current.SetSelectedGameObject(LastButton);
            last.Highlighted();
        }
        else
        {
            DeHighlighted();
            last.GoLast();
        }
    }
    
    public virtual void GoConfirm()
{
    
    var uiBtn = GetComponent<UnityEngine.UI.Button>();
    uiBtn?.onClick.Invoke();
}
}
