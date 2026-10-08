using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class LoginManager : MonoBehaviour
{
    public GameObject Keyboard;
    public UIButton UIButton;

    public void FinishLogin() {
        GameManager.isGuestMode = false;
        if (GameManager.currentButton != null)
            GameManager.currentButton.GetComponent<BaseButton>()?.DeHighlighted();
        Keyboard.SetActive(false);
        UIButton.ChangePanel();
    }
}
