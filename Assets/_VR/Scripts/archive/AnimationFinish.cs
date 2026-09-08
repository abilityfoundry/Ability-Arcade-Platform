using UnityEngine;
using UnityEngine.UI;

public class AnimationFinish : MonoBehaviour
{
    [Tooltip("If left empty, will autodetect the Button in parents")]
    public GameObject fatherButton;

    private void Awake()
    {
       
        if (fatherButton == null)
        {
            var btn = GetComponentInParent<Button>();
            if (btn != null) fatherButton = btn.gameObject;
        }
    }


    public void ClickButton()
{
   
  
   
    var baseBtn = fatherButton.GetComponent<BaseButton>();
    if (baseBtn != null)
    {
        baseBtn.GoConfirm();          
    }

    
    var anim = GetComponent<Animator>();
    if (anim) anim.enabled = false;
}

}
