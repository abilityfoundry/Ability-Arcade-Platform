using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using UnityEngine.EventSystems;
using DG.Tweening;
using Unity.XR.CoreUtils;
public class UIButton : MonoBehaviour
{
    public TextMeshProUGUI txt;
    public Image img;
    public string tag;
    public GameObject childrenPanel;
    public GameObject fatherPanel;
    public GameObject ButtonParent;
    public GameObject LastButton;
    public GameObject NextButton;
    public GameObject HoldIndicator;
    public GameObject CompleteIndicator;
    public Image progressCircle;
    public float scaleMultiplier = 1.2f; // 放大倍数
    public float transitionDuration = 0.1f; // 过渡时间
    public float moveDistance = 0.4f; // 按钮按下时移动的距离
    public float animationDuration = 0.2f; // 动画持续时间

    private Vector3 originalScale; // 原始大小
    public bool isCharging = false;
    private Vector2 initialPosition;
    private void Awake()
    {
        
      // if(DynamicInputManager.instance.currentSettingState==DynamicInputManager.SettingState.Finished)
        HoldIndicator = this.transform.Find("HoldIndicator").gameObject;
        if (HoldIndicator)
        {
            progressCircle = HoldIndicator.GetComponent<Image>();
        }
       
        ButtonParent = this.transform.parent.gameObject;
        originalScale = transform.localScale;
        initialPosition = GetComponent<RectTransform>().anchoredPosition;
    }

    private void Update()
    {
        if (isCharging)
        {
            if (DynamicInputManager.timePressed < DynamicInputManager.HoldTime)
                progressCircle.fillAmount = DynamicInputManager.timePressed / DynamicInputManager.HoldTime;
        }
        else {

            //提示已经充能完毕
        }
    }

    public void BrowseChildren() {
        //  Debug.Log("进入下一层"+gameObject.name);
      

        ButtonParent.GetComponent<UIContainer>().GoInvisible();
        ButtonParent.GetComponent<UIContainer>().GoUp();
        childrenPanel.SetActive(true);
        childrenPanel.GetComponent<UIContainer>().GoVisible();
        childrenPanel.GetComponent<UIContainer>().GoUp();
        if (GameManager.currentButton!=null) 
        GameManager.currentButton.GetComponent<UIButton>().ScaleDown();
        GameManager.currentButton = childrenPanel.transform.GetChild(0).gameObject;
        EventSystem.current.SetSelectedGameObject(GameManager.currentButton);
        GameManager.currentButton.GetComponent<UIButton>().ScaleUp();
        //  GameManager.currentButton.GetComponent<UAP_BaseElement>().SelectItem();
        if (GameManager.isTTSOn)
            GameManager.TTCControler.GetComponent<OvertoneManager>().ReadText();
    }

    public void ReturnBack() {
      
        ButtonParent.GetComponent<UIContainer>().GoDown();
        ButtonParent.GetComponent<UIContainer>().GoInvisible();
        fatherPanel.SetActive(true);
        fatherPanel.GetComponent<UIContainer>().GoDown();
        fatherPanel.GetComponent<UIContainer>().GoVisible();
        GameManager.currentButton.GetComponent<UIButton>().ScaleDown();
        GameManager.currentButton = fatherPanel.transform.GetChild(0).gameObject;
        EventSystem.current.SetSelectedGameObject(GameManager.currentButton);
        GameManager.currentButton.GetComponent<UIButton>().ScaleUp();
        //  GameManager.currentButton.GetComponent<UAP_BaseElement>().SelectItem();
        if (GameManager.isTTSOn)
            GameManager.TTCControler.GetComponent<OvertoneManager>().ReadText();

    }

    public void ScaleUp()
    {
        if (DynamicInputManager.instance.currentSettingState == DynamicInputManager.SettingState.Finished)
        {
//            Debug.Log(this.gameObject.name + "放大");
            // 当按钮被选中时放大
          //  transform.DOKill(); // 停止所有DOTween动画
            transform.DOScale(originalScale * scaleMultiplier, transitionDuration); // 开始放大动画
        }
    }

    public void ScaleDown()
    {
        if (DynamicInputManager.instance.currentSettingState == DynamicInputManager.SettingState.Finished)
        {
            Debug.Log(this.gameObject.name + "缩小");
            // 当按钮不再被选中时缩小
            //transform.DOKill(); // 停止所有DOTween动画
            transform.DOScale(originalScale, transitionDuration); // 开始缩小动画
        }
    }

    public void BeginCharge()
    {

        if (DynamicInputManager.instance.currentSettingState == DynamicInputManager.SettingState.Finished)
        {
            Debug.Log("开始震动");
            progressCircle.fillAmount = DynamicInputManager.timePressed / DynamicInputManager.HoldTime;
            // this.GetComponent<RectTransform>().DOShakeScale(DynamicInputManager.HoldTime - DynamicInputManager.timePressed, 0.1f, 10, 90, true); // 开始抖动
        }
        else if (DynamicInputManager.instance.currentSettingState == DynamicInputManager.SettingState.SettingHoldingTime) {
            progressCircle.fillAmount = DynamicInputManager.timePressed / 0.5f;
        }
    }

    public void CancelCharge() {
        if (DynamicInputManager.instance.currentSettingState == DynamicInputManager.SettingState.Finished)
        {
            Debug.Log("停止震动");
            progressCircle.fillAmount = 0;
            // completeIndicator.SetActive(false);
            //this.GetComponent<RectTransform>().DOKill(); // 停止抖动
            //this.GetComponent<RectTransform>().localScale = Vector3.one; // 重置按钮缩放
        }

    }

    public void Recenter() {
        XROrigin xROrigin = GameObject.Find("XR Origin").GetComponent<XROrigin>();
        xROrigin.MoveCameraToWorldLocation(GameManager.playerOriginTransform.position);
        xROrigin.MatchOriginUpCameraForward(GameManager.playerOriginTransform.up, GameManager.playerOriginTransform.forward);
        Debug.Log("chongxinjiaozhun");
       
    }
    public void AnimateButtonDown()
    {
        GetComponent<RectTransform>().anchoredPosition = new Vector2(initialPosition.x, initialPosition.y - moveDistance);
    }

    // 按钮释放时调用此方法
    public void AnimateButtonUp()
    {
        GetComponent<RectTransform>().anchoredPosition = initialPosition;
    }

}
