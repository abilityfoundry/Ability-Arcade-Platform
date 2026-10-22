using System.Collections;
using UnityEngine;
using UnityEngine.UI;

public class TutorialProgressBar : MonoBehaviour
{
    public Image progressBarFill;
    public int currentStep = 1;
    public int totalSteps = 9;
    public float transitionSpeed = 5f; 

    private Coroutine progressCoroutine; 
    void Start()
    {
        UpdateProgress();
    }

    public void SetCurrentStep(int step)
    {
        currentStep = Mathf.Clamp(step, 1, totalSteps);
        UpdateProgress();
    }

    public void SetTotalSteps(int steps)
    {
        totalSteps = Mathf.Max(steps, 1);
        UpdateProgress();
    }

    void UpdateProgress()
    {
        float targetProgress = (float)currentStep / totalSteps;
        if (progressCoroutine != null)
        {
            StopCoroutine(progressCoroutine); 
        }
        progressCoroutine = StartCoroutine(SmoothProgressBarFill(targetProgress));
    }

    IEnumerator SmoothProgressBarFill(float targetFillAmount)
    {
        while (Mathf.Abs(progressBarFill.fillAmount - targetFillAmount) > 0.01f) 
        {
            progressBarFill.fillAmount = Mathf.Lerp(
                progressBarFill.fillAmount,
                targetFillAmount,
                Time.deltaTime * transitionSpeed
            );
            yield return null; 
        }
        progressBarFill.fillAmount = targetFillAmount; 
    }
}
