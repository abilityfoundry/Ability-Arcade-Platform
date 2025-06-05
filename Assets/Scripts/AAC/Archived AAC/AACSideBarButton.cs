using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using TMPro;
public class AACSideBarButton : BaseButton
{
    public GameObject TargetPanelBackground;
    public GameObject TargetPanel;
    public Color normalBgColor, highlightedBgColor;
    public AACTextManager aacTextManager;

    void Awake()
    {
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



    }
    void Start()
    {
        bgImage = GetComponent<Image>();
        aacTextManager = GameObject.Find("TopInfo").GetComponent<AACTextManager>();
        
    }

    public override void Highlighted()
    {
        SetBgColor(highlightedBgColor);
        UpdatePanel();
    }

    public override void DeHighlighted()
    {
        SetBgColor(normalBgColor);
    }

    private void SetBgColor(Color color)
    {
        if (bgImage != null)
        {
            bgImage.color = color;
        }
        else
        {
            Debug.LogWarning("bgImage is not set or not an Image component.");
        }
    }

    public void UpdatePanel()
    {
//        Debug.Log("更新内容"+TargetPanel.name+ TargetPanel.GetComponent<UIContainer>());
        TargetPanelBackground.GetComponent<AACPanelManager>().SwitchToPanel(TargetPanel.GetComponent<UIContainer>());
        TargetPanelBackground.GetComponent<AACPanelManager>().leftHighlightedButton = this.gameObject;
    }

    public void GoPanel()
    {
        aacTextManager.UpdateCategory(tag);
        GameManager.currentButton = GetFirstActiveChild(TargetPanel).gameObject;
        TargetPanel.GetComponent<SetupButtons>().SetUpButtons();
        Debug.Log("进入对应Panel，当前按钮为" + GameManager.currentButton.name);
        EventSystem.current.SetSelectedGameObject(GameManager.currentButton);
        GameManager.currentButton.GetComponent<BaseButton>().Highlighted();

        if (GameManager.isTTSOn)
            GameManager.TTCControler.GetComponent<OvertoneManager>().ReadText();
    }
}
