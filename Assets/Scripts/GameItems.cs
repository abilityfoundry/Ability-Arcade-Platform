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
   
  
    public GameObject LastItem;
    public GameObject Pointer;
    public GameObject NextItem;
    public string itemTag;
    public Sprite itemSprite;
    public Color itemColor;
    public bool isSelectable = true;
  
   


  
    
    

    public virtual void GoNext() {

    }

    public virtual void GoLast()
    {

        

    }
    public virtual void SelectItem()
    {

       
       
    }

    public virtual void UpdateSelectionVisual()
    {
    }

   
    public virtual void ResetSelectionVisual()
    {
    }



}
