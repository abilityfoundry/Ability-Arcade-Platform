using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Drives the main menu: which of the three panels has focus, which row inside an
/// open panel has focus, and what confirming does.
///
/// Focus has two levels, matching the VR project's panel-then-children model. The
/// hard constraint is that both levels must be operable with a single button that
/// cannot be held, so every list is a cycle and every panel carries a row that
/// closes it - otherwise a player in <c>SingleButtonLite</c> could open a panel and
/// never get out.
/// </summary>
public class MainMenuUI : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private MenuInputRouter router;

    [Tooltip("The three big panels, in move-next order.")]
    [SerializeField] private List<MenuPanel> panels = new List<MenuPanel>();

    [Tooltip("Shown when an action cannot be carried out, e.g. a game that is not built yet.")]
    [SerializeField] private TextMeshProUGUI statusLabel;

    [Header("Input hints")]
    [SerializeField] private DynamicButtonLabel hintLine1;
    [SerializeField] private DynamicButtonLabel hintLine2;
    [SerializeField] private DynamicButtonLabel hintLine3;

    [Header("Scenes")]
    [SerializeField] private string calibrationSceneName = "Calibration";

    [Header("Audio")]
    public AudioClip backgroundMusic;

    private int panelIndex;
    private int entryIndex;
    private MenuPanel openPanel;
    private Coroutine confirmRoutine;
    private MenuPanel confirmPanel;
    private MenuEntry confirmEntry;
    private IMenuFocusable chargeOwner;
    private bool chargeLostFocus;
    private const float CheckmarkHold = 0.45f;

    // The menu uses its own panel/row focus rather than Unity Selectables.
    public IReadOnlyList<MenuPanel> AccessiblePanels => panels;
    public MenuPanel AccessibleOpenPanel => openPanel;
    public GameObject AccessibleFocusedObject => Focused is Component component ? component.gameObject : null;

    public void FocusAccessible(GameObject target)
    {
        if (confirmRoutine != null || target == null) return;
        if (AccessibleFocusedObject != target)
        {
            chargeOwner?.ClearCharge();
            chargeOwner = null;
            chargeLostFocus = false;
        }
        if (openPanel == null)
        {
            int index = panels.FindIndex(panel => panel != null && panel.gameObject == target);
            if (index >= 0) FocusPanel(index);
        }
        else
        {
            int index = openPanel.entries.FindIndex(entry => entry != null && entry.gameObject == target);
            if (index >= 0) FocusEntry(index);
        }
    }

    public void ActivateAccessible(GameObject target)
    {
        FocusAccessible(target);
        chargeLostFocus = false;
        if (AccessibleFocusedObject == target) OnConfirm();
    }

    private void Awake()
    {
        LocalizationViewGate.Hide(this);
        GameManager.instance?.SwitchBackgroundMusic(backgroundMusic, 2f);
    }

    private void OnEnable()
    {
        if (router == null)
        {
            Debug.LogError($"{nameof(MainMenuUI)}: no {nameof(MenuInputRouter)} assigned.", this);
            return;
        }
        router.MoveNext += OnMoveNext;
        router.MovePrevious += OnMovePrevious;
        router.Confirm += OnConfirm;
        router.ChargeProgress += OnChargeProgress;
        router.ChargeEnded += OnChargeEnded;
        router.Back += OnBack;
        router.DeviceChanged += ShowHints;
        router.DirectionPressed += OnDirectionPressed;
        router.RescueOffered += OnRescueOffered;
        router.RescueAccepted += OnRescueAccepted;
        router.RescueCancelled += OnRescueCancelled;
        XogoLocale.Changed += OnLocaleChanged;
    }

    private void OnDisable()
    {
        if (confirmRoutine != null)
        {
            StopCoroutine(confirmRoutine);
            confirmRoutine = null;
        }
        confirmPanel?.ClearCharge();
        confirmEntry?.ClearCharge();
        confirmPanel = null;
        confirmEntry = null;
        chargeOwner?.ClearCharge();
        chargeOwner = null;
        chargeLostFocus = false;
        if (router == null)
        {
            return;
        }
        router.MoveNext -= OnMoveNext;
        router.MovePrevious -= OnMovePrevious;
        router.Confirm -= OnConfirm;
        router.ChargeProgress -= OnChargeProgress;
        router.ChargeEnded -= OnChargeEnded;
        router.Back -= OnBack;
        router.DeviceChanged -= ShowHints;
        router.DirectionPressed -= OnDirectionPressed;
        router.RescueOffered -= OnRescueOffered;
        router.RescueAccepted -= OnRescueAccepted;
        router.RescueCancelled -= OnRescueCancelled;
        XogoLocale.Changed -= OnLocaleChanged;
    }

    private void Start()
    {
        WarnAboutTrappedPanels();
        EnsureLanguageRow();
        EnsureReadTextRow();
        StartCoroutine(ApplyCopyWhenReady());
        FocusPanel(0);
    }

    private System.Collections.IEnumerator ApplyCopyWhenReady()
    {
        yield return XogoCopy.WhenReady();
        ShowHints();
        SetStatus("");
        foreach (var panel in panels)
        {
            panel?.ApplyCopy();
            if (panel == null || panel.entries == null)
            {
                continue;
            }
            foreach (var entry in panel.entries)
            {
                entry?.ApplyCopy();
            }
        }
        LocalizationViewGate.Show(this);
    }

    /// <summary>
    /// A panel whose rows contain no way back would trap a player who has no
    /// "previous" action, so say so at startup rather than at the worst moment.
    /// </summary>
    private void WarnAboutTrappedPanels()
    {
        foreach (var panel in panels)
        {
            if (panel == null || !panel.HasEntries)
            {
                continue;
            }
            bool hasWayOut = panel.entries.Exists(
                e => e != null && e.action == MenuEntry.EntryAction.ClosePanel);
            if (!hasWayOut)
            {
                Debug.LogWarning($"{nameof(MainMenuUI)}: panel '{panel.name}' has no " +
                                 "ClosePanel row, so a tap-only player cannot leave it.", panel);
            }
        }
    }

    #region Focus

    /// <summary>
    /// Whatever confirm would act on. Returned as the interface, but the null checks
    /// happen on the concrete types: a MonoBehaviour reference left empty in the
    /// Inspector only reads as null through UnityEngine.Object's own comparison, not
    /// through an interface.
    /// </summary>
    private IMenuFocusable Focused
    {
        get
        {
            if (openPanel != null)
            {
                if (entryIndex < 0 || entryIndex >= openPanel.entries.Count)
                {
                    return null;
                }
                MenuEntry entry = openPanel.entries[entryIndex];
                return entry != null ? (IMenuFocusable)entry : null;
            }

            if (panelIndex < 0 || panelIndex >= panels.Count)
            {
                return null;
            }
            MenuPanel panel = panels[panelIndex];
            return panel != null ? (IMenuFocusable)panel : null;
        }
    }

    private void FocusPanel(int index)
    {
        if (panels.Count == 0)
        {
            return;
        }
        panelIndex = ((index % panels.Count) + panels.Count) % panels.Count;
        for (int i = 0; i < panels.Count; i++)
        {
            if (panels[i] != null)
            {
                panels[i].SetFocused(i == panelIndex);
            }
        }
#if UNITY_WEBGL && !UNITY_EDITOR
        WebGLAccessibilityBridge.Focus(AccessibleFocusedObject);
#endif
    }

    private void FocusEntry(int index)
    {
        var entries = openPanel.entries;
        if (entries.Count == 0)
        {
            return;
        }
        entryIndex = ((index % entries.Count) + entries.Count) % entries.Count;
        for (int i = 0; i < entries.Count; i++)
        {
            if (entries[i] != null)
            {
                entries[i].SetFocused(i == entryIndex);
            }
        }
#if UNITY_WEBGL && !UNITY_EDITOR
        WebGLAccessibilityBridge.Focus(AccessibleFocusedObject);
#endif
    }

    #endregion

    #region Input

    private void OnMoveNext()
    {
        if (confirmRoutine != null)
        {
            return;
        }
        SetStatus("");
        if (openPanel == null)
        {
            FocusPanel(panelIndex + 1);
        }
        else
        {
            FocusEntry(entryIndex + 1);
        }
    }

    private void OnMovePrevious()
    {
        if (confirmRoutine != null)
        {
            return;
        }
        SetStatus("");
        if (openPanel == null)
        {
            FocusPanel(panelIndex - 1);
        }
        else
        {
            FocusEntry(entryIndex - 1);
        }
    }

    /// <summary>Escape or B: close the open panel. On the top level there is nothing to leave.</summary>
    private void OnBack()
    {
        if (confirmRoutine != null)
        {
            return;
        }
        SetStatus("");
        ClosePanel();
    }

    /// <summary>
    /// WASD and the sticks are not mapped. Say which keys do move rather than
    /// ignore the press silently.
    /// </summary>
    private void OnDirectionPressed()
    {
        SetStatus(XogoCopy.Get(InputProfile.LastStandardDevice == "Keyboard"
            ? XogoCopy.Key.StatusUseArrows
            : XogoCopy.Key.StatusUseDpad));
    }

    private void OnRescueOffered(string controlName)
    {
        SetStatus(XogoCopy.Format(XogoCopy.Key.StatusRescue, controlName));
    }

    private void OnRescueAccepted()
    {
        SetStatus("");
        Recalibrate();
    }

    private void OnRescueCancelled()
    {
        SetStatus("");
    }

    private Vector2 lastPointer = new Vector2(float.NaN, float.NaN);

    /// <summary>
    /// The mouse points straight at panels and rows: moving over one focuses it, a
    /// click chooses it. Off when the mouse is the player's own switch, where every
    /// click already means tap, double-tap or hold.
    /// </summary>
    private void Update()
    {
        Mouse mouse = Mouse.current;
        if (mouse == null || !InputProfile.IsCalibrated ||
            MenuInputRouter.IsAccessControl(mouse.leftButton))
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

        GameObject target = ItemUnderPointer(position);
        if (target == null)
        {
            return;
        }

        if (InputProfile.IsStandard && InputProfile.LastStandardDevice != "Mouse")
        {
            InputProfile.LastStandardDevice = "Mouse";
            ShowHints();
        }

        if (clicked)
        {
            SetStatus("");
            ActivateAccessible(target);
        }
        else if (AccessibleFocusedObject != target)
        {
            FocusAccessible(target);
        }
    }

    private GameObject ItemUnderPointer(Vector2 screenPoint)
    {
        if (openPanel == null)
        {
            foreach (MenuPanel panel in panels)
            {
                if (Contains(panel, screenPoint))
                {
                    return panel.gameObject;
                }
            }
            return null;
        }

        foreach (MenuEntry entry in openPanel.entries)
        {
            if (Contains(entry, screenPoint))
            {
                return entry.gameObject;
            }
        }
        return null;
    }

    private static bool Contains(Component item, Vector2 screenPoint)
    {
        if (item == null || !item.gameObject.activeInHierarchy)
        {
            return false;
        }
        var rect = item.transform as RectTransform;
        if (rect == null)
        {
            return false;
        }
        Canvas canvas = item.GetComponentInParent<Canvas>();
        Camera cam = canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay
            ? canvas.worldCamera
            : null;
        return RectTransformUtility.RectangleContainsScreenPoint(rect, screenPoint, cam);
    }

    private void OnConfirm()
    {
        if (chargeLostFocus)
        {
            // The router omits ChargeEnded after a completed hold. Discard this
            // hold and allow a fresh press to start at zero on the new row.
            chargeLostFocus = false;
            chargeOwner = null;
            return;
        }
        if (confirmRoutine != null)
        {
            return;
        }
        IMenuFocusable focused = Focused;
        if (focused == null)
        {
            return;
        }
        confirmPanel = openPanel == null ? (focused as MenuPanel) : null;
        confirmEntry = focused as MenuEntry;
        focused.ShowSuccess();
        confirmRoutine = StartCoroutine(ConfirmAfterCheckmark());
    }

    private System.Collections.IEnumerator ConfirmAfterCheckmark()
    {
        yield return new WaitForSecondsRealtime(CheckmarkHold);
        confirmRoutine = null;
        MenuPanel panel = confirmPanel;
        MenuEntry entry = confirmEntry;
        ApplyConfirm();
        panel?.ClearCharge();
        entry?.ClearCharge();
        confirmPanel = null;
        confirmEntry = null;
        chargeOwner = null;
    }

    private void ApplyConfirm()
    {
        if (confirmPanel != null)
        {
            if (!confirmPanel.HasEntries)
            {
                Debug.LogWarning($"{nameof(MainMenuUI)}: panel '{confirmPanel.name}' has no rows " +
                                 "to open.", confirmPanel);
                return;
            }
            OpenPanel(confirmPanel);
            return;
        }

        if (confirmEntry != null)
        {
            Activate(confirmEntry);
        }
    }

    private void OnChargeProgress(float progress)
    {
        if (confirmRoutine != null)
        {
            return;
        }
        IMenuFocusable focused = Focused;
        if (chargeOwner != null && chargeOwner != focused)
        {
            chargeOwner.ClearCharge();
            chargeOwner = null;
            chargeLostFocus = true;
        }
        if (chargeLostFocus || focused == null)
        {
            return;
        }
        chargeOwner = focused;
        focused.SetCharge(progress);
    }

    private void OnChargeEnded()
    {
        chargeLostFocus = false;
        if (confirmRoutine != null)
        {
            chargeOwner = null;
            return;
        }
        chargeOwner?.ClearCharge();
        chargeOwner = null;
    }

    #endregion

    #region Panels

    private void OpenPanel(MenuPanel panel)
    {
        foreach (var other in panels)
        {
            if (other != null && other != panel)
            {
                other.Hide();
            }
        }
        panel.Expand();
        openPanel = panel;
        FocusEntry(0);
    }

    private void ClosePanel()
    {
        if (openPanel == null)
        {
            return;
        }
        foreach (var entry in openPanel.entries)
        {
            if (entry != null)
            {
                entry.SetFocused(false);
            }
        }
        openPanel.Collapse();
        foreach (var other in panels)
        {
            if (other != null && other != openPanel)
            {
                other.Restore();
            }
        }
        openPanel = null;
        entryIndex = 0;
#if UNITY_WEBGL && !UNITY_EDITOR
        WebGLAccessibilityBridge.Focus(AccessibleFocusedObject);
#endif
    }

    #endregion

    #region Actions

    private void Activate(MenuEntry entry)
    {
        switch (entry.action)
        {
            case MenuEntry.EntryAction.ClosePanel:
                ClosePanel();
                break;

            case MenuEntry.EntryAction.Recalibrate:
                Recalibrate();
                break;

            case MenuEntry.EntryAction.QuitGame:
                Quit();
                break;

            case MenuEntry.EntryAction.PlayGame:
                PlayGame(entry);
                break;

            case MenuEntry.EntryAction.CycleLocale:
                XogoLocale.Cycle();
                entry.ApplyCopy();
                break;

            case MenuEntry.EntryAction.ToggleNarration:
                GameManager.SwitchNarrator();
                entry.ApplyCopy();
                Narration.Speak(entry.label != null ? entry.label.text : "");
                break;
        }
    }

    private void Recalibrate()
    {
        InputProfile.Clear();
        SceneTransationManager.Ensure().LoadSceneByName(calibrationSceneName);
    }

    private void PlayGame(MenuEntry entry)
    {
        string sceneName = XogoShell.ResolveSceneName(entry.sceneName);
        if (string.IsNullOrEmpty(sceneName))
        {
            SetStatus(XogoCopy.Get(XogoCopy.Key.StatusNoScene));
            return;
        }
        if (!SceneLookup.IsFlatSceneAvailable(sceneName))
        {
            SetStatus(XogoCopy.Format(XogoCopy.Key.StatusNotInBuild, sceneName));
            return;
        }
        SceneTransationManager.Ensure().LoadSceneByName(
            sceneName,
            entry.LoadingIcon,
            entry.label != null ? entry.label.text : FlatGameContent.DisplayName(sceneName));
    }

    private void Quit()
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        // Application.Quit does nothing in a browser tab.
        SetStatus(XogoCopy.Get(XogoCopy.Key.StatusQuitWebGL));
#elif UNITY_EDITOR
        SetStatus(XogoCopy.Get(XogoCopy.Key.StatusQuitEditor));
#else
        Application.Quit();
#endif
    }

    private void SetStatus(string message)
    {
        if (statusLabel != null)
        {
            statusLabel.text = message;
        }
#if UNITY_WEBGL && !UNITY_EDITOR
        if (!string.IsNullOrWhiteSpace(message)) WebGLAccessibilityBridge.Announce(message);
#endif
    }

    #endregion

    #region Hints

    /// <summary>
    /// Spells out the controls for whichever mode calibration settled on, the same
    /// job the VR project's UpdateTutorialText does after binding.
    /// </summary>
    private void ShowHints()
    {
        if (InputProfile.IsStandard)
        {
            ShowStandardHints();
            return;
        }

        Configure(hintLine1, XogoCopy.Get(XogoCopy.Key.HintMovePrefix), true,
                  XogoCopy.Get(XogoCopy.Key.HintMoveSuffix));

        switch (router != null ? router.Mode : BindingCalibrator.InputMode.SingleButtonHolding)
        {
            case BindingCalibrator.InputMode.SingleButtonHolding:
                Configure(hintLine2, XogoCopy.Get(XogoCopy.Key.HintBackDoublePrefix), true,
                          XogoCopy.Get(XogoCopy.Key.HintBackDoubleSuffix));
                Configure(hintLine3, XogoCopy.Get(XogoCopy.Key.HintChooseHoldPrefix), true,
                          XogoCopy.Get(XogoCopy.Key.HintChooseHoldSuffix));
                break;

            case BindingCalibrator.InputMode.SingleButtonLite:
                Configure(hintLine2, XogoCopy.Get(XogoCopy.Key.HintChooseDoublePrefix), true,
                          XogoCopy.Get(XogoCopy.Key.HintChooseDoubleSuffix));
                Hide(hintLine3);
                break;

            case BindingCalibrator.InputMode.DualButtonHolding:
                Configure(hintLine2, XogoCopy.Get(XogoCopy.Key.HintBackPressPrefix), false,
                          XogoCopy.Get(XogoCopy.Key.HintBackPressSuffix));
                Configure(hintLine3, XogoCopy.Get(XogoCopy.Key.HintChooseHoldPrefix), true,
                          XogoCopy.Get(XogoCopy.Key.HintChooseHoldSuffix));
                break;

            case BindingCalibrator.InputMode.DualButtonLite:
                Configure(hintLine2, XogoCopy.Get(XogoCopy.Key.HintChoosePressPrefix), false,
                          XogoCopy.Get(XogoCopy.Key.HintChoosePressSuffix));
                Hide(hintLine3);
                break;
        }
    }

    /// <summary>
    /// Standard controls name fixed keys, drawn for whichever device the player used
    /// last: arrows / Enter / Esc, or the D-pad, A and B on a controller.
    /// </summary>
    private void ShowStandardHints()
    {
        string device = InputProfile.LastStandardDevice;
        if (device == "Mouse" || device == "Touch")
        {
            if (hintLine1 != null)
            {
                hintLine1.gameObject.SetActive(true);
                hintLine1.Configure(XogoCopy.Get(XogoCopy.Key.HintPointer), true, true, "");
            }
            Hide(hintLine2);
            Hide(hintLine3);
            return;
        }

        bool keyboard = device == "Keyboard" || string.IsNullOrEmpty(device);
        ConfigureFixed(hintLine1, XogoCopy.Get(XogoCopy.Key.HintMovePrefix),
                       keyboard ? "LEFTARROW|RIGHTARROW" : "DPAD", device,
                       XogoCopy.Get(XogoCopy.Key.HintMoveSuffix));
        ConfigureFixed(hintLine2, XogoCopy.Get(XogoCopy.Key.HintChoosePressPrefix),
                       keyboard ? "ENTER" : "BUTTONSOUTH", device,
                       XogoCopy.Get(XogoCopy.Key.HintChoosePressSuffix));
        ConfigureFixed(hintLine3, XogoCopy.Get(XogoCopy.Key.HintBackPressPrefix),
                       keyboard ? "ESCAPE" : "BUTTONEAST", device,
                       XogoCopy.Get(XogoCopy.Key.HintBackPressSuffix));
    }

    private static void ConfigureFixed(DynamicButtonLabel line, string prefix, string control,
                                       string device, string suffix)
    {
        if (line == null)
        {
            return;
        }
        line.gameObject.SetActive(true);
        line.ConfigureFixed(prefix, control, device, suffix);
    }

    private void OnLocaleChanged()
    {
        ShowHints();
        foreach (var panel in panels)
        {
            panel?.ApplyCopy();
            if (panel == null || panel.entries == null)
            {
                continue;
            }
            foreach (var entry in panel.entries)
            {
                entry?.ApplyCopy();
            }
        }
    }

    private void EnsureLanguageRow()
    {
        foreach (var panel in panels)
        {
            if (panel == null || panel.entries == null)
            {
                continue;
            }
            int recalibrate = panel.entries.FindIndex(
                e => e != null && e.action == MenuEntry.EntryAction.Recalibrate);
            if (recalibrate < 0)
            {
                continue;
            }
            if (panel.entries.Exists(e => e != null && e.action == MenuEntry.EntryAction.CycleLocale))
            {
                return;
            }

            MenuEntry template = panel.entries[recalibrate];
            var clone = Instantiate(template.gameObject, template.transform.parent);
            clone.name = "Language";
            clone.transform.SetSiblingIndex(template.transform.GetSiblingIndex());
            var entry = clone.GetComponent<MenuEntry>();
            entry.action = MenuEntry.EntryAction.CycleLocale;
            entry.copyKey = XogoCopy.Key.Language;
            entry.sceneName = "";
            entry.ApplyCopy();
            ApplyLanguageIcon(clone);
            panel.entries.Insert(recalibrate, entry);
            return;
        }
    }

    private void EnsureReadTextRow()
    {
        foreach (var panel in panels)
        {
            if (panel == null || panel.copyKey != XogoCopy.Key.MenuSettings || panel.entries == null ||
                panel.entries.Exists(e => e != null && e.action == MenuEntry.EntryAction.ToggleNarration))
                continue;

            int templateIndex = panel.entries.FindIndex(e => e != null && e.action == MenuEntry.EntryAction.Recalibrate);
            int backIndex = panel.entries.FindIndex(e => e != null && e.action == MenuEntry.EntryAction.ClosePanel);
            if (templateIndex < 0 || backIndex < 0) return;

            MenuEntry template = panel.entries[templateIndex];
            var clone = Instantiate(template.gameObject, template.transform.parent);
            clone.name = "Read text aloud";
            clone.transform.SetSiblingIndex(panel.entries[backIndex].transform.GetSiblingIndex());
            foreach (var image in clone.GetComponentsInChildren<Image>(true))
                if (image.gameObject.name == "Icon") image.gameObject.SetActive(false);
            var entry = clone.GetComponent<MenuEntry>();
            entry.action = MenuEntry.EntryAction.ToggleNarration;
            entry.copyKey = "";
            entry.sceneName = "";
            entry.ApplyCopy();
            panel.entries.Insert(backIndex, entry);
            return;
        }
    }

    private static Sprite cachedLanguageSprite;

    private static void ApplyLanguageIcon(GameObject clone)
    {
        if (clone == null)
        {
            return;
        }

        Sprite language = LoadLanguageSprite();
        if (language == null)
        {
            return;
        }

        foreach (var image in clone.GetComponentsInChildren<Image>(true))
        {
            if (image == null)
            {
                continue;
            }

            string objectName = image.gameObject.name;
            string spriteName = image.sprite != null ? image.sprite.name : "";
            bool isIconSlot = objectName == "Icon" || objectName.StartsWith("Icon");
            bool isBorrowedGlyph = spriteName == "calibration"
                || spriteName == "ARVR"
                || spriteName.IndexOf("ARVR") >= 0;
            if (!isIconSlot && !isBorrowedGlyph)
            {
                continue;
            }

            image.sprite = language;
            image.preserveAspect = true;
            image.enabled = true;
            image.gameObject.SetActive(true);
        }
    }

    private static Sprite LoadLanguageSprite()
    {
        if (cachedLanguageSprite != null)
        {
            return cachedLanguageSprite;
        }

        cachedLanguageSprite = Resources.Load<Sprite>("UI/Language");
        if (cachedLanguageSprite == null)
        {
            var sprites = Resources.LoadAll<Sprite>("UI/Language");
            if (sprites != null && sprites.Length > 0)
            {
                cachedLanguageSprite = sprites[0];
            }
        }

        if (cachedLanguageSprite == null)
        {
            var tex = Resources.Load<Texture2D>("UI/Language");
            if (tex != null)
            {
                cachedLanguageSprite = Sprite.Create(
                    tex,
                    new Rect(0, 0, tex.width, tex.height),
                    new Vector2(0.5f, 0.5f),
                    100f);
            }
        }

        return cachedLanguageSprite;
    }

    private static void Configure(DynamicButtonLabel line, string prefix, bool usePrimary,
                                  string suffix)
    {
        if (line == null)
        {
            return;
        }
        line.gameObject.SetActive(true);
        line.Configure(prefix, usePrimary, false, suffix);
    }

    private static void Hide(DynamicButtonLabel line)
    {
        if (line != null)
        {
            line.gameObject.SetActive(false);
        }
    }

    #endregion
}
