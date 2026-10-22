using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class PointerMovement : MonoBehaviour
{
   
    private GameItems currentGameItems;
    private Door currentDoor;
    private Transform currentItemTransform;
    

    private GameObject lastCurrentItem;

    private static readonly Vector3 doorOffset = new Vector3(0, 0.6f, 0f);
    private static readonly Vector3 defaultOffset = new Vector3(0, 0.5f, 0f);
  
    private Vector3 targetPosition;
    private Vector3 lastTargetPosition;
    
    void Update()
    {
      
        if (GameManager.currentItem == null)
        {
            return;
        }
        
    
        if (lastCurrentItem != GameManager.currentItem)
        {
            UpdateCachedComponents();
            lastCurrentItem = GameManager.currentItem;
        }
        
       
        if (currentGameItems == null || !currentGameItems.isSelectable)
        {
            return;
        }
        
        
        if (currentDoor != null)
        {
            targetPosition = currentDoor.fixedPointerPosition.position + doorOffset;
        }
        else
        {
            targetPosition = currentItemTransform.position + defaultOffset;
        }
        
       
        if (targetPosition != lastTargetPosition)
        {
            transform.position = targetPosition;
            lastTargetPosition = targetPosition;
        }
    }
    
    private void UpdateCachedComponents()
    {
        if (GameManager.currentItem == null)
        {
            currentGameItems = null;
            currentDoor = null;
            currentItemTransform = null;
            return;
        }
        
       
        currentGameItems = GameManager.currentItem.GetComponent<GameItems>();
        currentDoor = GameManager.currentItem.GetComponent<Door>();
        currentItemTransform = GameManager.currentItem.transform;
    }
}
