using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;

public class GameManager : MonoBehaviour
{
    [SerializeField]
    public static GameObject currentButton;

    public GameObject firstButton;
    void Start()
    {
        currentButton = firstButton;
        EventSystem.current.SetSelectedGameObject(GameManager.currentButton);
    }

 
}
