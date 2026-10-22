using UnityEngine;
using TMPro;

public class TutorialManager : MonoBehaviour
{
    public TutorialProgressBar progressBar;
    public TextMeshProUGUI progressText;

    void Start()
    {
        progressBar.SetTotalSteps(9);
        progressBar.SetCurrentStep(1);
        RefreshProgress();
        XogoLocale.Changed += RefreshProgress;
    }

    private void OnDestroy()
    {
        XogoLocale.Changed -= RefreshProgress;
    }

    public void NextStep()
    {
        int currentStep = progressBar.currentStep;
        progressBar.SetCurrentStep(currentStep + 1);
        RefreshProgress();
    }

    public void SetCurrentStep(int step)
    {
        if (progressBar == null)
        {
            return;
        }
        progressBar.SetCurrentStep(step);
        RefreshProgress();
    }

    private void RefreshProgress()
    {
        if (progressText != null && progressBar != null)
        {
            progressText.text = XogoCopy.Format(
                XogoCopy.Key.Step, progressBar.currentStep, progressBar.totalSteps);
        }
    }

    public void PreviousStep()
    {
        int currentStep = progressBar.currentStep;
        progressBar.SetCurrentStep(currentStep - 1);
        RefreshProgress();
    }

    public void FinalStep()
    {
        progressBar.totalSteps = progressBar.currentStep + 1;
    }
}
