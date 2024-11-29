using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class AnimationFinish : MonoBehaviour
{
    public GameObject fatherButton;

    public void ClickButton() {
//        Debug.Log("动画完成");
        fatherButton.GetComponent<Button>().onClick.Invoke();
        if (fatherButton.GetComponent<BaseButton>())
        {
            if (fatherButton.GetComponent<UIButton>()) {
                fatherButton.GetComponent<UIButton>().DeHighlighted();
            }
           
        }
       
        this.GetComponent<Animator>().enabled = false;
    }
}
