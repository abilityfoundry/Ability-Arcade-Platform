using UnityEngine;
using TMPro;
public class TutorialManager : MonoBehaviour
{
    public TutorialProgressBar progressBar;
    public TextMeshProUGUI progressText;
    void Start()
    {
        // 初始化进度条，假设总共有9步
        progressBar.SetTotalSteps(9);
        progressBar.SetCurrentStep(1);
    }

    public void NextStep()
    {
        int currentStep = progressBar.currentStep;
        progressBar.SetCurrentStep(currentStep + 1);
        progressText.text = "Step " + progressBar.currentStep + "/"+ progressBar.totalSteps;
//        Debug.Log("当前步骤" + progressBar.currentStep);
    }

    public void PreviousStep()
    {
        int currentStep = progressBar.currentStep;
        progressBar.SetCurrentStep(currentStep - 1);
    }
    public void FinalStep() {

        progressBar.totalSteps = progressBar.currentStep + 1;


    }
}