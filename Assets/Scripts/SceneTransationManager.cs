using System.Collections;
using System.Collections.Generic;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.SceneManagement;
public class SceneTransationManager : MonoBehaviour
{
    public FadeScreenManager fadeScreen;
  
    
    public void GoToSceneIndex(int sceneIndex) {
        DynamicInputManager.firstPress = true;
        DynamicInputManager.isGameMode = false;
        GameManager.RecenterButtonBuffers.Clear();
        StartCoroutine(GoToSceneRoutine(sceneIndex));
           
            

    }
    public void GoToSceneName(string sceneName)
    {
        DynamicInputManager.firstPress = true;
        DynamicInputManager.isGameMode = false;
        GameManager.RecenterButtonBuffers.Clear();
        StartCoroutine(GoToSceneNameRoutine(sceneName));
    }

    public void MusicGameNextLevel()
    {

        StartCoroutine(MusicGameGoNextLevel());
    }

    public void MusicGameRestartLevel()
    {

        StartCoroutine(MusicGameGoRestartLevel());
    }
    public void FlowerGameNextLevel()
    {

        StartCoroutine(FlowerGameGoNextLevel());
    }
    public void FlowerGameLevel(int index)
    {

        StartCoroutine(FlowerGameGoLevel(index));
    }
    public void FlowerGameRestarLevel()
    {

        StartCoroutine(FlowerGameRestartLevel());
    }

    public void GoARSwitchFade()
    {

        StartCoroutine(ARSwitchFade());
    }
    public void GoQuitFade()
    {

        StartCoroutine(QuitFade());
    }

    public void MusicGameGoLevel(int index)
    {

        StartCoroutine(MusicGameGoToLevel(index));
    }
    public void GoRaiseView()
    {

        StartCoroutine(RaiseView());
    }

    public void GoLowerView()
    {

        StartCoroutine(LowerView());
    }
    public void GoZoomIn()
    {

        StartCoroutine(ZoomIn());
    }

    public void GoZoomOut()
    {

        StartCoroutine(ZoomOut());
    }
    public void GoDesaturatedModeSwitch() {

        StartCoroutine(DesaturatedModeSwitch());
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


    IEnumerator MusicGameGoNextLevel()
    {

        fadeScreen.FadeOut();
        yield return new WaitForSeconds(fadeScreen.fadeDuration);
        MusicManager.Instance.GoNextLevel();
        fadeScreen.FadeIn();
    }
    IEnumerator MusicGameGoToLevel(int index)
    {

        fadeScreen.FadeOut();
        yield return new WaitForSeconds(fadeScreen.fadeDuration);
        if (index == 1)
        {
            MusicManager.Instance.LoadLevelOne();
        }
        else if (index == 2)
        {
            MusicManager.Instance.LoadLevelTwo(Random.Range(0, 2));
        }
        else if (index == 3)
        {
            MusicManager.Instance.LoadLevelThree(Random.Range(0, 2));
        }
      
        fadeScreen.FadeIn();
    }
    IEnumerator MusicGameGoRestartLevel()
    {

        fadeScreen.FadeOut();
        yield return new WaitForSeconds(fadeScreen.fadeDuration);
        MusicManager.Instance.RestartLevel();
        fadeScreen.FadeIn();
    }
    IEnumerator FlowerGameGoNextLevel() {
        fadeScreen.FadeOut();
        yield return new WaitForSeconds(fadeScreen.fadeDuration);
        FlowerGameManager.Instance.NextLevel();
        fadeScreen.FadeIn();

    }

    IEnumerator FlowerGameGoLevel(int index)
    {
        fadeScreen.FadeOut();
        yield return new WaitForSeconds(fadeScreen.fadeDuration);
        FlowerGameManager.Instance.GoLevel(index);
        fadeScreen.FadeIn();

    }

    IEnumerator FlowerGameRestartLevel()
    {
        fadeScreen.FadeOut();
        yield return new WaitForSeconds(fadeScreen.fadeDuration);
        FlowerGameManager.Instance.GoLevel(FlowerGameManager.Instance.currentLevelIndex);
        fadeScreen.FadeIn();

    }
    IEnumerator ARSwitchFade()
    {

        fadeScreen.FadeOut();
        yield return new WaitForSeconds(fadeScreen.fadeDuration);
        SceneObjectsManager.Instance.ARSwitcher();
        fadeScreen.FadeIn();
    }

    IEnumerator QuitFade()
    {

        fadeScreen.FadeOut();
        yield return new WaitForSeconds(fadeScreen.fadeDuration);
        Application.Quit();
       // fadeScreen.FadeIn();
    }
    IEnumerator RaiseView()
    {

        fadeScreen.FadeOut();
        yield return new WaitForSeconds(fadeScreen.fadeDuration);
        GameManager.RaiseView();
        fadeScreen.FadeIn();
    }

    IEnumerator LowerView()
    {

        fadeScreen.FadeOut();
        yield return new WaitForSeconds(fadeScreen.fadeDuration);
        GameManager.LowerView();
        fadeScreen.FadeIn();
    }
    IEnumerator ZoomIn()
    {

        fadeScreen.FadeOut();
        yield return new WaitForSeconds(fadeScreen.fadeDuration);
        GameManager.ZoomIn();
        fadeScreen.FadeIn();
    }

    IEnumerator ZoomOut()
    {

        fadeScreen.FadeOut();
        yield return new WaitForSeconds(fadeScreen.fadeDuration);
        GameManager.ZoomOut();
        fadeScreen.FadeIn();
    }

    IEnumerator ColorEnhanceModeSwitch()
    {

        fadeScreen.FadeOut();
        yield return new WaitForSeconds(fadeScreen.fadeDuration);
        GameManager.instance.isColorEnhencedMode = !GameManager.instance.isColorEnhencedMode;
        fadeScreen.FadeIn();
    }
    IEnumerator DesaturatedModeSwitch()
    {

        fadeScreen.FadeOut();
        yield return new WaitForSeconds(fadeScreen.fadeDuration);
        GameManager.DesaturateSwitch();
        fadeScreen.FadeIn();
    }
}
