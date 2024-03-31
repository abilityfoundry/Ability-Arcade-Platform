using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class DynamicTutorialManager : MonoBehaviour
{
    public DynamicButtonIcon TutorialText;

    private void Start()
    {
        TutorialText = GetComponent<DynamicButtonIcon>();
        UpdateTutorialText();
    }
    private void UpdateTutorialText()
    {
        Debug.Log("Update Tutorial Icon"+ DynamicInputManager.instance.currentInputMode);
        switch (DynamicInputManager.instance.currentInputMode)
        {

            case DynamicInputManager.InputMode.Uninitialized:
                // 不进行任何操作
                break;

            case DynamicInputManager.InputMode.SingleButtonHolding:
                TutorialText.prefix = "Hold";
                TutorialText.suffix = "to make it rain";
                TutorialText.isPrimary = true;
                DynamicInputManager.TutorialTag(TutorialText);
               // Debug.Log("Update Tutorial Icon");

                break;
            case DynamicInputManager.InputMode.SingleButtonLite:
                TutorialText.prefix = "Double click";
                TutorialText.suffix = "to make it rain";
                TutorialText.isPrimary = true;
                DynamicInputManager.TutorialTag(TutorialText);
                // Debug.Log("Update Tutorial Icon");

                break;
            case DynamicInputManager.InputMode.DualButtonHolding:
                TutorialText.prefix = "Hold";
                TutorialText.suffix = "to make it rain";
                TutorialText.isPrimary = true;
                DynamicInputManager.TutorialTag(TutorialText);
                // Debug.Log("Update Tutorial Icon");
                break;
            case DynamicInputManager.InputMode.DualButtonLite:
                TutorialText.prefix = "Click";
                TutorialText.suffix = "to make it rain";
                TutorialText.isPrimary = false;
                DynamicInputManager.TutorialTag(TutorialText);
                // Debug.Log("Update Tutorial Icon");
                break;
        }

    }
}
