using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class SceneTransationManager : MonoBehaviour
{
    public static SceneTransationManager Instance;
    public FadeScreenManager fadeScreen;
    public string loadingSceneName = "LoadingScene";
    public string targetSceneName;
    private FadeScreenManager overlayFade;

    public static SceneTransationManager Ensure()
    {
        if (Instance != null)
        {
            return Instance;
        }

        var go = new GameObject("Transation Manager");
        DontDestroyOnLoad(go);
        return go.AddComponent<SceneTransationManager>();
    }

    void Awake()
    {
      
        if (Instance != null)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        DontDestroyOnLoad(gameObject);
    }


   
    public void LoadSceneByName(string sceneName)
    {
        GameplayAnalytics.OnWillLeaveScene();
        string resolved = XogoShell.ResolveSceneName(sceneName);
        if (XogoShell.IsFlat)
        {
            if (!SceneLookup.IsFlatSceneInBuild(resolved))
            {
                Debug.LogError(
                    $"{nameof(SceneTransationManager)}: Flat refused '{sceneName}' " +
                    $"(resolved '{resolved}'). That scene is not a Flat port.", this);
                return;
            }
            StartCoroutine(LoadDirect(resolved));
            return;
        }
        targetSceneName = resolved;
        StartCoroutine(LoadingSceneRoutine(resolved));
    }

    private IEnumerator LoadDirect(string sceneName)
    {
        FadeScreenManager fade = EnsureOverlayFade();
        if (fade != null)
        {
            fade.FadeOut();
            yield return new WaitForSeconds(fade.fadeDuration);
        }
        SceneManager.LoadScene(sceneName);
        yield return null;
        fade?.FadeIn();
    }

    private FadeScreenManager EnsureOverlayFade()
    {
        if (overlayFade != null && overlayFade.fadeScreenCanvasGroup != null)
        {
            return overlayFade;
        }

        var go = new GameObject("Fade Overlay");
        DontDestroyOnLoad(go);

        var canvas = go.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = short.MaxValue;

        var group = go.AddComponent<CanvasGroup>();
        group.alpha = 0f;
        group.blocksRaycasts = false;
        group.interactable = false;

        var black = new GameObject("Black");
        black.transform.SetParent(go.transform, false);
        var rt = black.AddComponent<RectTransform>();
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
        var image = black.AddComponent<Image>();
        image.color = Color.black;
        image.raycastTarget = false;

        overlayFade = go.AddComponent<FadeScreenManager>();
        overlayFade.fadeScreenCanvasGroup = group;
        overlayFade.fadeOnStart = false;
        overlayFade.fadeDuration = 0.6f;
        return overlayFade;
    }

    public void LoadSceneByIndex(int sceneIndex)
    {
        GameplayAnalytics.OnWillLeaveScene();
        targetSceneName = SceneUtility.GetScenePathByBuildIndex(sceneIndex); // Save target scene name
        StartCoroutine(LoadingSceneRoutine(targetSceneName));
    }
    public void LoadTargetScene()
    {
        if (string.IsNullOrEmpty(targetSceneName))
        {
            Debug.LogError("Target scene name is not set!");
            return;
        }

        StartCoroutine(LoadSceneAsync(targetSceneName));
    }

    private IEnumerator LoadSceneAsync(string sceneName)
    {
        fadeScreen.FadeOut();
        yield return new WaitForSeconds(fadeScreen.fadeDuration);

        AsyncOperation operation = SceneManager.LoadSceneAsync(sceneName);
        operation.allowSceneActivation = false;

        while (!operation.isDone)
        {
            if (operation.progress >= 0.9f)
            {
                operation.allowSceneActivation = true;
            }
            yield return null;
        }
    }

    IEnumerator LoadingSceneRoutine(string scnenName)
    {
        fadeScreen.FadeOut();
        yield return new WaitForSeconds(fadeScreen.fadeDuration);

#if !UNITY_WEBGL || UNITY_EDITOR
        if (TCPServer.Instance != null)
        {
            TCPServer.Instance.CurrentPlaying = scnenName;
            TCPServer.Instance.SendGameData();
            Debug.Log("CurrentPlaying" + TCPServer.Instance.CurrentPlaying);
        }
#endif


        SceneManager.LoadScene(loadingSceneName);
    }

    
    /*
    public void GoToSceneIndex(int sceneIndex)
    {
        GameManager.RecenterButtonBuffers.Clear();
        StartCoroutine(GoToSceneRoutine(sceneIndex));
    }
    /*
   
    public void GoToSceneName(string sceneName)
    {
        GameManager.RecenterButtonBuffers.Clear();
#if !UNITY_WEBGL || UNITY_EDITOR
        if (TCPServer.Instance != null) {
            TCPServer.Instance.CurrentPlaying = sceneName;
        }
#endif
     
        StartCoroutine(GoToSceneRoutine(sceneName));
    }
    */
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
        // Flat: the XR Origin FadeScreen is a world-space canvas on the headset
        // camera. After FadeOut it can stay black through in-scene level changes
        // (Next Level). Use the same screen-space overlay LoadDirect already uses.
        FadeScreenManager fade = XogoShell.IsFlat ? EnsureOverlayFade() : fadeScreen;
        if (fade == null)
        {
            action?.Invoke();
            yield break;
        }

        fade.FadeOut();
        yield return new WaitForSeconds(fade.fadeDuration);

        try
        {
            action?.Invoke();
        }
        finally
        {
            fade.FadeIn();
        }
    }
}
