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
      
        if (Instance != null)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        DontDestroyOnLoad(gameObject);

      
    
    }

   

    public void LoadSceneByName(string scene)
    {
        
            
            StartCoroutine(GoToSceneRoutine(scene));
        
       
          
        
    }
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
        StartCoroutine(GoToSceneRoutine(sceneName));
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

    IEnumerator GoToSceneRoutine(string sceneName)
    {

        fadeScreen.FadeOut();
        yield return new WaitForSeconds(fadeScreen.fadeDuration);
        SceneManager.LoadScene(sceneName);
        Debug.Log("通过名字进入" + sceneName);
    }

   

    IEnumerator MusicGameGoNextLevel()
    {

        fadeScreen.FadeOut();
        yield return new WaitForSeconds(fadeScreen.fadeDuration);
        MusicManager.Instance.LoadNextLevel();
        fadeScreen.FadeIn();
    }
    public IEnumerator MusicGameGoToLevel(int level,int index)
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

    public IEnumerator TransitionWithFade(Action action)  
    {
        Debug.Log("执行指令前FadeOut");
        fadeScreen.FadeOut();
        yield return new WaitForSeconds(fadeScreen.fadeDuration);

        action.Invoke();

        //yield return null; // 保证场景加载完成后再执行FadeIn
        fadeScreen.FadeIn();
       
    }
}
