using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;
using UnityEngine.ResourceManagement.ResourceProviders;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class SceneTransationManager : MonoBehaviour
{
    public static SceneTransationManager Instance;
    public FadeScreenManager fadeScreen;
    public string loadingSceneName = "LoadingScene";
    public string targetSceneName;
    private FadeScreenManager overlayFade;
    private FlatGameLoadingOverlay flatLoadingOverlay;
    private bool flatContentLoading;
    private MainMenuUI blockedFlatMenu;
    private MenuInputRouter blockedFlatRouter;
    private string lastFlatLoadingScene;
    private Sprite lastFlatLoadingIcon;
    private string lastFlatLoadingTitle;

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
        LoadSceneByName(sceneName, null, null);
    }

    public void LoadSceneByName(string sceneName, Sprite loadingIcon, string loadingTitle)
    {
        if (XogoShell.IsFlat && flatContentLoading)
        {
            return;
        }

        GameplayAnalytics.OnWillLeaveScene();
        string resolved = XogoShell.ResolveSceneName(sceneName);
        if (XogoShell.IsFlat)
        {
            if (!SceneLookup.IsFlatSceneAvailable(resolved))
            {
                Debug.LogError(
                    $"{nameof(SceneTransationManager)}: Flat refused '{sceneName}' " +
                    $"(resolved '{resolved}'). That scene is not a Flat port.", this);
                return;
            }

            if (FlatGameContent.IsStagedScene(resolved) && !SceneLookup.IsFlatSceneInBuild(resolved))
            {
                ResolveFlatLoadingPresentation(resolved, ref loadingIcon, ref loadingTitle);
                StartCoroutine(LoadStagedFlatScene(resolved, loadingIcon, loadingTitle));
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

    private IEnumerator LoadStagedFlatScene(string sceneName, Sprite loadingIcon, string loadingTitle)
    {
        flatContentLoading = true;
        BeginFlatLoadingInputLock();
        FlatGameLoadingOverlay overlay = EnsureFlatLoadingOverlay();
        overlay.Show(
            sceneName,
            loadingIcon,
            loadingTitle,
            XogoCopy.Get(XogoCopy.Key.LoadingPreparing),
            0f);

        AsyncOperationHandle<long> sizeHandle = default;
        Exception startException = null;
        try
        {
            sizeHandle = Addressables.GetDownloadSizeAsync(sceneName);
        }
        catch (Exception exception)
        {
            startException = exception;
        }

        if (startException != null)
        {
            yield return FlatLoadFailed(sceneName, startException);
            yield break;
        }

        yield return sizeHandle;
        if (sizeHandle.Status != AsyncOperationStatus.Succeeded)
        {
            Exception exception = sizeHandle.OperationException;
            Addressables.Release(sizeHandle);
            yield return FlatLoadFailed(sceneName, exception);
            yield break;
        }

        bool needsDownload = sizeHandle.Result > 0;
        Addressables.Release(sizeHandle);

        // One request does both jobs. Downloading the bundle first and loading the
        // scene afterwards fetches it twice: the browser has not finished writing
        // the first copy into its cache when the second request starts.
        string downloadingText = XogoCopy.Get(XogoCopy.Key.LoadingDownloading);
        string startingText = XogoCopy.Get(XogoCopy.Key.LoadingStarting);
        overlay.Set(needsDownload ? downloadingText : startingText, needsDownload ? 0.05f : 0.82f);

        AsyncOperationHandle<SceneInstance> sceneHandle = default;
        startException = null;
        try
        {
            sceneHandle = Addressables.LoadSceneAsync(sceneName, LoadSceneMode.Single, false);
        }
        catch (Exception exception)
        {
            startException = exception;
        }

        if (startException != null)
        {
            yield return FlatLoadFailed(sceneName, startException);
            yield break;
        }

        while (!sceneHandle.IsDone)
        {
            DownloadStatus status = sceneHandle.GetDownloadStatus();
            if (needsDownload && status.TotalBytes > 0 && status.DownloadedBytes < status.TotalBytes)
            {
                overlay.Set(
                    downloadingText,
                    Mathf.Lerp(0.05f, 0.8f, (float)status.DownloadedBytes / status.TotalBytes));
            }
            else
            {
                overlay.Set(
                    startingText,
                    Mathf.Lerp(0.82f, 0.98f, sceneHandle.PercentComplete));
            }
            yield return null;
        }

        if (sceneHandle.Status != AsyncOperationStatus.Succeeded)
        {
            Exception exception = sceneHandle.OperationException;
            Addressables.Release(sceneHandle);
            yield return FlatLoadFailed(sceneName, exception);
            yield break;
        }

        AsyncOperation activation = sceneHandle.Result.ActivateAsync();
        while (!activation.isDone)
        {
            yield return null;
        }

        overlay.Set(XogoCopy.Get(XogoCopy.Key.LoadingStarting), 1f);
        yield return null;
        overlay.Hide();
        EndFlatLoadingInputLock(false);
        flatContentLoading = false;
    }

    private IEnumerator FlatLoadFailed(string sceneName, Exception exception)
    {
        Debug.LogError(
            $"{nameof(SceneTransationManager)}: Could not load staged Flat scene '{sceneName}'.\n{exception}",
            this);
        EnsureFlatLoadingOverlay().ShowError(XogoCopy.Get(XogoCopy.Key.LoadingFailed));
        yield return new WaitForSecondsRealtime(2f);
        flatLoadingOverlay.Hide();
        EndFlatLoadingInputLock(true);
        flatContentLoading = false;
    }

    private void ResolveFlatLoadingPresentation(string sceneName, ref Sprite icon, ref string title)
    {
        if (icon != null)
        {
            lastFlatLoadingScene = sceneName;
            lastFlatLoadingIcon = icon;
            lastFlatLoadingTitle = title;
        }
        else if (string.Equals(lastFlatLoadingScene, sceneName, StringComparison.OrdinalIgnoreCase))
        {
            icon = lastFlatLoadingIcon;
            if (string.IsNullOrWhiteSpace(title))
            {
                title = lastFlatLoadingTitle;
            }
        }

        if (string.IsNullOrWhiteSpace(title))
        {
            title = FlatGameContent.DisplayName(sceneName);
        }
    }

    private void BeginFlatLoadingInputLock()
    {
        blockedFlatMenu = FindFirstObjectByType<MainMenuUI>();
        blockedFlatRouter = FindFirstObjectByType<MenuInputRouter>();

        // The menu polls the mouse directly and subscribes to router events, so a
        // raycast-blocking Canvas alone cannot stop background navigation.
        if (blockedFlatMenu != null)
        {
            blockedFlatMenu.enabled = false;
        }
        if (blockedFlatRouter != null)
        {
            blockedFlatRouter.enabled = false;
        }
    }

    private void EndFlatLoadingInputLock(bool restoreMenu)
    {
        if (restoreMenu)
        {
            // Router first: MainMenuUI can subscribe after its input source has
            // reset all held/tap state, so a loading-screen press cannot leak out.
            if (blockedFlatRouter != null)
            {
                blockedFlatRouter.enabled = true;
            }
            if (blockedFlatMenu != null)
            {
                blockedFlatMenu.enabled = true;
            }
        }

        blockedFlatMenu = null;
        blockedFlatRouter = null;
    }

    private FlatGameLoadingOverlay EnsureFlatLoadingOverlay()
    {
        if (flatLoadingOverlay == null)
        {
            flatLoadingOverlay = FlatGameLoadingOverlay.Create();
        }

        return flatLoadingOverlay;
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
