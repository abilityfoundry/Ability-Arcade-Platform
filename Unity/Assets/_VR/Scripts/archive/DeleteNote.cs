using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class DeleteNote : GameItems
{
    /*
    private Vector3 originalScale;

    private void Awake()
    {
       

        // Store the original scale
        originalScale = transform.localScale;
    }

    public override void SelectItem()
    {
        // Deletion logic
        if (MusicManager.Instance != null)
        {
            MusicManager.Instance.RemoveLastNote();
        }
    }

    // Enlarge to 1.5 times the size to show selection
    public override void UpdateSelectionVisual()
    {
        transform.localScale = originalScale * 1.5f;
    }

    // Clear the selected appearance and restore the original scale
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
