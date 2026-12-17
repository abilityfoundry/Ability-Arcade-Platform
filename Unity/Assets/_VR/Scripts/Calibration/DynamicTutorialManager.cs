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
        InputProfile.Changed += UpdateTutorialText;
    }

    private void OnDisable()
    {
        XogoLocale.Changed -= UpdateTutorialText;
        InputProfile.Changed -= UpdateTutorialText;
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

        if (FlowerGameManager.Instance == null || FlowerGameManager.Instance.Cloud == null)
        {
            return;
        }

        CloudMovement cloudMove = FlowerGameManager.Instance.Cloud.GetComponent<CloudMovement>();
        bool cloudPhase = cloudMove != null && cloudMove.canMove;

        if (InputProfile.IsStandard)
        {
            // No calibrated button: show the fixed key. Moving the cloud is "next",
            // rain is confirm. Same "Press …" copy, with the key's own icon.
            bool pad = IsController(InputProfile.LastStandardDevice);
            TutorialText.ConfigureFixed(
                XogoCopy.Get(XogoCopy.Key.CloudPressPrefix),
                cloudPhase ? (pad ? "DPAD/RIGHT" : "RIGHTARROW") : (pad ? "BUTTONSOUTH" : "ENTER"),
                pad ? InputProfile.LastStandardDevice : "Keyboard",
                XogoCopy.Get(cloudPhase ? XogoCopy.Key.CloudSuffix : XogoCopy.Key.RainSuffix));
            return;
        }

        if (cloudPhase)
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
            return;
        }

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

    private static bool IsController(string device)
    {
        return device == "Xbox" || device == "PS5" || device == "PS4" ||
               device == "Switch" || device == "Gamepad";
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
