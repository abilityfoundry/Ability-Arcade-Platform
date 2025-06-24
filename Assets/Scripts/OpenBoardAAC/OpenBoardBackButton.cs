using UnityEngine;
using UnityEngine.UI;

/// Back/Return button used inside the new OpenBoard AAC UI.
public class OpenBoardBackButton : BaseButton
{
    [Header("Colours")]
    public Color normalBg      = Color.white;
    public Color highlightedBg = new Color(0.9f, 0.9f, 1f);
    private Button uiBtn;
   
   AACTextManager aacTextManager;

    private void Awake()
    {
        aacTextManager = GameObject.Find("TopInfo").GetComponent<AACTextManager>();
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
        uiBtn = GetComponent<Button>() ?? gameObject.AddComponent<Button>();

       
        uiBtn.onClick.AddListener(GoConfirm);
    }

    public override void Highlighted()   =>  bgImage.color = highlightedBg;
    public override void DeHighlighted() =>  bgImage.color = normalBg;


    public override void GoConfirm()
    {
        OpenBoardUIManager.instance.OnBackPressed();
        aacTextManager.RemoveLastSelection();
        DeHighlighted();
        
    }
}
