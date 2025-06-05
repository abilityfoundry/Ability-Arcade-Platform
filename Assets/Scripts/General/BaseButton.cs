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

    private void Awake()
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

        // Assign parent and initial positions
        if (ButtonParent == null)
        {
            ButtonParent = this.transform.parent.gameObject;
        }

        originalScale = transform.localScale;
        initialPosition = GetComponent<RectTransform>().anchoredPosition;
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

    private void Update()
    {
        if (isCharging && progressCircle)
        {

            if (DynamicInputManager.timePressed < DynamicInputManager.HoldTime)
                progressCircle.fillAmount = DynamicInputManager.timePressed / DynamicInputManager.HoldTime;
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
        if (progressCircle)
        {
            if (DynamicInputManager.instance.currentSettingState == DynamicInputManager.SettingState.Finished)
            {
                progressCircle.fillAmount = DynamicInputManager.timePressed / DynamicInputManager.HoldTime;
            }
            else if (DynamicInputManager.instance.currentSettingState == DynamicInputManager.SettingState.SettingHoldingTime)
            {
                progressCircle.fillAmount = DynamicInputManager.timePressed / 0.5f;
            }
        }

    }

    public void CancelCharge()
    {
        if (progressCircle)
        {
            if (DynamicInputManager.instance.currentSettingState == DynamicInputManager.SettingState.Finished)
            {
                progressCircle.fillAmount = 0;
            }
        }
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
        if (isTweening) return;
        if (NextButton.GetComponent<BaseButton>().isSelectable)
        {
            DeHighlighted();
            GameManager.currentButton = NextButton;
            EventSystem.current.SetSelectedGameObject(NextButton);
            NextButton.GetComponent<BaseButton>().Highlighted();
        }
        else
        {
            DeHighlighted();
            NextButton.GetComponent<BaseButton>().GoNext();
        }
    }

    public virtual void GoLast()
    {
        if (isTweening) return;
        if (LastButton.GetComponent<BaseButton>().isSelectable)
        {
            DeHighlighted();
            GameManager.currentButton = LastButton;
            EventSystem.current.SetSelectedGameObject(LastButton);
            LastButton.GetComponent<BaseButton>().Highlighted();
        }
        else
        {
            DeHighlighted();
            LastButton.GetComponent<BaseButton>().GoLast();
        }
    }
    
    public virtual void GoConfirm()
{
    
    var uiBtn = GetComponent<UnityEngine.UI.Button>();
    uiBtn?.onClick.Invoke();
}
}
