using UnityEngine;

public class DynamicTutorialManager : MonoBehaviour
{
    public DynamicButtonIcon TutorialText;

    private void Start()
    {
        TutorialText = GetComponent<DynamicButtonIcon>();
        UpdateTutorialText();
    }

    private void OnEnable()
    {
        XogoLocale.Changed += UpdateTutorialText;
    }

    private void OnDisable()
    {
        XogoLocale.Changed -= UpdateTutorialText;
    }

    public void UpdateTutorialText()
    {
        if (TutorialText == null)
        {
            TutorialText = GetComponent<DynamicButtonIcon>();
        }
        if (TutorialText == null)
        {
            return;
        }
        Debug.Log("Update Tutorial Icon"+ InputProfile.Mode);
        if (FlowerGameManager.Instance)
        {
            if (FlowerGameManager.Instance.Cloud.GetComponent<CloudMovement>().canMove)
            {
                switch (InputProfile.Mode)
                {
                    case BindingCalibrator.InputMode.Uninitialized:
                        break;
                    case BindingCalibrator.InputMode.DualButtonLite:
                        SetParts(XogoCopy.Key.CloudClickPrefix, XogoCopy.Key.CloudSuffix, true);
                        break;
                    default:
                        SetParts(XogoCopy.Key.CloudPressPrefix, XogoCopy.Key.CloudSuffix, true);
                        break;
                }
            }
            else
            {
                switch (InputProfile.Mode)
                {
                    case BindingCalibrator.InputMode.Uninitialized:
                        break;
                    case BindingCalibrator.InputMode.SingleButtonLite:
                        SetParts(XogoCopy.Key.RainDoublePrefix, XogoCopy.Key.RainSuffix, true);
                        break;
                    case BindingCalibrator.InputMode.DualButtonLite:
                        SetParts(XogoCopy.Key.RainClickPrefix, XogoCopy.Key.RainSuffix, false);
                        break;
                    default:
                        SetParts(XogoCopy.Key.RainHoldPrefix, XogoCopy.Key.RainSuffix, true);
                        break;
                }
            }
        }
    }

    private void SetParts(string prefixKey, string suffixKey, bool primary)
    {
        TutorialText.Configure(
            XogoCopy.Get(prefixKey), primary, false, XogoCopy.Get(suffixKey));
    }

    public void AfterTutorial()
    {
    }
}
