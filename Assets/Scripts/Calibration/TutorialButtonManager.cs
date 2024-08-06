using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class TutorialButtonManager : MonoBehaviour
{
    public int tutorialIndex;
    public DynamicButtonIcon dynamicButtonIcon;

    private void OnEnable()
    {
       // Debug.Log("赋值成功");
       switch(tutorialIndex){
            case 1:
                DynamicInputManager.instance.tutorialText1 = dynamicButtonIcon;
                break;
            case 2:
                DynamicInputManager.instance.tutorialText2 = dynamicButtonIcon;
                break;
            case 3:
                DynamicInputManager.instance.tutorialText3 = dynamicButtonIcon;
                break;
            default:
                break;

        }
      
       


    }
    

}
