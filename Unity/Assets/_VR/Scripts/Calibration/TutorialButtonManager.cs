using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class TutorialButtonManager : MonoBehaviour
{
    public int tutorialIndex;
    public DynamicButtonIcon dynamicButtonIcon;

    private void OnEnable()
    {
       // Debug.Log("Assignment succeeded");
       switch(tutorialIndex){
            case 1:
                if (CalibrationBindingAgent.Instance != null)
                    CalibrationBindingAgent.Instance.tutorialText1 = dynamicButtonIcon;
                break;
            case 2:
                if (CalibrationBindingAgent.Instance != null)
                    CalibrationBindingAgent.Instance.tutorialText2 = dynamicButtonIcon;
                break;
            case 3:
                if (CalibrationBindingAgent.Instance != null)
                    CalibrationBindingAgent.Instance.tutorialText3 = dynamicButtonIcon;
                break;
            default:
                break;

        }
      
       


    }
    

}
