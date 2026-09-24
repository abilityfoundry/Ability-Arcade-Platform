using UnityEngine;
using UnityEngine.UI;
using static InputProfile;
using System.Collections;

/// <summary>
/// Maps the three calibrated intents onto the current scene: 3D items, UI buttons,
/// Music Cafe one-tap, or Endless Runner multi-react.
/// </summary>
public class GameplayInput : MonoBehaviour
{
    public static GameplayInput Instance { get; private set; }

    private const float CheckmarkHold = 0.4f;

    [SerializeField] private MenuInputRouter router;
    private Coroutine confirmRoutine;

    private void Awake()
    {
        Instance = this;
        if (router == null)
        {
            router = GetComponent<MenuInputRouter>();
        }
    }

    private void OnEnable()
    {
        if (router == null)
        {
            router = GetComponent<MenuInputRouter>();
        }
        if (router == null)
        {
            Debug.LogError($"{nameof(GameplayInput)}: no {nameof(MenuInputRouter)} assigned.", this);
            return;
        }
        router.MoveNext += OnMoveNext;
        router.MovePrevious += OnMovePrevious;
        router.Confirm += OnConfirm;
        router.ChargeProgress += OnChargeProgress;
        router.ChargeEnded += OnChargeEnded;
        router.PrimaryPressed += OnPrimaryPressed;
        router.PrimaryReleased += OnPrimaryReleased;
        VoiceInputManager.OnVoiceTriggered += OnVoice;
    }

    private void OnDisable()
    {
        VoiceInputManager.OnVoiceTriggered -= OnVoice;
        if (confirmRoutine != null)
        {
            StopCoroutine(confirmRoutine);
            confirmRoutine = null;
        }
        if (router == null)
        {
            return;
        }
        router.MoveNext -= OnMoveNext;
        router.MovePrevious -= OnMovePrevious;
        router.Confirm -= OnConfirm;
        router.ChargeProgress -= OnChargeProgress;
        router.ChargeEnded -= OnChargeEnded;
        router.PrimaryPressed -= OnPrimaryPressed;
        router.PrimaryReleased -= OnPrimaryReleased;
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            Instance = null;
        }
    }

    public void InjectMoveNext() => OnMoveNext();
    public void InjectMovePrevious() => OnMovePrevious();
    public void InjectConfirm() => OnConfirm();
    public void InjectPrimaryPress() => OnPrimaryPressed();

    private static bool IsBusy => isAnimating;

    private void OnPrimaryPressed()
    {
        if (IsBusy)
        {
            return;
        }
        if (currentGameInputMode == GameInputMode.OneTap)
        {
            var button = CurrentButton();
            if (button == null)
            {
                return;
            }
            button.AnimateButtonDown();
            button.GetComponent<Button>()?.onClick.Invoke();
            return;
        }
        if (currentGameInputMode == GameInputMode.MultiReact)
        {
            CurrentButton()?.GetComponent<EndlessRunnerControllerButton>()?.FirstAction();
        }
    }

    private void OnPrimaryReleased()
    {
        if (currentGameInputMode == GameInputMode.OneTap)
        {
            CurrentButton()?.AnimateButtonUp();
        }
    }

    private void OnMoveNext()
    {
        if (IsBusy || currentGameInputMode == GameInputMode.OneTap ||
            currentGameInputMode == GameInputMode.MultiReact)
        {
            return;
        }
        if (currentGameInputMode == GameInputMode.Regular)
        {
            CurrentItem()?.GoNext();
            return;
        }
        CurrentButton()?.GoNext();
        if (!isTutorialMove)
        {
            Narration.SpeakCurrentButton();
        }
        else if (!moveNextFinished)
        {
            moveNextFinished = true;
            ShowTutorialHold("tutorialText1");
            CheckTutorialMove();
        }
    }

    private void OnMovePrevious()
    {
        if (IsBusy || currentGameInputMode == GameInputMode.OneTap)
        {
            return;
        }
        if (currentGameInputMode == GameInputMode.MultiReact)
        {
            CurrentButton()?.GetComponent<EndlessRunnerControllerButton>()?.SecondAction();
            return;
        }
        if (currentGameInputMode == GameInputMode.Regular)
        {
            CurrentItem()?.GoLast();
            return;
        }
        CurrentButton()?.GoLast();
        if (!isTutorialMove)
        {
            Narration.SpeakCurrentButton();
        }
        else if (!moveLastFinished)
        {
            moveLastFinished = true;
            ShowTutorialHold("tutorialText2");
            CheckTutorialMove();
        }
    }

    private void OnConfirm()
    {
        if (IsBusy || isTutorialMove || currentGameInputMode == GameInputMode.OneTap ||
            currentGameInputMode == GameInputMode.MultiReact)
        {
            return;
        }
        if (confirmRoutine != null)
        {
            return;
        }
        if (currentGameInputMode == GameInputMode.Regular)
        {
            CurrentItem()?.SelectItem();
            return;
        }
        BaseButton button = CurrentButton();
        if (button == null)
        {
            return;
        }
        // Match HoldIndicator checkmark → then navigate (AnimationFinish used to
        // call GoConfirm from ButtonSelected; that event is kept as a no-op while
        // this delay owns the action so Flat and VR share one path).
        button.PlayHoldFinish();
        confirmRoutine = StartCoroutine(ConfirmAfterCheckmark(button));
    }

    private IEnumerator ConfirmAfterCheckmark(BaseButton button)
    {
        yield return new WaitForSecondsRealtime(CheckmarkHold);
        confirmRoutine = null;
        button?.GoConfirm();
    }

    private void OnChargeProgress(float progress)
    {
        if (isTutorialMove || currentGameInputMode == GameInputMode.OneTap ||
            currentGameInputMode == GameInputMode.MultiReact)
        {
            return;
        }
        timePressed = EffectiveHoldTime * Mathf.Clamp01(progress);
        CurrentButton()?.SetChargeProgress(progress);
    }

    private void OnChargeEnded()
    {
        timePressed = 0f;
        if (isTutorialMove || confirmRoutine != null)
        {
            return;
        }
        CurrentButton()?.CancelCharge();
    }

    private void OnVoice()
    {
        if (currentGameInputMode == GameInputMode.MultiReact)
        {
            CurrentButton()?.GetComponent<EndlessRunnerControllerButton>()?.FirstAction();
            return;
        }
        if (currentGameInputMode == GameInputMode.Regular)
        {
            OnConfirm();
        }
    }

    private static void CheckTutorialMove()
    {
        switch (Mode)
        {
            case BindingCalibrator.InputMode.SingleButtonLite:
            case BindingCalibrator.InputMode.DualButtonLite:
                if (moveNextFinished)
                {
                    isTutorialMove = false;
                }
                break;
            default:
                if (moveNextFinished && moveLastFinished)
                {
                    isTutorialMove = false;
                }
                break;
        }
    }

    private static void ShowTutorialHold(string unused)
    {
        var agent = CalibrationBindingAgent.Instance;
        DynamicButtonIcon icon = unused == "tutorialText2"
            ? agent?.tutorialText2
            : agent?.tutorialText1;
        icon?.transform.Find("HoldIndicator")?.gameObject.SetActive(true);
    }

    private static GameItems CurrentItem()
    {
        return GameManager.currentItem != null
            ? GameManager.currentItem.GetComponent<GameItems>()
            : null;
    }

    private static BaseButton CurrentButton()
    {
        return GameManager.currentButton != null
            ? GameManager.currentButton.GetComponent<BaseButton>()
            : null;
    }
}
