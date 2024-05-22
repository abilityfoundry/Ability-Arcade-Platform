using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using UnityEngine.EventSystems;
using DG.Tweening;
using Unity.XR.CoreUtils;
public class UIButton : BaseButton
{
    public Animator GameIcon;
    public XROrigin xROrigin;
   

   

    //   private Color defaultTextColor;
    //  private Color defaultImageColor;
    //  public Color highContrastTextColor = Color.black; // 示例颜色
    //  public Color highContrastImageColor = Color.white; // 示例颜色
    private void Awake()
    {
        if(this.transform.Find("HoldIndicator"))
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
    }
    private void Start()
    {

        UpdateUIColor(GameManager.instance.isColorEnhencedMode);


        GameManager.instance.OnContrastChanged += HandleContrastChange;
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

    public override void Highlighted()
    {
        ScaleUp();

    }
    public override void DeHighlighted()
    {
        ScaleDown();

    }



    private void UpdateUIColor(bool isColorEnhenced)
    {
        if (isColorEnhenced)
        {
            // 应用高对比度颜色
            //      img.color = highContrastImageColor;
            //   txt.color = highContrastTextColor;
        }
        else
        {
            // 恢复默认颜色
            //   img.color = defaultImageColor;
            //  txt.color = defaultTextColor;
        }
    }
    private void HandleContrastChange(bool isColorEnhenced)
    {
        UpdateUIColor(isColorEnhenced);
    }
    private void OnDestroy()
    {
        // 注销事件，防止内存泄漏
        GameManager.instance.OnContrastChanged -= HandleContrastChange;
    }

    public void ChangePanel(){
        ButtonParent.GetComponent<UIContainer>().GoInvisible();
        childrenPanel.SetActive(true);
        childrenPanel.GetComponent<UIContainer>().GoVisible();
        if (GameManager.currentButton != null)
            GameManager.currentButton.GetComponent<BaseButton>().DeHighlighted();
        GameManager.currentButton = GetFirstActiveChild(childrenPanel).gameObject;
        if (GameManager.currentButton.GetComponent<UIContainer>())
        {
            Debug.Log("不是Button，进入下一层");
            GameManager.CurrentPanel = GameManager.currentButton.GetComponent<UIContainer>();
            GameManager.currentButton = GetFirstActiveChild(GameManager.currentButton).gameObject;

        }
        EventSystem.current.SetSelectedGameObject(GameManager.currentButton);
        GameManager.currentButton.GetComponent<BaseButton>().Highlighted();
        GameObject.Find("Background Panel").GetComponent<TutorialManager>().NextStep();
        if (GameManager.isTTSOn && !DynamicInputManager.isTutorialMove)
            GameManager.TTCControler.GetComponent<OvertoneManager>().ReadText();
        //        Debug.Log("阅读下一个");
        if (DynamicInputManager.isTutorialMove)
        {
            GameObject.Find("TutorialPanelMove").GetComponent<ReadTutorial>().startReading();

        }
    }

    
    public void BrowseChildren() {
        //  Debug.Log("进入下一层"+gameObject.name);


        ButtonParent.GetComponent<UIContainer>().GoInvisible();
        ButtonParent.GetComponent<UIContainer>().GoUp();        
        childrenPanel.SetActive(true);
        childrenPanel.GetComponent<UIContainer>().SetPositionDown(ButtonParent.GetComponent<UIContainer>().GetRectTransform());
        childrenPanel.GetComponent<UIContainer>().GoVisible();
        childrenPanel.GetComponent<UIContainer>().GoUp();
        if (GameManager.currentButton!=null) 
        GameManager.currentButton.GetComponent<BaseButton>().DeHighlighted();
        GameManager.currentButton =  GetFirstActiveChild(childrenPanel).gameObject;
        if (GameManager.currentButton.GetComponent<UIContainer>())
        {
            Debug.Log("不是Button，进入下一层");
            GameManager.CurrentPanel = GameManager.currentButton.GetComponent<UIContainer>();
            GameManager.currentButton = GetFirstActiveChild(GameManager.currentButton).gameObject;
            
        }
        EventSystem.current.SetSelectedGameObject(GameManager.currentButton);
        GameManager.currentButton.GetComponent<BaseButton>().Highlighted();
        //  GameManager.currentButton.GetComponent<UAP_BaseElement>().SelectItem();
        if (GameManager.isTTSOn)
            GameManager.TTCControler.GetComponent<OvertoneManager>().ReadText();
//        Debug.Log("阅读下一个");
    }

    public void ReturnBack() {
      
        ButtonParent.GetComponent<UIContainer>().GoDown();
        ButtonParent.GetComponent<UIContainer>().GoInvisible();
        fatherPanel.SetActive(true);
        fatherPanel.GetComponent<UIContainer>().GoDown();
        fatherPanel.GetComponent<UIContainer>().GoVisible();
        GameManager.currentButton.GetComponent<BaseButton>().DeHighlighted();
        GameManager.currentButton = fatherPanel.transform.GetChild(0).gameObject;
        EventSystem.current.SetSelectedGameObject(GameManager.currentButton);
        GameManager.currentButton.GetComponent<BaseButton>().Highlighted();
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
            if (GameIcon)
            {

                GameIcon.enabled = true;
            }
         
        }
    }

    public void ScaleDown()
    {
        if (DynamicInputManager.instance.currentSettingState == DynamicInputManager.SettingState.Finished)
        {
            transform.DOScale(originalScale, transitionDuration); // 开始缩小动画
            if (GameIcon)
            {
                AnimatorStateInfo stateInfo = GameIcon.GetCurrentAnimatorStateInfo(0);
                string currentClipName = stateInfo.IsName("YourAnimationName") ? "YourAnimationName" : "";
                GameIcon.Play(currentClipName, 0, 0.0f);
                GameIcon.Update(0.0f);
                GameIcon.enabled = false;
            }
        }
    }

  
    public void Recenter() {
        // xROrigin = GameObject.Find("XR Origin").GetComponent<XROrigin>();
        xROrigin.MoveCameraToWorldLocation(GameManager.playerOriginTransform.position);
        xROrigin.MatchOriginUpCameraForward(GameManager.playerOriginTransform.up, GameManager.playerOriginTransform.forward);
        //  Debug.Log("chongxinjiaozhun");

    }
  

    // 按钮释放时调用此方法
 

    public void ACCBrowseChildren()
    {
        //  Debug.Log("进入下一层"+gameObject.name);


        ButtonParent.GetComponent<UIContainer>().GoInvisible();
      //  ButtonParent.GetComponent<UIContainer>().GoLeft();
        childrenPanel.SetActive(true);
        childrenPanel.GetComponent<UIContainer>().GoVisible();
        //childrenPanel.GetComponent<UIContainer>().GoLeft();
        if (GameManager.currentButton != null)
            GameManager.currentButton.GetComponent<BaseButton>().DeHighlighted();
        GameManager.currentButton = childrenPanel.transform.GetChild(0).gameObject;
      
        EventSystem.current.SetSelectedGameObject(GameManager.currentButton);
        GameManager.currentButton.GetComponent<BaseButton>().Highlighted();
        //  GameManager.currentButton.GetComponent<UAP_BaseElement>().SelectItem();
        if (GameManager.isTTSOn)
            GameManager.TTCControler.GetComponent<OvertoneManager>().ReadText();
        Debug.Log("阅读下一个");
    }

    public void ACCReturnBack()
    {


        //ButtonParent.GetComponent<UIContainer>().GoRight();
        ButtonParent.GetComponent<UIContainer>().GoInvisible();
        fatherPanel.SetActive(true);
        //fatherPanel.GetComponent<UIContainer>().GoRight();
        fatherPanel.GetComponent<UIContainer>().GoVisible();
        GameManager.currentButton.GetComponent<BaseButton>().DeHighlighted();
        GameManager.currentButton = fatherPanel.transform.GetChild(0).gameObject;
        EventSystem.current.SetSelectedGameObject(GameManager.currentButton);
        GameManager.currentButton.GetComponent<BaseButton>().Highlighted();
        //  GameManager.currentButton.GetComponent<UAP_BaseElement>().SelectItem();
        if (GameManager.isTTSOn)
            GameManager.TTCControler.GetComponent<OvertoneManager>().ReadText();

    }

    public void QuitFromMusicGame() {
        DynamicInputManager.isOneTapMode = false;
        GameObject.Find("Transation Manager").GetComponent<SceneTransationManager>().GoToSceneName("Main Menu");
    }

     public void NarratorButton() {
        GameManager.SwitchNarrator();
        if (GameManager.isTTSOn)
        {
            txt.text = "Narrator:" + "\n" + "ON";

        }
        else {
            txt.text = "Narrator:" + "\n" + "OFF";

        }
    }
    public void DesaturateButton() 
    {
        GameManager.DesaturateSwitch();
        if (GameManager.instance.IsDesaturated)
        {
            txt.text = "Focus Mode:" + "\n" + "ON";

        }
        else
        {
            txt.text = "Focus Mode:" + "\n" + "OFF";

        }
    }

    public void HighContrastButton()
    {
        GameManager.HighContrastSwitch();
        if (GameManager.instance.isColorEnhencedMode)
        {
            txt.text = "High Contrast:" + "\n" + "ON";

        }
        else
        {
            txt.text = "High Contrast:" + "\n" + "OFF";

        }
    }
    public void NarratorOn()
    {
        GameManager.SwitchNarrator(true);
       
    }

    public void NarratorOff()
    {
        GameManager.SwitchNarrator(false);
      
    }
    public void NextPanelButton() {
        GameManager.CurrentPanel.GoInvisible();
        GameManager.CurrentPanel.GoUp();
        GameManager.CurrentPanel.nextContainer.SetPositionDown(GameManager.CurrentPanel.GetRectTransform());
        GameManager.CurrentPanel.nextContainer.gameObject.SetActive(true);
        GameManager.CurrentPanel.nextContainer.GoVisible();
        GameManager.CurrentPanel.nextContainer.GoUp();
        
        GameManager.CurrentPanel = GameManager.CurrentPanel.nextContainer;
        NextButton = GameManager.CurrentPanel.transform.GetChild(0).gameObject;
        LastButton.GetComponent<BaseButton>().LastButton = GameManager.CurrentPanel.transform.GetChild(GameManager.CurrentPanel.transform.childCount-1).gameObject;

    }

  

    public void ContrastSwitch() {
        Debug.Log("切换对比度");


    }

    public void CheckTutorialMoveFinished() {
        if (!DynamicInputManager.isTutorialMove) {
            ChangePanel();
        }
    }

}
