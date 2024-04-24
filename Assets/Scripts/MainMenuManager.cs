using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class MainMenuManager : MonoBehaviour
{
    public AudioClip backgroundMusic;// Start is called before the first frame update
    void Awake()
    {
        
        GameManager.instance.SwitchBackgroundMusic(backgroundMusic, 2f);
       
    }
    private void Start()
    {
        GameManager.AddOffset();
    }

}
