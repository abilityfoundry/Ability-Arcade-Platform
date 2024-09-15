using System;
using System.Collections;
using System.Collections.Generic;
using Unity.VisualScripting;
using UnityEditor;
using UnityEngine;
using UnityEngine.ProBuilder.MeshOperations;
using UnityEngine.SceneManagement;

public class SceneTransationManager : MonoBehaviour
{
    public static SceneTransationManager Instance;
    public FadeScreenManager fadeScreen;

    void Awake()
    {
        // Ensure only one instance of the SceneTransationManager exists
        if (Instance != null)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        DontDestroyOnLoad(gameObject);
    }

    // Load scene by name with fade transition
    public void LoadSceneByName(string scene)
    {
        StartCoroutine(GoToSceneRoutine(scene));
    }

    // Load scene by index with fade transition
    public void GoToSceneIndex(int sceneIndex)
    {
        DynamicInputManager.firstPress = true;
        DynamicInputManager.isGameMode = false;
        GameManager.RecenterButtonBuffers.Clear();
        StartCoroutine(GoToSceneRoutine(sceneIndex));
    }

    // Load scene by name with fade transition and update current playing scene
    public void GoToSceneName(string sceneName)
    {
        DynamicInputManager.firstPress = true;
        DynamicInputManager.isGameMode = false;
        GameManager.RecenterButtonBuffers.Clear();
        if (TCPServer.Instance != null) {
            TCPServer.Instance.CurrentPlaying = sceneName;
        }
     
        StartCoroutine(GoToSceneRoutine(sceneName));
    }

    // Fade transitions for various actions
    public void GoARSwitchFade()
    {
        StartCoroutine(ARSwitchFade());
    }

    public void GoQuitFade()
    {
        StartCoroutine(QuitFade());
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

    public void GoDesaturatedModeSwitch()
    {
        StartCoroutine(DesaturatedModeSwitch());
    }

    // Coroutine to handle scene transition by index
    IEnumerator GoToSceneRoutine(int sceneIndex)
    {
        fadeScreen.FadeOut();
        yield return new WaitForSeconds(fadeScreen.fadeDuration);
        Scene scene = SceneManager.GetSceneByBuildIndex(sceneIndex);
        if (TCPServer.Instance != null)
        {
            TCPServer.Instance.CurrentPlaying = scene.name;
            TCPServer.Instance.SendGameData();
            Debug.Log("CurrentPlaying" + TCPServer.Instance.CurrentPlaying);
        }
        // TCPServer.Instance.gameObject.GetComponent<WebRTCStreamer>().StartOfferProcess();
        
        SceneManager.LoadScene(sceneIndex);
    }

    // Coroutine to handle scene transition by name
    IEnumerator GoToSceneRoutine(string sceneName)
    {
        fadeScreen.FadeOut();
        yield return new WaitForSeconds(fadeScreen.fadeDuration);
        if (TCPServer.Instance != null) {
            TCPServer.Instance.CurrentPlaying = sceneName;
            TCPServer.Instance.SendGameData();
            Debug.Log("CurrentPlaying" + TCPServer.Instance.CurrentPlaying);
        }
     
       // TCPServer.Instance.gameObject.GetComponent<WebRTCStreamer>().StartOfferProcess();
   
        SceneManager.LoadScene(sceneName);
        
    }

    // Music game specific scene transitions
    IEnumerator MusicGameGoNextLevel()
    {
        fadeScreen.FadeOut();
        yield return new WaitForSeconds(fadeScreen.fadeDuration);
        MusicManager.Instance.LoadNextLevel();
        fadeScreen.FadeIn();
    }

    public IEnumerator MusicGameGoToLevel(int level, int index)
    {
        fadeScreen.FadeOut();
        yield return new WaitForSeconds(fadeScreen.fadeDuration);
        if (level == 1)
        {
            MusicManager.Instance.LoadLevelOne();
        }
        else if (level == 2)
        {
            MusicManager.Instance.LoadLevelTwo(index);
        }
        else if (level == 3)
        {
            MusicManager.Instance.LoadLevelThree(index);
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

    // Flower game specific scene transitions
    IEnumerator FlowerGameGoNextLevel()
    {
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

    // AR switch with fade transition
    IEnumerator ARSwitchFade()
    {
        fadeScreen.FadeOut();
        yield return new WaitForSeconds(fadeScreen.fadeDuration);
        SceneObjectsManager.Instance.ARSwitcher();
        fadeScreen.FadeIn();
    }

    // Quit application with fade transition
    IEnumerator QuitFade()
    {
        fadeScreen.FadeOut();
        yield return new WaitForSeconds(fadeScreen.fadeDuration);
        Application.Quit();
    }

    // View adjustments with fade transitions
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

    // General fade transition with custom action
    public IEnumerator TransitionWithFade(Action action)
    {
        Debug.Log("Executing action before FadeOut");
        fadeScreen.FadeOut();
        yield return new WaitForSeconds(fadeScreen.fadeDuration);

        action.Invoke();

        fadeScreen.FadeIn();
    }
}
