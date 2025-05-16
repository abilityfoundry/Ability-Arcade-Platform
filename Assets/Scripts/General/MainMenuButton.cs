using UnityEngine;
using UnityEngine.UI;
using DG.Tweening;
using TMPro;

/**
 * MainMenuButton — Compact ▸ Preview ▸ Expanded
 *
 * Preview already shows the panel (scale 0.4) so the user can glance inside; Expanded enlarges to full (scale 0.5) and hides sibling buttons.
 * `GameManager.currentButton` kept non‑null at all times per requirement.
 */
public class MainMenuButton : UIButton
{
    // ---------------- inspector ----------------
    [Header("Roots & UI")]
    [SerializeField] GameObject compactRoot;     // icon + text
    [SerializeField] GameObject expandedRoot;    // full panel content
    [SerializeField] TMP_Text   returnLabel;     // label that toggles Enter/Return text

    [Header("Sizes (world‑units)")]
    public Vector2 compactSize  = new(4,4);
    public Vector2 previewSize  = new(10,5);
    public Vector2 expandedSize = new(12,6);

    [Header("Durations (seconds)")]
    public float fade  = 0.1f;
    public float tween = 0.3f;
    public float panelScaleDur = 0.25f;

    [Header("Options")]
    public bool startInPreview = false;   // first button can boot in Preview

    // ---------------- internals ----------------
    enum State { Compact, Preview, Expanded }
    State state;

    LayoutElement le;
    CanvasGroup   cgCompact;
    CanvasGroup   cgExpanded;
    RectTransform layoutRoot;
    GameObject[]  siblings;        // buttons to hide in Expanded

    // ---------------- Awake ----------------

    void BeginTween()
{
    isTweening   = true;   
    isSelectable = false;  
}
void EndTween()
{
    isTweening   = false;
    isSelectable = true;
}
    void Awake()
    {
        // layout element
        le = GetComponent<LayoutElement>() ?? gameObject.AddComponent<LayoutElement>();
        le.flexibleWidth = le.flexibleHeight = 0;

        // canvas groups
        cgCompact  = AddCG(compactRoot , 1);
        cgExpanded = AddCG(expandedRoot, 0);
        expandedRoot.SetActive(false);
        expandedRoot.transform.localScale = Vector3.one * 0.4f; 

        // cache layout root and siblings
        layoutRoot = transform.parent as RectTransform;
        var list = new System.Collections.Generic.List<GameObject>();
        foreach (Transform t in transform.parent)
            if (t != transform) list.Add(t.gameObject);
        siblings = list.ToArray();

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
        if (hasHighlightedColor) {
            defaultColor = img.color;
        }
      
    }
    void Collapse(GameObject btn, float dur)
{
    var le = btn.GetComponent<LayoutElement>();
    var cg = btn.GetComponent<CanvasGroup>() ?? btn.AddComponent<CanvasGroup>();

    Sequence seq = DOTween.Sequence()
        .Join( DOTween.To(() => le.preferredWidth,
                          w => le.preferredWidth = w,
                          0, dur) )
        .Join( DOTween.To(() => le.preferredHeight,
                          h => le.preferredHeight = h,
                          0, dur) )
        .Join( cg.DOFade(0, dur) )
        .OnComplete(() => btn.SetActive(false));
}

void Expand(GameObject btn, Vector2 targetSize, float dur)
{
    btn.SetActive(true);

    var le = btn.GetComponent<LayoutElement>();
    var cg = btn.GetComponent<CanvasGroup>();

    Sequence seq = DOTween.Sequence()
        .Join( DOTween.To(() => le.preferredWidth,
                          w => le.preferredWidth = w,
                          targetSize.x, dur) )
        .Join( DOTween.To(() => le.preferredHeight,
                          h => le.preferredHeight = h,
                          targetSize.y, dur) )
        .Join( cg.DOFade(1, dur) );
}
    CanvasGroup AddCG(GameObject go,float alpha)
    {
        var cg = go.GetComponent<CanvasGroup>() ?? go.AddComponent<CanvasGroup>();
        cg.alpha = alpha; return cg;
    }

    // ---------------- BaseButton hooks ----------------
    public override void Highlighted()   { 
       // Debug.Log($"Highlighted called on {name} by {new System.Diagnostics.StackTrace(1, true)}");

        if (state==State.Compact)  ToPreview(); 
        }
    public override void DeHighlighted() { 
          //  Debug.Log($"Dehighlighted called on {name} by {new System.Diagnostics.StackTrace(1, true)}");

        if (state==State.Preview)  ToCompact(); }

    // ---------------- Compact → Preview ----------------
    void ToPreview()
{
    state = State.Preview;

    Sequence s = DOTween.Sequence()
        .OnStart(BeginTween)

        .Append(TweenSize(previewSize))
        .Join(cgCompact.DOFade(0, fade))
        .AppendCallback(() => compactRoot.SetActive(false))

        .AppendCallback(() =>
        {
            expandedRoot.SetActive(true);
            expandedRoot.transform.localScale = Vector3.one * 0.4f;
            cgExpanded.alpha = 0f;
        })
        .Append(cgExpanded.DOFade(1, fade))

        .OnUpdate(RebuildLayout)
        .OnComplete(EndTween);
}

    // ---------------- Preview → Compact ----------------
    void ToCompact()
    {
        if (state == State.Expanded) return;
        state = State.Compact;
        compactRoot.SetActive(true);
        expandedRoot.SetActive(false);
        Sequence s = DOTween.Sequence();
        s.OnStart(BeginTween)
        .Append(TweenSize(compactSize))
         .Join(cgCompact.DOFade(1, fade))
         .OnUpdate(RebuildLayout)
          .OnComplete(EndTween);
    }


    // ---------------- Preview → Expanded ----------------
    public void EnterPanel()
    {
        if (state != State.Preview) return;
        state = State.Expanded;
        if (returnLabel) returnLabel.text = "Return";
        Debug.Log("EnterPanel"+this.gameObject.name);
        Sequence s = DOTween.Sequence();
        s.OnStart(BeginTween)
        .Append(TweenSize(expandedSize))                    // 10 → 12
         .Join(expandedRoot.transform.DOScale(0.5f, panelScaleDur));

        // hide siblings after widen finished
        s.AppendCallback(()=>{ foreach (var sib in siblings)
    Collapse(sib, tween);  });

        s.OnUpdate(RebuildLayout)
         .OnComplete(()=>
         {
             EndTween();
                if (childrenPanel) GameManager.currentButton = GetFirstActiveChild(childrenPanel).gameObject;
                GameManager.currentButton.GetComponent<BaseButton>().Highlighted();
                GameManager.CurrentPanel=GameManager.currentButton.GetComponent<BaseButton>().ButtonParent.GetComponent<UIContainer>();

         });
          
    }

    // ---------------- Expanded → Preview ----------------
    public void ReturnPanel()
    {
        if (state != State.Expanded) return;
        state = State.Preview;
        if (returnLabel) returnLabel.text = "Enter";
        Debug.Log("ReturnPanel"+this.gameObject.name);
        foreach (var sib in siblings)
        Expand(sib, compactSize , tween);  
        Sequence s = DOTween.Sequence();
        s.OnStart(BeginTween)
         .Append(expandedRoot.transform.DOScale(0.4f, panelScaleDur))   // 0.5 → 0.4
         .Append(TweenSize(previewSize))                                 // 12 → 10
         .OnUpdate(RebuildLayout)
         .OnComplete(()=>
         {
            EndTween();
            GameManager.currentButton = this.gameObject; 
            GameManager.CurrentPanel=GameManager.currentButton.GetComponent<BaseButton>().ButtonParent.GetComponent<UIContainer>();
            GameManager.currentButton.GetComponent<BaseButton>().Highlighted();
         });
         
    }

    // ---------------- helpers ----------------
    void ApplySize(Vector2 v){ le.preferredWidth = v.x; le.preferredHeight = v.y; }
    Tween TweenSize(Vector2 v)
    {
        Tween t = DOTween.To(()=> le.preferredWidth,  x=> le.preferredWidth  = x, v.x, tween);
        DOTween.To(()=> le.preferredHeight, y=> le.preferredHeight = y, v.y, tween).SetLink(gameObject);
        return t;
    }
    void RebuildLayout(){ if (layoutRoot) LayoutRebuilder.ForceRebuildLayoutImmediate(layoutRoot);} }
