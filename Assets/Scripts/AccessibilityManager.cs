using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class AccessibilityManager : MonoBehaviour
{
  //  public AudioClip backgroundMusic;// Start is called before the first frame update
    void Start()
    {

    //    GameManager.instance.SwitchBackgroundMusic(backgroundMusic, 2f);
        GameManager.AddOffset();
    }

}
