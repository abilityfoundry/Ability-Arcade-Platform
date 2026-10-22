using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

public class SceneTransationManager : MonoBehaviour
{
    public static SceneTransationManager Instance;
    public FadeScreenManager fadeScreen;
    public string loadingSceneName = "LoadingScene";
    public string targetSceneName;

    private void Awake()
    {
        Instance = this;
    }

    public void LoadSceneByName(string sceneName)
    {
        StartCoroutine(LoadDirect(ResolveSceneName(sceneName)));
    }

    public void LoadSceneByIndex(int sceneIndex)
    {
        StartCoroutine(LoadDirect(SceneManager.GetSceneByBuildIndex(sceneIndex).name));
    }

    public void GoARSwitchFade() { }

    public void GoRaiseView() { }

    private static string ResolveSceneName(string sceneName)
    {
        if (sceneName == "Main Menu")
        {
            return "MainMenu";
        }
        return sceneName;
    }

    private IEnumerator LoadDirect(string sceneName)
    {
        if (fadeScreen != null)
        {
            fadeScreen.FadeOut();
            yield return new WaitForSeconds(fadeScreen.fadeDuration);
        }
        SceneManager.LoadScene(sceneName);
    }
}
