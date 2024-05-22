using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;

public class DefaultButton : MonoBehaviour
{
    private void Start()
    {
        EventSystem.current.SetSelectedGameObject(gameObject);
        gameObject.GetComponent<BaseButton>().Highlighted();
        if (GameManager.instance != null)
        {
            GameManager.instance.SetCurrentButton(gameObject);
//            Debug.Log(GameManager.currentButton);
        }
    }
}
