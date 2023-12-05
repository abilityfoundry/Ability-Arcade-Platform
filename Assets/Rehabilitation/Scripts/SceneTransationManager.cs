using System.Collections;
using System.Collections.Generic;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.SceneManagement;
public class SceneTransationManager : MonoBehaviour
{
    public FadeScreen fadeScreen;
  
    
    public void GoToScene(int sceneIndex) {
        DynamicInputManager.firstPress = true;
        StartCoroutine(GoToSceneRoutine(sceneIndex));
           
            

    }
    public void GoToSceneName(string sceneName)
    {
        DynamicInputManager.firstPress = true;
        StartCoroutine(GoToSceneNameRoutine(sceneName));



    }
    IEnumerator GoToSceneRoutine(int sceneIndex)
    {
        
        fadeScreen.FadeOut();
        yield return new WaitForSeconds(fadeScreen.fadeDuration);
        SceneManager.LoadScene(sceneIndex);
    }

    IEnumerator GoToSceneNameRoutine(string sceneName)
    {

        fadeScreen.FadeOut();
        yield return new WaitForSeconds(fadeScreen.fadeDuration);
        SceneManager.LoadScene(sceneName);
    }



}
