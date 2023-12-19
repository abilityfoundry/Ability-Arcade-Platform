using System.Collections;
using System.Collections.Generic;
using DG.Tweening.Core.Easing;
using UnityEngine;
using UnityEngine.EventSystems;
public class PotGameManager : MonoBehaviour
{
    public GameObject InfoPanel;
    bool checkedFirstSelected = false;
    public static bool isFirstInPot;
    public static bool isSecondInPot;
    private void Awake()
    {
        GameManager.currentButton = InfoPanel;
    }
    private void Update()
    {
        if (!checkedFirstSelected)
        {
            if (EventSystem.current.currentSelectedGameObject != null)
            {
                GameManager.currentItem = EventSystem.current.currentSelectedGameObject;
                Debug.Log(EventSystem.current.currentSelectedGameObject.name);
            }
            else 
            {
                Debug.Log("NOT DEFINE");
            }
            
            checkedFirstSelected = true;
        }
    }
       
    
}
