using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

public class FadeScreenManager : MonoBehaviour
{
   public static bool DeferFadeOnStart = false;
   
    public CanvasGroup fadeScreenCanvasGroup;
    public float fadeDuration = 1f;
    public bool fadeOnStart = true;


    private void Start()
    {
        if (SceneTransationManager.Instance != null)
        {
            SceneTransationManager.Instance.fadeScreen = GetComponent<FadeScreenManager>();
        }
        Debug.Log($"[FadeScreen] Start | DeferFadeOnStart={DeferFadeOnStart} fadeOnStart={fadeOnStart} alpha={(fadeScreenCanvasGroup!=null?fadeScreenCanvasGroup.alpha:-1f)}");
        if (DeferFadeOnStart)
        {
            
            DeferFadeOnStart = false;
            Debug.Log("[FadeScreen] Deferred initial fade-in. Keeping black screen.");
            return;
        }
        if (fadeOnStart)
        {
            FadeIn();
        }
    }

    public void FadeIn()
    {
        Debug.Log("[FadeScreen] FadeIn requested");
        if (fadeScreenCanvasGroup == null)
        {
            return;
        }

        StopAllCoroutines();
        StartCoroutine(FadeRoutine(fadeScreenCanvasGroup.alpha, 0f));
    }

    public void FadeOut()
    {
        Debug.Log("[FadeScreen] FadeOut requested");
        if (fadeScreenCanvasGroup == null)
        {
            return;
        }

        StopAllCoroutines();
        if (!gameObject.activeInHierarchy)
        {
            gameObject.SetActive(true);
        }

        StartCoroutine(FadeRoutine(fadeScreenCanvasGroup.alpha, 1f));
    }

    public IEnumerator FadeRoutine(float alphaOut, float alphaIn)
    {
        if (fadeScreenCanvasGroup == null)
        {
            yield break;
        }

        float timer = 0f;
        while (timer <= fadeDuration)
        {
            timer += Time.deltaTime;
            fadeScreenCanvasGroup.alpha = Mathf.Lerp(alphaOut, alphaIn, timer / fadeDuration);
            yield return null;
        }
        fadeScreenCanvasGroup.alpha = alphaIn;
        Debug.Log($"[FadeScreen] FadeRoutine finished. alpha={alphaIn}");
    }
}

