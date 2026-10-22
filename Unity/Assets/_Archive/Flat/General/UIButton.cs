using UnityEngine;
using UnityEngine.UI;

public class UIButton : BaseButton
{
    public GameObject GameIcon;
    public GameObject xROrigin;
    public Color OptionalHighlightColor, defaultColor;
    public bool hasHighlightedColor;

    private void Awake()
    {
        if (transform.Find("HoldIndicator"))
        {
            HoldIndicator = transform.Find("HoldIndicator").gameObject;
        }
        if (HoldIndicator)
        {
            progressCircle = HoldIndicator.GetComponent<Image>();
        }
        if (ButtonParent == null && transform.parent != null)
        {
            ButtonParent = transform.parent.gameObject;
        }
        originalScale = transform.localScale;
        var rect = GetComponent<RectTransform>();
        if (rect != null)
        {
            initialPosition = rect.anchoredPosition;
        }
        if (hasHighlightedColor && img != null)
        {
            defaultColor = img.color;
        }
    }

    public override void Highlighted()
    {
        transform.localScale = originalScale * scaleMultiplier;
        if (hasHighlightedColor && img != null)
        {
            img.color = OptionalHighlightColor;
        }
    }

    public override void DeHighlighted()
    {
        transform.localScale = originalScale;
        if (hasHighlightedColor && img != null)
        {
            img.color = defaultColor;
        }
    }

    public void ChangeScene(string scene)
    {
        if (SceneTransationManager.Instance != null)
        {
            SceneTransationManager.Instance.LoadSceneByName(scene);
        }
    }

    public void ReturnBack() { }

    public void ACCBrowseChildren() { }

    public void ACCReturnBack() { }

    public void QuitFromMusicGame()
    {
        InputProfile.currentGameInputMode = InputProfile.GameInputMode.None;
        if (SceneTransationManager.Instance != null)
        {
            SceneTransationManager.Instance.LoadSceneByName("Main Menu");
        }
    }

    public void ReloadScene()
    {
        if (SceneTransationManager.Instance != null)
        {
            SceneTransationManager.Instance.LoadSceneByName(
                UnityEngine.SceneManagement.SceneManager.GetActiveScene().name);
        }
    }

    public void NarratorButton() { }

    public void Recenter() { }

    public void ContrastSwitch() { }

    public void CheckTutorialMoveFinished() { }

    public void ARVRSwitch() { }

    public void RaiseView() { }
}
