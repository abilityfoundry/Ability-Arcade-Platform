using System.Collections;
using System.Collections.Generic;
using UnityEngine;



public class MainMenuManager : MonoBehaviour
{
    public AudioClip backgroundMusic;          
       

    void Awake()
    {
       
        GameManager.instance.SwitchBackgroundMusic(backgroundMusic, 2f);
        DynamicInputManager.currentGameInputMode = DynamicInputManager.GameInputMode.None;
    }

    private void Start()
    {
        GameManager.AddOffset();
    }

    public void GoToScene(string SceneName)
    {
        SceneTransationManager.Instance.LoadSceneByName(SceneName);
    }

    public void GoARVR()
    {
        SceneTransationManager.Instance.GoARSwitchFade();
    }

   
}
