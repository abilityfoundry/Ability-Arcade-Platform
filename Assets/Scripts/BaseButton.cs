using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class BaseButton : MonoBehaviour
{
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
    public Image progressCircle;
    protected float scaleMultiplier = 1.08f; // 放大倍数
    public float transitionDuration = 0.1f; // 过渡时间
    public float moveDistance = 0.4f; // 按钮按下时移动的距离
    public float animationDuration = 0.2f; // 动画持续时间
    public bool isCharging = false;
    public bool isSelectable = true;
    protected Vector2 initialPosition;

    private LayoutGroup parentLayoutGroup;

    protected Vector3 originalScale;
    public float scaleFactor = 0.9f; // 缩小比例


    private void Awake()
    {
        if (this.transform.Find("HoldIndicator"))
        {
            HoldIndicator = this.transform.Find("HoldIndicator").gameObject;
        }

        if (HoldIndicator)
        {
            progressCircle = HoldIndicator.GetComponent<Image>();
        }

        ButtonParent = this.transform.parent.gameObject;
        originalScale = transform.localScale;
        initialPosition = GetComponent<RectTransform>().anchoredPosition;
        parentLayoutGroup = GetComponentInParent<LayoutGroup>();
    }
    private void MoveButton(Vector3 targetLocalPosition)
    {
        RectTransform rectTransform = GetComponent<RectTransform>();

        if (parentLayoutGroup != null)
        {
            parentLayoutGroup.enabled = false;
        }

        rectTransform.localPosition = targetLocalPosition;

        if (parentLayoutGroup != null)
        {
            parentLayoutGroup.enabled = true;
        }
    }
    private void Update()
    {
        if (isCharging)
        {
            if (DynamicInputManager.timePressed < DynamicInputManager.HoldTime)
                progressCircle.fillAmount = DynamicInputManager.timePressed / DynamicInputManager.HoldTime;
        }
        else
        {

            //提示已经充能完毕
        }
    }

    public void AnimateButtonUp()
    {
        Debug.Log("按钮返回");
        if (parentLayoutGroup != null)
        {
            transform.localScale = originalScale;
        }
        else
            // MoveButton(initialPosition);
            transform.localScale = originalScale;
    }

    public void AnimateButtonDown()
    {
        Debug.Log("按钮按下");
        if (parentLayoutGroup != null)
        {
            transform.localScale = originalScale * scaleFactor;
        }
        else {
            // Vector2 targetPosition = new Vector2(initialPosition.x, initialPosition.y - moveDistance);
            // MoveButton(targetPosition);
            transform.localScale = originalScale * scaleFactor;
        }
       
    }

    public void BeginCharge()
    {

        if (DynamicInputManager.instance.currentSettingState == DynamicInputManager.SettingState.Finished)
        {
            // Debug.Log("开始震动");
            progressCircle.fillAmount = DynamicInputManager.timePressed / DynamicInputManager.HoldTime;
            // this.GetComponent<RectTransform>().DOShakeScale(DynamicInputManager.HoldTime - DynamicInputManager.timePressed, 0.1f, 10, 90, true); // 开始抖动
        }
        else if (DynamicInputManager.instance.currentSettingState == DynamicInputManager.SettingState.SettingHoldingTime)
        {
            progressCircle.fillAmount = DynamicInputManager.timePressed / 0.5f;
        }
    }

    public void CancelCharge()
    {
        if (DynamicInputManager.instance.currentSettingState == DynamicInputManager.SettingState.Finished)
        {
            Debug.Log("停止震动");
            progressCircle.fillAmount = 0;
            // completeIndicator.SetActive(false);
            //this.GetComponent<RectTransform>().DOKill(); // 停止抖动
            //this.GetComponent<RectTransform>().localScale = Vector3.one; // 重置按钮缩放
        }

    }
    public Transform GetFirstActiveChild(GameObject parent)
    {
        foreach (Transform child in parent.transform)
        {
            if (child.gameObject.activeSelf)
            {
                // 检查当前子物体是否拥有BaseButton组件
                if (child.GetComponent<BaseButton>() != null)
                {
                    return child;
                }
                // 递归检查子物体的子物体
                Transform result = GetFirstActiveChild(child.gameObject);
                if (result != null)
                {
                    return result;
                }
            }
        }
        return null;
    }
    public virtual void  Highlighted() {

    }
    public virtual void DeHighlighted()
    {

    }
    public virtual void GoNext()
    {
        if (NextButton.GetComponent<BaseButton>().isSelectable)
        {
            DeHighlighted();
            GameManager.currentButton = NextButton;
            EventSystem.current.SetSelectedGameObject(NextButton);
            NextButton.GetComponent<BaseButton>().Highlighted();
        }
        else {
            DeHighlighted();
            NextButton.GetComponent<BaseButton>().GoNext();
        }
       
    }
    public virtual void GoLast()
    {
        if (LastButton.GetComponent<BaseButton>().isSelectable)
        {
            DeHighlighted();
            GameManager.currentButton = LastButton;
            EventSystem.current.SetSelectedGameObject(LastButton);
            LastButton.GetComponent<BaseButton>().Highlighted();

        }
        else {
            DeHighlighted();
            LastButton.GetComponent<BaseButton>().GoLast();

        }
    }

}
