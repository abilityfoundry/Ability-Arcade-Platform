using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;
using TMPro; // Import the TextMeshPro namespace
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.XR;

public class VirtualKeyboardController : MonoBehaviour
{
    // UI references
    public static VirtualKeyboardController Instance;
    public GameObject keyboardPanel;
    public GameObject BackspaceButton;
    public BaseButton DefaultButtonToSelect;
    public SetupButtons KeySetUpButtons;
    public TMP_InputField inputField; 
    // Keyboard keys and state
    public List<KeyboardKey> keys; // List of all keyboard keys
   


    void Start()
    {

        if (Instance == null)
        {
            Instance = this;
        }
        keys.AddRange(keyboardPanel.GetComponentsInChildren<KeyboardKey>());
        foreach (var key in keys)
        {
            key.SetInputField(inputField);
        }


     
    }

   

  

 

  
}