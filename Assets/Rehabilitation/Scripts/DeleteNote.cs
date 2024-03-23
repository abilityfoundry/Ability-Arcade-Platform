using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class DeleteNote : GameItems
{
    /*
    private Vector3 originalScale;

    private void Awake()
    {
       

        // 保存原始大小
        originalScale = transform.localScale;
    }

    public override void SelectItem()
    {
        // 删除逻辑
        if (MusicManager.Instance != null)
        {
            MusicManager.Instance.RemoveLastNote();
        }
    }

    // 更新选中状态的UI表现，通过放大到1.5倍来表示选中
    public override void UpdateSelectionVisual()
    {
        transform.localScale = originalScale * 1.5f;
    }

    // 重置选中状态的视觉表现，恢复到原始大小
    public override void ResetSelectionVisual()
    {
        transform.localScale = originalScale;
    }
    public override void GoNext()
    {
        if (!NextItem.GetComponent<GameItems>().isSelectable)
        {
            NextItem.GetComponent<GameItems>().GoNext();
            return;
        }
        ResetSelectionVisual();
        
        NextItem.GetComponent<GameItems>().UpdateSelectionVisual();
        
        
        GameManager.currentItem = NextItem;
        if (GameManager.currentButton.GetComponent<InfoPanelUpdate>() != null)
        {
            GameManager.currentButton.GetComponent<InfoPanelUpdate>().UpdateTitle();
        }
    }

    public override void GoLast()
    {
        if (!LastItem.GetComponent<GameItems>().isSelectable)
        {
            LastItem.GetComponent<GameItems>().GoLast();
            return;
        }
        ResetSelectionVisual();
        LastItem.GetComponent<GameItems>().UpdateSelectionVisual();
        GameManager.currentItem = LastItem;
        if (GameManager.currentButton.GetComponent<InfoPanelUpdate>() != null)
        {
            GameManager.currentButton.GetComponent<InfoPanelUpdate>().UpdateTitle();
        }


    }
    */
}
