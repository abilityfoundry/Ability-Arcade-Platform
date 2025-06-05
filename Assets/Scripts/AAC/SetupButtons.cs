using System.Collections.Generic;
using UnityEngine;


public class SetupButtons : MonoBehaviour
{
    [Tooltip("Buttons that should appear BEFORE the children in the ring")]
    public List<Transform> PrefixButtons = new List<Transform>();

    [Tooltip("Buttons that should appear AFTER the children in the ring")]
    public List<Transform> SuffixButtons = new List<Transform>();

    [Tooltip("If true, search for <GameItems> instead of <BaseButton>")]
    public bool isGameItems = false;

    private void Start() => SetUpButtons();

  
    public void SetUpButtons()
    {
        // ─────────────────────────────────────────────────────────────── 1. gather
        var ordered = new List<Transform>();


        ordered.AddRange(PrefixButtons);

        foreach (Transform child in transform)           // only direct children
        {
            if (child && child.gameObject.activeInHierarchy)
                ordered.Add(child);
        }

        ordered.AddRange(SuffixButtons);

        // ─────────────────────────────────────────────────────────────── 2. extract
        var btnList  = new List<BaseButton>();
        var itemList = new List<GameItems>();

        foreach (Transform t in ordered)
        {
            if (t == null) continue;                     // skip destroyed refs

            if (isGameItems)
            {
                var gi = t.GetComponent<GameItems>();
                if (gi && gi.isActiveAndEnabled)
                    itemList.Add(gi);
            }
            else
            {
                var bb = t.GetComponent<BaseButton>();
                if (bb && bb.isActiveAndEnabled)
                    btnList.Add(bb);
            }
        }

        // ─────────────────────────────────────────────────────────────── 3. link
        if (isGameItems)
        {
            int n = itemList.Count;
            if (n == 1)
            {
                itemList[0].NextItem = itemList[0].gameObject;
                itemList[0].LastItem = itemList[0].gameObject;
            }
            else if (n > 1)
            {
                for (int i = 0; i < n; i++)
                {
                    itemList[i].NextItem = itemList[(i + 1) % n].gameObject;
                    itemList[i].LastItem = itemList[(i - 1 + n) % n].gameObject;
                }
            }
        }
        else
        {
            int n = btnList.Count;
            if (n == 1)
            {
                btnList[0].NextButton = btnList[0].gameObject;
                btnList[0].LastButton = btnList[0].gameObject;
            }
            else if (n > 1)
            {
                for (int i = 0; i < n; i++)
                {
                    btnList[i].NextButton = btnList[(i + 1) % n].gameObject;
                    btnList[i].LastButton = btnList[(i - 1 + n) % n].gameObject;
                }
            }
        }
    }
}
