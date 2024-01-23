using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class TurotialManager : MonoBehaviour
{
    public int tutorialIndex;

    private void Update()
    {

        switch (tutorialIndex){
            case 1:
                this.GetComponent<UIButton>().txt.text = DynamicInputManager.tutorialText1;
                break;
            case 2:
                this.GetComponent<UIButton>().txt.text = DynamicInputManager.tutorialText2;
                break;
            case 3:
                this.GetComponent<UIButton>().txt.text = DynamicInputManager.tutorialText3;
                break;
            default:
                break;

        }
            
    }

}
