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
   
  
   
    // Navigation is owned by GameplayInput / MainMenuUI after the checkmark
    // hold. Only stop the animator so the tick stays on the last frame.
    var anim = GetComponent<Animator>();
    if (anim) anim.enabled = false;
}

}
