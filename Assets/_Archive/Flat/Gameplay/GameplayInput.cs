using UnityEngine;
using static InputProfile;

/// <summary>
/// Routes the calibrated one/two-button intents into Monster Mash.
///
/// In <c>Regular</c> mode the ring of 3D items (colours, pot, potion, door)
/// receives next / previous / confirm. When the finish panel is up the game
/// switches to <c>None</c> and the same intents drive the UI buttons.
/// </summary>
public class GameplayInput : MonoBehaviour
{
    public static GameplayInput Instance { get; private set; }

    [SerializeField] private MenuInputRouter router;

    private void Awake()
    {
        Instance = this;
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
    }

    private void OnDisable()
    {
        if (router == null)
        {
            return;
        }
        router.MoveNext -= OnMoveNext;
        router.MovePrevious -= OnMovePrevious;
        router.Confirm -= OnConfirm;
        router.ChargeProgress -= OnChargeProgress;
        router.ChargeEnded -= OnChargeEnded;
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

    private static bool IsBusy => isAnimating;

    private void OnMoveNext()
    {
        if (IsBusy)
        {
            return;
        }
        if (currentGameInputMode == GameInputMode.Regular)
        {
            CurrentItem()?.GoNext();
            return;
        }
        CurrentButton()?.GoNext();
    }

    private void OnMovePrevious()
    {
        if (IsBusy)
        {
            return;
        }
        if (currentGameInputMode == GameInputMode.Regular)
        {
            CurrentItem()?.GoLast();
            return;
        }
        CurrentButton()?.GoLast();
    }

    private void OnConfirm()
    {
        if (IsBusy)
        {
            return;
        }
        if (currentGameInputMode == GameInputMode.Regular)
        {
            CurrentItem()?.SelectItem();
            return;
        }
        CurrentButton()?.GoConfirm();
    }

    private void OnChargeProgress(float progress)
    {
        timePressed = EffectiveHoldTime * Mathf.Clamp01(progress);
        var button = CurrentButton();
        if (button == null)
        {
            return;
        }
        button.isCharging = true;
        button.BeginCharge();
    }

    private void OnChargeEnded()
    {
        timePressed = 0f;
        var button = CurrentButton();
        if (button == null)
        {
            return;
        }
        button.isCharging = false;
        button.CancelCharge();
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
