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

    protected override void Awake()
    {
        base.Awake();

        aacTextManager = GameObject.Find("TopInfo").GetComponent<AACTextManager>();
        uiBtn = GetComponent<Button>() ?? gameObject.AddComponent<Button>();
        uiBtn.onClick.AddListener(GoConfirm);
    }

    private void OnDestroy()
    {
        if (uiBtn != null)
        {
            uiBtn.onClick.RemoveListener(GoConfirm);
        }
    }

    public override void Highlighted()   =>  bgImage.color = highlightedBg;
    public override void DeHighlighted() =>  bgImage.color = normalBg;


    public override void GoConfirm()
    {
        // A picked word is taken off the request; the board stays.
        if (aacTextManager.LastIsWord && !OpenBoardUIManager.instance.ShowingStaticPanel)
        {
            aacTextManager.RemoveLastSelection();
            return;
        }
        OpenBoardUIManager.instance.OnBackPressed();
        aacTextManager.RemoveLastSelection();
        DeHighlighted();
        
    }
}
