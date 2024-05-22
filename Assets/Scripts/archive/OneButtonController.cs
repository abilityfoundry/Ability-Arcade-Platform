using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.InputSystem;
using UnityEngine.Events;
using System;
using UnityEngine.UI;
using TMPro;
using UnityEngine.EventSystems;

public class OneButtonController : MonoBehaviour
{

    /*
    [SerializeField]
    InputActionReference inputActionReference_OneButtonPressed, inputActionReference_OneButtonReleased;
    public float HoldTime;
    public float tapDuration;
    public TextMeshProUGUI press, release;
    float timePressed=0,timeReleased;
    public GameObject testGameObject;
    bool isPressed = false;
    bool firstPress = true;
    bool canGoNext = false;
    bool canGoLast = false;
    private void OnEnable()
    {
        inputActionReference_OneButtonPressed.action.performed += ButtonPressed;
        inputActionReference_OneButtonReleased.action.performed += ButtonReleased;
    }
    private void OnDisable()
    {
        inputActionReference_OneButtonPressed.action.performed -= ButtonPressed;
        inputActionReference_OneButtonReleased.action.performed -= ButtonReleased;

    }
    private void Start()
    {
        EventSystem.current.SetSelectedGameObject(GameManager.currentButton);
    }

    private void Update()
    {
        if (isPressed)
        {
            timePressed += Time.deltaTime;
        }
        else {
            timeReleased += Time.deltaTime;
        }
        if (!isPressed&&timeReleased>tapDuration) {

            if (canGoNext)
            {
                MoveNext();
                canGoNext = false;
                canGoLast = false;
               
            }
            else if(canGoLast) {

                MoveLast();
                canGoLast = false;                    
                canGoNext = false;
                
            }


           
        }
        
        release.text = "ReleaseTime:" + timeReleased;
        press.text = "PressTime:" + timePressed;
    }
    private void ButtonPressed(InputAction.CallbackContext obj)
    {

        if (canGoLast) {
            return;
        }
        isPressed = true;
        canGoNext = true;
        timePressed = 0;
      
        if (!firstPress&timeReleased < tapDuration) {
            canGoLast = true;
            canGoNext = false;
        }
        timeReleased = 0;
        firstPress = false;

    }

    private void ButtonReleased(InputAction.CallbackContext obj) {

        isPressed = false;
        timeReleased = 0;
        if (timePressed >= HoldTime)
        {
            SelectButton();
            canGoNext = false;
            canGoNext = false;
            timePressed = 0;
        }
        
           
        
    }

    void MoveNext() {

        GameManager.currentButton = GameManager.currentButton.GetComponent<UIButton>().NextButton;
        EventSystem.current.SetSelectedGameObject(GameManager.currentButton);
    }
    void MoveLast() {
        GameManager.currentButton = GameManager.currentButton.GetComponent<UIButton>().LastButton;
        EventSystem.current.SetSelectedGameObject(GameManager.currentButton);
    }

    void SelectButton() {
        GameManager.currentButton.GetComponent<Button>().onClick.Invoke();
    }
    */
}