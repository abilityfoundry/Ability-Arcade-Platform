using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

public class FadeScreenManager : MonoBehaviour
{
   
    public CanvasGroup fadeScreenCanvasGroup;
    public float fadeDuration = 1f;
    public bool fadeOnStart = true;


    private void Start()
    {
        SceneTransationManager.Instance.fadeScreen = this.GetComponent<FadeScreenManager>();
        if (fadeOnStart)
        {
            FadeIn();
        }
    }

    public void FadeIn()
    {
        StartCoroutine(FadeRoutine(1, 0));
    }

    public void FadeOut()
    {
        StartCoroutine(FadeRoutine(0, 1));
    }

    public IEnumerator FadeRoutine(float alphaOut, float alphaIn)
    {
        float timer = 0f;
        while (timer <= fadeDuration)
        {
            timer += Time.deltaTime;
            fadeScreenCanvasGroup.alpha = Mathf.Lerp(alphaOut, alphaIn, timer / fadeDuration);
            yield return null;
        }
        fadeScreenCanvasGroup.alpha = alphaIn;
    }
}

