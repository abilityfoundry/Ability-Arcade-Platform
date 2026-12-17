using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using DG.Tweening;
using TMPro;


public class MainMenuButton : UIButton
{
    // ---------------- inspector ----------------
    [Header("Roots & UI")]
    [SerializeField] GameObject compactRoot;    
    [SerializeField] GameObject expandedRoot;    
    [SerializeField] TMP_Text   returnLabel;    

    [Header("Sizes (world‑units)")]
    public Vector2 compactSize  = new(4,4);
    public Vector2 previewSize  = new(10,5);
    public Vector2 expandedSize = new(12,6);

    [Header("Durations (seconds)")]
    public float fade  = 0.1f;
    public float tween = 0.3f;
    public float panelScaleDur = 0.25f;

    [Header("Options")]
    public bool startInPreview = false;   

    // ---------------- internals ----------------
    enum State { Compact, Preview, Expanded }
    State state;

    LayoutElement le;
    CanvasGroup   cgCompact;
    CanvasGroup   cgExpanded;
    RectTransform layoutRoot;
    GameObject[]  siblings;        // buttons to hide in Expanded
    Sequence motion;
    readonly List<Tween> sideMotion = new List<Tween>();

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
    protected override void Awake()
    {
        base.Awake();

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
    }
    void Collapse(GameObject btn, float dur)
{
    var sibLayout = btn.GetComponent<LayoutElement>();
    var cg = btn.GetComponent<CanvasGroup>() ?? btn.AddComponent<CanvasGroup>();

    // Avoid allocating extra space to prevent sudden layout changes
    sibLayout.flexibleWidth = 0;
    sibLayout.flexibleHeight = 0;

    Track(DOTween.Sequence()
        .Join(DOTween.To(() => sibLayout.preferredWidth, w => sibLayout.preferredWidth = w, 0, dur))
        .Join(DOTween.To(() => sibLayout.preferredHeight, h => sibLayout.preferredHeight = h, 0, dur))
        .Join(cg.DOFade(0, dur))
        .OnComplete(() =>
        {
            // Disable interaction only, keeping the object active to prevent jumps from parent layout rebuilding
            cg.interactable = false;
            cg.blocksRaycasts = false;
        }));
}

void Expand(GameObject btn, Vector2 targetSize, float dur)
{
    btn.SetActive(true);

    var sibLayout = btn.GetComponent<LayoutElement>();
    var cg = btn.GetComponent<CanvasGroup>() ?? btn.AddComponent<CanvasGroup>();

    // Restore interaction
    cg.interactable = true;
    cg.blocksRaycasts = true;

    Track(DOTween.Sequence()
        .Join(DOTween.To(() => sibLayout.preferredWidth, w => sibLayout.preferredWidth = w, targetSize.x, dur))
        .Join(DOTween.To(() => sibLayout.preferredHeight, h => sibLayout.preferredHeight = h, targetSize.y, dur))
        .Join(cg.DOFade(1, dur)));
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

    Play(DOTween.Sequence()
        .OnStart(BeginTween)
        .Append(TweenSize(previewSize))
        .Join(cgCompact.DOFade(0, fade))
        .AppendCallback(() =>
        {
            if (state != State.Preview) return;
            compactRoot.SetActive(false);
            expandedRoot.SetActive(true);
            expandedRoot.transform.localScale = Vector3.one * 0.4f;
            cgExpanded.alpha = 0f;
        })
        .Append(cgExpanded.DOFade(1, fade))
        .OnUpdate(RebuildLayout)
        .OnComplete(EndTween));
}

    // ---------------- Preview → Compact ----------------
    void ToCompact()
    {
        if (state == State.Expanded) return;
        state = State.Compact;
        Play(DOTween.Sequence()
            .OnStart(BeginTween)
            .Append(TweenSize(compactSize))
            .Join(cgCompact.DOFade(1, fade))
            .OnUpdate(RebuildLayout)
            .OnComplete(EndTween));
        compactRoot.SetActive(true);
        expandedRoot.SetActive(false);
    }


    // ---------------- Preview → Expanded ----------------
    public void EnterPanel()
    {
        if (state != State.Preview) return;
        state = State.Expanded;
        expandedRoot.SetActive(true);
        if (returnLabel) returnLabel.text = XogoCopy.Get(XogoCopy.Key.Return);
        Debug.Log("EnterPanel"+this.gameObject.name);
        Play(DOTween.Sequence()
            .OnStart(BeginTween)
            .Append(TweenSize(expandedSize))                    // 10 → 12
            .Join(expandedRoot.transform.DOScale(0.5f, panelScaleDur))
            .AppendCallback(() =>
            {
                if (state != State.Expanded) return;
                // Exclude this button from layout before hiding other elements to prevent position jumps
                if (le != null) le.ignoreLayout = true;
                StopSideMotion();
                foreach (var sib in siblings)
                    Collapse(sib, tween);
            })
            .OnUpdate(RebuildLayout)
            .OnComplete(() =>
            {
                if (state != State.Expanded) return;
                if (le != null) le.ignoreLayout = false;
                EndTween();
                if (childrenPanel) GameManager.currentButton = GetFirstActiveChild(childrenPanel).gameObject;
                GameManager.currentButton.GetComponent<BaseButton>().Highlighted();
                GameManager.CurrentPanel = GameManager.currentButton.GetComponent<BaseButton>().ButtonParent.GetComponent<UIContainer>();
            }));
    }

    // ---------------- Expanded → Preview ----------------
    public void ReturnPanel()
    {
        if (state != State.Expanded) return;
        state = State.Preview;
        if (returnLabel) returnLabel.text = XogoCopy.Get(XogoCopy.Key.Enter);
        Debug.Log("ReturnPanel"+this.gameObject.name);
        StopSideMotion();
        foreach (var sib in siblings)
            Expand(sib, compactSize, tween);
        Play(DOTween.Sequence()
            .OnStart(BeginTween)
            .Append(expandedRoot.transform.DOScale(0.4f, panelScaleDur))   // 0.5 → 0.4
            .Append(TweenSize(previewSize))                                 // 12 → 10
            .OnUpdate(RebuildLayout)
            .OnComplete(() =>
            {
                if (state != State.Preview) return;
                if (le != null) le.ignoreLayout = false;
                EndTween();
                GameManager.currentButton = this.gameObject;
                GameManager.CurrentPanel = GameManager.currentButton.GetComponent<BaseButton>().ButtonParent.GetComponent<UIContainer>();
                GameManager.currentButton.GetComponent<BaseButton>().Highlighted();
            }));
    }

    // ---------------- helpers ----------------
    void Play(Sequence next)
    {
        if (motion != null && motion.IsActive())
            motion.Kill(false);
        motion = next.SetLink(gameObject);
    }

    void Track(Tween tween)
    {
        sideMotion.Add(tween.SetLink(gameObject));
    }

    void StopSideMotion()
    {
        for (int i = 0; i < sideMotion.Count; i++)
        {
            if (sideMotion[i] != null && sideMotion[i].IsActive())
                sideMotion[i].Kill(false);
        }
        sideMotion.Clear();
    }

    void ApplySize(Vector2 v){ le.preferredWidth = v.x; le.preferredHeight = v.y; }
    Sequence TweenSize(Vector2 v)
    {
        // Pause so this nested sequence does not start on its own before the card motion owns it.
        Sequence size = DOTween.Sequence()
            .Join(DOTween.To(() => le.preferredWidth, x => le.preferredWidth = x, v.x, tween))
            .Join(DOTween.To(() => le.preferredHeight, y => le.preferredHeight = y, v.y, tween));
        size.Pause();
        return size;
    }
    void RebuildLayout(){ if (layoutRoot) LayoutRebuilder.ForceRebuildLayoutImmediate(layoutRoot);} }
