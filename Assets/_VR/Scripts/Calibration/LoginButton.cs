using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class LoginButton : MonoBehaviour
{
    public GameObject EmailInputField;
    public GameObject Keyboardpanel;
    public GameObject FirstSelectedButton;
    public Animator anim;
    public void Openkeyboard() {
#if !UNITY_WEBGL || UNITY_EDITOR
        LoginRequestHandler.Instance?.BeginPairing();
        return;
#endif
        EmailInputField.SetActive(true);
        Keyboardpanel.SetActive(true);
        anim.Play("ShowKeyboard");
        GameManager.currentButton = FirstSelectedButton;
        FirstSelectedButton.GetComponent<BaseButton>().Highlighted();
    }
}
