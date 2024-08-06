using UnityEngine;
using UnityEngine.UI;

public class TutorialProgressBar : MonoBehaviour
{
    public Image progressBarFill;
    public int currentStep = 1;
    public int totalSteps = 9;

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
        float progress = (float)currentStep / totalSteps;
        progressBarFill.fillAmount = progress;
    }
}
