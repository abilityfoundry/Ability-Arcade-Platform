using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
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
    private BaseButton chargeOwner;
    private BaseButton confirmingButton;
    private bool chargeLostFocus;
    private float primaryPressedAt;

    private void Awake()
    {
        // A scene's own copy is about to be destroyed when an earlier Game Runtime
        // persists (GameManager destroys it), so it must not take over as Instance.
        if (Instance == null)
        {
            Instance = this;
        }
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
        if (confirmingButton != null)
        {
            confirmingButton.CancelCharge();
        }
        confirmingButton = null;
        if (chargeOwner != null)
        {
            chargeOwner.CancelCharge();
        }
        chargeOwner = null;
        chargeLostFocus = false;
        timePressed = 0f;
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

    private bool mouseActionHeld;

    /// <summary>
    /// One-tap and runner games act on a raw press, not on a focused button, so a
    /// mouse click anywhere counts as that press, panels like "Click to Start" included.
    /// Only a click on something that handles clicks itself is left to it. Only for
    /// Standard: a switch player's mouse is their switch.
    /// </summary>
    private void Update()
    {
        Mouse mouse = Mouse.current;
        if (mouse == null)
        {
            return;
        }
        PointWithMouse(mouse);
        if (!IsStandard)
        {
            return;
        }

        if (mouse.leftButton.wasPressedThisFrame &&
            (currentGameInputMode == GameInputMode.OneTap || currentGameInputMode == GameInputMode.MultiReact) &&
            !OverClickableUi(mouse.position.ReadValue()))
        {
            LastStandardDevice = "Mouse";
            mouseActionHeld = true;
            OnPrimaryPressed();
        }
        else if (mouseActionHeld && mouse.leftButton.wasReleasedThisFrame)
        {
            mouseActionHeld = false;
            OnPrimaryReleased();
        }
    }

    private static readonly System.Collections.Generic.List<RaycastResult> uiHits =
        new System.Collections.Generic.List<RaycastResult>();

    /// <summary>True when the topmost UI under the pointer handles a click itself.</summary>
    private static bool OverClickableUi(Vector2 screenPoint)
    {
        EventSystem events = EventSystem.current;
        if (events == null)
        {
            return false;
        }
        var data = new PointerEventData(events) { position = screenPoint };
        uiHits.Clear();
        events.RaycastAll(data, uiHits);
        return uiHits.Count > 0 &&
               ExecuteEvents.GetEventHandler<IPointerClickHandler>(uiHits[0].gameObject) != null;
    }

    /// <summary>
    /// Puts the game's focus on <paramref name="target"/>, the way a move onto it
    /// would. Used where something points at a button directly: the browser's
    /// accessibility layer and the mouse.
    /// </summary>
    public static void FocusButton(GameObject target)
    {
        if (target == null)
        {
            return;
        }
        var button = target.GetComponent<BaseButton>();
        GameObject previous = GameManager.currentButton;
        if (button != null && previous != target)
        {
            previous?.GetComponent<BaseButton>()?.DeHighlighted();
            GameManager.currentButton = target;
            button.Highlighted();
        }
        EventSystem.current?.SetSelectedGameObject(target);
    }

    private Vector2 lastPointer = new Vector2(float.NaN, float.NaN);

    /// <summary>
    /// The mouse on a game's own buttons (finish panels, level select) or, in item
    /// play, on its items: moving onto one focuses it, a click confirms it. Not when
    /// the mouse is the player's switch.
    /// </summary>
    private void PointWithMouse(Mouse mouse)
    {
        if (!IsCalibrated || MenuInputRouter.IsAccessControl(mouse.leftButton) ||
            currentGameInputMode == GameInputMode.OneTap ||
            currentGameInputMode == GameInputMode.MultiReact)
        {
            return;
        }

        Vector2 position = mouse.position.ReadValue();
        bool moved = !float.IsNaN(lastPointer.x) && (position - lastPointer).sqrMagnitude > 4f;
        bool clicked = mouse.leftButton.wasPressedThisFrame;
        lastPointer = position;
        if (!moved && !clicked)
        {
            return;
        }

        GameObject target = currentGameInputMode == GameInputMode.Regular
            ? ItemUnderPointer(position)
            : ButtonUnderPointer(position);
        if (target == null)
        {
            return;
        }
        if (IsStandard)
        {
            LastStandardDevice = "Mouse";
        }
        if (currentGameInputMode == GameInputMode.Regular)
        {
            if (IsBusy || confirmRoutine != null)
            {
                return;
            }
            GameItems.Focus(target.GetComponent<GameItems>());
        }
        else
        {
            FocusButton(target);
        }
        if (clicked)
        {
            OnConfirm();
        }
    }

    private static GameObject ItemUnderPointer(Vector2 screenPoint)
    {
        Camera cam = Camera.main;
        if (cam == null)
        {
            return null;
        }
        GameItems item = GameItems.UnderRay(cam.ScreenPointToRay(screenPoint), float.PositiveInfinity, out _);
        return item != null ? item.gameObject : null;
    }

    private static GameObject ButtonUnderPointer(Vector2 screenPoint)
    {
        foreach (BaseButton button in FindObjectsByType<BaseButton>(FindObjectsSortMode.None))
        {
            if (!button.isSelectable || !button.isActiveAndEnabled || !Shown(button.gameObject))
            {
                continue;
            }
            var rect = button.transform as RectTransform;
            Canvas canvas = button.GetComponentInParent<Canvas>();
            if (rect == null || canvas == null)
            {
                continue;
            }
            Camera cam = canvas.renderMode == RenderMode.ScreenSpaceOverlay
                ? null
                : (canvas.worldCamera != null ? canvas.worldCamera : Camera.main);
            if (RectTransformUtility.RectangleContainsScreenPoint(rect, screenPoint, cam))
            {
                return button.gameObject;
            }
        }
        return null;
    }

    /// <summary>Same visibility rule as the browser accessibility layer.</summary>
    private static bool Shown(GameObject target)
    {
        foreach (var canvas in target.GetComponentsInParent<Canvas>())
        {
            if (!canvas.enabled) return false;
        }
        foreach (var group in target.GetComponentsInParent<CanvasGroup>())
        {
            if (group.alpha <= 0.01f || !group.interactable) return false;
        }
        return true;
    }

    public void InjectMoveNext() => OnMoveNext();
    public void InjectMovePrevious() => OnMovePrevious();
    public void InjectConfirm() => OnConfirm();
    public void InjectPrimaryPress() => OnPrimaryPressed();

    private static bool IsBusy => isAnimating;

    private static void RecordInput(string action, float heldSec = 0f)
    {
        GameObject focus = currentGameInputMode == GameInputMode.Regular
            ? GameManager.currentItem
            : GameManager.currentButton;
        GameplayAnalytics.RecordInput(action, heldSec, focus != null ? focus.name : "");
    }

    private void OnPrimaryPressed()
    {
        primaryPressedAt = Time.unscaledTime;
        RecordInput("primary_press");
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
        RecordInput("primary_release", Time.unscaledTime - primaryPressedAt);
        if (currentGameInputMode == GameInputMode.OneTap)
        {
            CurrentButton()?.AnimateButtonUp();
        }
    }

    private void OnMoveNext()
    {
        RecordInput("move_next");
        if (IsBusy || confirmRoutine != null || currentGameInputMode == GameInputMode.OneTap ||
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
            Animator tick = ShowTutorialHold("tutorialText1");
            if (CheckTutorialMove()) AdvanceTutorialAfterCheckmark(tick);
        }
    }

    private void OnMovePrevious()
    {
        RecordInput("move_previous");
        if (IsBusy || confirmRoutine != null || currentGameInputMode == GameInputMode.OneTap)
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
            Animator tick = ShowTutorialHold("tutorialText2");
            if (CheckTutorialMove()) AdvanceTutorialAfterCheckmark(tick);
        }
    }

    private void OnConfirm()
    {
        RecordInput("confirm");
        if (IsBusy || isTutorialMove || currentGameInputMode == GameInputMode.OneTap ||
            currentGameInputMode == GameInputMode.MultiReact)
        {
            return;
        }
        if (chargeLostFocus)
        {
            // A hold that changed focus must be released before the new button
            // can start charging. The router does not emit ChargeEnded on success.
            chargeLostFocus = false;
            chargeOwner = null;
            timePressed = 0f;
            return;
        }
        if (confirmRoutine != null)
        {
            return;
        }
        if (currentGameInputMode == GameInputMode.Regular)
        {
            // Items have no checkmark-then-navigate step to clear the ring, and the
            // router sends no ChargeEnded after a successful hold, so clear it here.
            if (chargeOwner != null)
            {
                chargeOwner.CancelCharge();
            }
            chargeOwner = null;
            timePressed = 0f;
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
        confirmingButton = button;
        button.PlayHoldFinish();
        confirmRoutine = StartCoroutine(ConfirmAfterCheckmark(button));
    }

    private IEnumerator ConfirmAfterCheckmark(BaseButton button)
    {
        yield return new WaitForSecondsRealtime(CheckmarkHold);
        confirmRoutine = null;
        if (button != null && CurrentButton() == button)
        {
            button.GoConfirm();
        }
        if (button != null)
        {
            button.CancelCharge();
        }
        confirmingButton = null;
        chargeOwner = null;
    }

    private void OnChargeProgress(float progress)
    {
        if (isTutorialMove || confirmRoutine != null ||
            currentGameInputMode == GameInputMode.OneTap ||
            currentGameInputMode == GameInputMode.MultiReact)
        {
            return;
        }
        BaseButton focused = CurrentButton();
        if (chargeOwner != null && chargeOwner != focused)
        {
            chargeOwner.CancelCharge();
            chargeOwner = null;
            chargeLostFocus = true;
        }
        if (chargeLostFocus || focused == null)
        {
            timePressed = 0f;
            return;
        }
        chargeOwner = focused;
        timePressed = EffectiveHoldTime * Mathf.Clamp01(progress);
        focused.SetChargeProgress(progress);
    }

    private void OnChargeEnded()
    {
        timePressed = 0f;
        chargeLostFocus = false;
        if (confirmRoutine != null)
        {
            chargeOwner = null;
            return;
        }
        if (chargeOwner != null)
        {
            chargeOwner.CancelCharge();
        }
        chargeOwner = null;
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

    /// <summary>True once every required move has been tried.</summary>
    private static bool CheckTutorialMove()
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
        return !isTutorialMove;
    }

    private static Animator ShowTutorialHold(string unused)
    {
        var agent = CalibrationBindingAgent.Instance;
        DynamicButtonIcon icon = unused == "tutorialText2"
            ? agent?.tutorialText2
            : agent?.tutorialText1;
        GameObject indicator = icon?.transform.Find("HoldIndicator")?.gameObject;
        if (indicator == null) return null;
        indicator.SetActive(true);
        return indicator.GetComponent<Animator>();
    }

    /// <summary>
    /// The tick's AnimationFinish event used to click the tutorial button, whose
    /// onClick (CheckTutorialMoveFinished) changes panel. That event no longer
    /// navigates, so the panel change happens here once the tick has played.
    /// </summary>
    private void AdvanceTutorialAfterCheckmark(Animator tick)
    {
        BaseButton button = CurrentButton();
        if (button == null || confirmRoutine != null) return;
        confirmRoutine = StartCoroutine(AdvanceTutorialRoutine(button, tick));
    }

    private IEnumerator AdvanceTutorialRoutine(BaseButton button, Animator tick)
    {
        // AnimationFinish disables the animator on the tick's last frame.
        float deadline = Time.realtimeSinceStartup + 2f;
        yield return null;
        while (tick != null && tick.enabled && tick.isActiveAndEnabled &&
               Time.realtimeSinceStartup < deadline)
        {
            yield return null;
        }
        yield return new WaitForSecondsRealtime(CheckmarkHold);
        confirmRoutine = null;
        if (button != null && button.isActiveAndEnabled)
        {
            button.GoConfirm();
        }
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
