using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using UnityEngine.EventSystems;
using DG.Tweening;
using Unity.XR.CoreUtils;

public class GameItems : MonoBehaviour
{
    // References to other game objects
    public GameObject LastItem; // The previous item in the list
    public GameObject Pointer; // Pointer to indicate the current item
    public GameObject NextItem; // The next item in the list

    // Item properties
    public string itemTag; // Tag to identify the item
    public Sprite itemSprite; // Sprite representing the item
    public Color itemColor; // Color associated with the item
    public bool isSelectable = true; // Indicates if the item is selectable

    // Method to go to the next item
    public virtual void GoNext()
    {
        // Implementation for going to the next item
    }

    // Method to go to the last item
    public virtual void GoLast()
    {
        // Implementation for going to the last item
    }

    // Method to select the item
    public virtual void SelectItem()
    {
        // Implementation for selecting the item
    }

    // Method to update the visual representation of the selected item
    public virtual void UpdateSelectionVisual()
    {
        // Implementation for updating selection visual
    }

    // Method to reset the visual representation of the selection
    public virtual void ResetSelectionVisual()
    {
        // Implementation for resetting selection visual
    }
}
