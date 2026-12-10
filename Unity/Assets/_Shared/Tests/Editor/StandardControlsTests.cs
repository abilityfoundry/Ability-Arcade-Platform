using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;

/// <summary>
/// Standard controls (keyboard, controller, mouse) sit beside the switch modes.
/// These pin down the two promises: the fixed keys work with no calibration, and a
/// control calibrated as a switch never picks up a second, fixed meaning.
///
/// InputTestFixture gives every test its own input system. Without it the batch
/// test runner has no window focus and drops keyboard input to actions.
/// </summary>
public class StandardControlsTests : InputTestFixture
{
    private Keyboard keyboard;
    private GameObject host;
    private MenuInputRouter router;
    private List<string> events;

    public override void Setup()
    {
        base.Setup();
        InputProfile.Clear();
        keyboard = InputSystem.AddDevice<Keyboard>();
        events = new List<string>();
    }

    public override void TearDown()
    {
        if (host != null)
        {
            // Edit mode never calls OnDestroy, which is what releases the router's
            // input listeners, so call it before the object goes.
            typeof(MenuInputRouter)
                .GetMethod("OnDestroy", BindingFlags.Instance | BindingFlags.NonPublic)
                ?.Invoke(router, null);
            Object.DestroyImmediate(host);
        }
        InputProfile.Clear();
        base.TearDown();
    }

    private void CreateRouter()
    {
        host = new GameObject("Router");
        router = host.AddComponent<MenuInputRouter>();
        router.MoveNext += () => events.Add("next");
        router.MovePrevious += () => events.Add("previous");
        router.Confirm += () => events.Add("confirm");
        router.Back += () => events.Add("back");
        router.PrimaryPressed += () => events.Add("press");
        router.DirectionPressed += () => events.Add("direction");
        router.RescueOffered += name => events.Add("rescue-offer");
        router.RescueAccepted += () => events.Add("rescue-accept");
        router.RefreshFromProfile();
    }

    private void Tap(Key key)
    {
        PressAndRelease(keyboard[key]);
    }


    [Test]
    public void Standard_IsCalibratedWithoutAnyButton()
    {
        InputProfile.CompleteStandard();

        Assert.IsTrue(InputProfile.IsStandard);
        Assert.IsTrue(InputProfile.IsCalibrated);
        Assert.IsFalse(InputProfile.HasPrimary);
    }

    [Test]
    public void Standard_SurvivesSaveAndLoad()
    {
        InputProfile.CompleteStandard();
        var saved = new PlayerSaveCalibration();
        InputProfile.CaptureTo(saved);
        InputProfile.Clear();

        Assert.IsTrue(saved.HasBinding);
        InputProfile.ApplySaved(saved);
        Assert.IsTrue(InputProfile.IsStandard);
        Assert.IsTrue(InputProfile.IsCalibrated);
    }

    [Test]
    public void SaveWrittenBeforeSchemesExisted_StillRestoresTheSwitch()
    {
        InputProfile.ApplySaved(new PlayerSaveCalibration
        {
            mode = "SingleButtonLite",
            primaryPath = "/Keyboard/space",
            primaryButtonName = "SPACE",
            primaryDevice = "Keyboard"
        });

        Assert.IsFalse(InputProfile.IsStandard);
        Assert.AreEqual(BindingCalibrator.InputMode.SingleButtonLite, InputProfile.Mode);
        Assert.IsTrue(InputProfile.HasPrimary);
    }

    [Test]
    public void EmptySave_IsNotABinding()
    {
        Assert.IsFalse(new PlayerSaveCalibration().HasBinding);
    }

    [Test]
    public void Recalibrating_ReturnsToSwitch()
    {
        InputProfile.CompleteStandard();
        InputProfile.Clear();

        Assert.IsFalse(InputProfile.IsStandard);
        Assert.IsFalse(InputProfile.IsCalibrated);
    }

    [Test]
    public void Standard_RightAndDownAreNext_LeftAndUpArePrevious()
    {
        InputProfile.CompleteStandard();
        CreateRouter();

        Tap(Key.RightArrow);
        Tap(Key.DownArrow);
        Tap(Key.LeftArrow);
        Tap(Key.UpArrow);

        CollectionAssert.AreEqual(new[] { "next", "next", "previous", "previous" }, events);
    }

    [Test]
    public void Standard_TabIsLeftToTheBrowser()
    {
        InputProfile.CompleteStandard();
        CreateRouter();

        Tap(Key.Tab);
        Tap(Key.Tab);
        Tap(Key.Tab);
        Tap(Key.Tab);

        Assert.IsEmpty(events);
    }

    [Test]
    public void Standard_DpadMovesLikeTheArrows()
    {
        InputProfile.CompleteStandard();
        var pad = InputSystem.AddDevice<Gamepad>();
        try
        {
            CreateRouter();

            PressAndRelease(pad.dpad.right);
            PressAndRelease(pad.dpad.down);
            PressAndRelease(pad.dpad.left);
            PressAndRelease(pad.dpad.up);

            CollectionAssert.AreEqual(new[] { "next", "next", "previous", "previous" }, events);
        }
        finally
        {
            InputSystem.RemoveDevice(pad);
        }
    }

    [Test]
    public void Standard_EnterConfirmsAtOnceAndCountsAsAPress()
    {
        InputProfile.CompleteStandard();
        CreateRouter();

        Tap(Key.Enter);

        CollectionAssert.AreEqual(new[] { "press", "confirm" }, events);
    }

    [Test]
    public void Standard_EscapeGoesBack()
    {
        InputProfile.CompleteStandard();
        CreateRouter();

        Tap(Key.Escape);

        CollectionAssert.AreEqual(new[] { "back" }, events);
    }

    [Test]
    public void Standard_WasdDoesNotMove()
    {
        InputProfile.CompleteStandard();
        CreateRouter();

        Tap(Key.D);
        Tap(Key.S);

        CollectionAssert.AreEqual(new[] { "direction", "direction" }, events);
    }

    [Test]
    public void Standard_ThreePressesOfAnUnusedKeyOfferASwitch_AndAFourthAccepts()
    {
        InputProfile.CompleteStandard();
        CreateRouter();

        Tap(Key.F);
        Tap(Key.F);
        Assert.IsEmpty(events);
        Tap(Key.F);
        CollectionAssert.AreEqual(new[] { "rescue-offer" }, events);
        Tap(Key.F);
        CollectionAssert.AreEqual(new[] { "rescue-offer", "rescue-accept" }, events);
    }

    [Test]
    public void Standard_AnyOtherInputWithdrawsTheRescueOffer()
    {
        InputProfile.CompleteStandard();
        CreateRouter();
        bool cancelled = false;
        router.RescueCancelled += () => cancelled = true;

        Tap(Key.F);
        Tap(Key.F);
        Tap(Key.F);
        Tap(Key.RightArrow);
        Tap(Key.F);

        Assert.IsTrue(cancelled);
        Assert.IsFalse(events.Contains("rescue-accept"));
    }

    [Test]
    public void Switch_SpaceCalibratedAsTheSwitchKeepsItsSwitchMeaning()
    {
        InputProfile.SetPrimary("/Keyboard/space", "SPACE", "Keyboard");
        InputProfile.Complete(BindingCalibrator.InputMode.SingleButtonLite, 0.5f, 0.3f, false);
        CreateRouter();

        // In Lite a tap is a deferred "next", never an immediate confirm.
        Tap(Key.Space);
        Assert.IsFalse(events.Contains("confirm"));

        // A caretaker's Enter still confirms straight away.
        Tap(Key.Enter);
        Assert.IsTrue(events.Contains("confirm"));
    }

    [Test]
    public void Switch_FixedKeysStillHelpACaretaker()
    {
        InputProfile.SetPrimary("/Keyboard/f", "F", "Keyboard");
        InputProfile.Complete(BindingCalibrator.InputMode.SingleButtonHolding, 0.5f, 0.3f, true);
        CreateRouter();

        Tap(Key.RightArrow);
        Tap(Key.Escape);

        CollectionAssert.AreEqual(new[] { "next", "back" }, events);
    }

    [Test]
    public void Switch_NeverOffersTheRescue()
    {
        InputProfile.SetPrimary("/Keyboard/f", "F", "Keyboard");
        InputProfile.Complete(BindingCalibrator.InputMode.SingleButtonHolding, 0.5f, 0.3f, true);
        CreateRouter();

        Tap(Key.G);
        Tap(Key.G);
        Tap(Key.G);
        Tap(Key.G);

        Assert.IsFalse(events.Contains("rescue-offer"));
    }

    [Test]
    public void TabIsNeverReportedAsAButton_SoItCannotBeBound()
    {
        var pressed = new List<string>();
        using (UniversalInput.ListenAnyPress(control => pressed.Add(control.name)))
        {
            Tap(Key.Tab);
            Tap(Key.F);
        }

        CollectionAssert.AreEqual(new[] { "f" }, pressed);
        Assert.IsTrue(UniversalInput.IsReservedForBrowser(keyboard.tabKey));
    }

    [Test]
    public void Switch_AnArrowCalibratedAsTheSwitchIsOnlyTheSwitch()
    {
        // Right is the switch. In Lite a tap is a deferred "next", so nothing moves
        // straight away; the other arrows keep their fixed meaning for a helper.
        InputProfile.SetPrimary("/Keyboard/rightArrow", "RIGHTARROW", "Keyboard");
        InputProfile.Complete(BindingCalibrator.InputMode.SingleButtonLite, 0.5f, 0.3f, false);
        CreateRouter();

        Tap(Key.RightArrow);
        Assert.IsFalse(events.Contains("next"));

        Tap(Key.LeftArrow);
        Assert.IsTrue(events.Contains("previous"));
    }

    [Test]
    public void Switch_ADpadDirectionCalibratedAsTheSwitchIsOnlyTheSwitch()
    {
        var pad = InputSystem.AddDevice<Gamepad>();
        try
        {
            InputProfile.SetPrimary(pad.dpad.down.path, "DPAD/DOWN", "Xbox");
            InputProfile.Complete(BindingCalibrator.InputMode.SingleButtonLite, 0.5f, 0.3f, false);
            CreateRouter();

            PressAndRelease(pad.dpad.down);
            Assert.IsFalse(events.Contains("next"));

            PressAndRelease(pad.dpad.up);
            Assert.IsTrue(events.Contains("previous"));
        }
        finally
        {
            InputSystem.RemoveDevice(pad);
        }
    }

    [Test]
    public void Switch_TheMouseAsTheSwitchIsRecognised_SoPointingTurnsOff()
    {
        var mouse = InputSystem.AddDevice<Mouse>();
        try
        {
            InputProfile.SetPrimary(mouse.leftButton.path, "LEFTBUTTON", "Mouse");

            Assert.IsTrue(MenuInputRouter.IsAccessControl(mouse.leftButton));
            Assert.IsFalse(MenuInputRouter.IsAccessControl(mouse.rightButton));
        }
        finally
        {
            InputSystem.RemoveDevice(mouse);
        }
    }

    [Test]
    public void EditorFallback_EnterAsTheSwitchDoesNotAlsoConfirm()
    {
        // The Editor binds "<Keyboard>/enter" (a binding, not a control path) when a
        // scene is played without calibration. Enter is then the switch, so a tap
        // moves on and must not also fire the fixed, immediate confirm.
        InputProfile.SetPrimary("<Keyboard>/enter", "ENTER", "Keyboard");
        InputProfile.Complete(BindingCalibrator.InputMode.DualButtonHolding, 0.5f, 0.3f, true);
        CreateRouter();

        Tap(Key.Enter);

        CollectionAssert.AreEqual(new[] { "press", "next" }, events);
    }

    [Test]
    public void AccessControl_MatchesStoredControlPathsAndBindings()
    {
        InputProfile.SetPrimary("/Keyboard/space", "SPACE", "Keyboard");
        InputProfile.SetSecondary("<Keyboard>/enter", "ENTER", "Keyboard");

        Assert.IsTrue(MenuInputRouter.IsAccessControl(keyboard.spaceKey));
        Assert.IsTrue(MenuInputRouter.IsAccessControl(keyboard.enterKey));
        Assert.IsFalse(MenuInputRouter.IsAccessControl(keyboard.tabKey));
    }
}
