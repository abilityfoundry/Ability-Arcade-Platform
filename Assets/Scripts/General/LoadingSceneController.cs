using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using System.Collections.Generic;
using UnityEngine.UIElements;

public class LoadingSceneController : MonoBehaviour
{
    
    public List<string> MainMenuScenes;
    void Start()
    {
            if (!SceneTransationManager.Instance)
            {
                StartCoroutine(StartGame());
            }
            else
            {
                StartCoroutine(LoadSceneWithProgress());
            }
    }

    IEnumerator LoadSceneWithProgress()
    {
        
        string targetScene = SceneTransationManager.Instance.targetSceneName;


        if (targetScene == "Main Menu")
        {
            if (MainMenuScenes != null && MainMenuScenes.Count > 0)
            {
                targetScene = MainMenuScenes[Random.Range(0, MainMenuScenes.Count)];
                Debug.Log($"Randomly selected Main Menu scene: {targetScene}");
            }
            else
            {
                Debug.LogError("MainMenuScenes list is empty or not assigned!");
                yield break;
            }
        }

        AsyncOperation operation = SceneManager.LoadSceneAsync(targetScene);
        operation.allowSceneActivation = false;
        while (!operation.isDone)
        {
            float progress = Mathf.Clamp01(operation.progress / 0.9f);
            
            if (operation.progress >= 0.9f)
            {
                operation.allowSceneActivation = true;
            }
            yield return null;
        }

    }
    IEnumerator StartGame(){
        AsyncOperation operation = SceneManager.LoadSceneAsync("Calibration");
        operation.allowSceneActivation = false;
        while (!operation.isDone)
        {
            float progress = Mathf.Clamp01(operation.progress / 0.9f);
            
            if (operation.progress >= 0.9f)
            {
                operation.allowSceneActivation = true;
            }
            yield return null;
        }


    }

}
