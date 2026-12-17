using NUnit.Framework;
using UnityEngine;
using UnityEngine.Accessibility;
using UnityEngine.UI;

public class UnityAccessibilityNarrationTests
{
    private GameObject control;

    [TearDown]
    public void Cleanup() { if (control != null) Object.DestroyImmediate(control); }

    [Test]
    public void ButtonUsesMeaningfulLabelAndDisabledState()
    {
        control = new GameObject("Start Game", typeof(RectTransform), typeof(Button));
        control.GetComponent<Button>().interactable = false;
        var result = UnityAccessibilityNarration.Describe(control);
        Assert.AreEqual("Start Game", result.Label);
        Assert.AreEqual(AccessibilityRole.Button, result.Role);
        Assert.AreEqual(AccessibilityState.Disabled, result.State);
    }

    [Test]
    public void SliderExposesCurrentValueAndChangesItsFocusSignature()
    {
        control = new GameObject("Music Volume", typeof(RectTransform), typeof(Slider));
        var slider = control.GetComponent<Slider>();
        slider.maxValue = 10;
        slider.value = 3;
        var before = UnityAccessibilityNarration.Describe(control);
        slider.value = 7;
        var after = UnityAccessibilityNarration.Describe(control);
        Assert.AreEqual(AccessibilityRole.Slider, after.Role);
        Assert.AreEqual("7", after.Value);
        Assert.AreNotEqual(before.Signature, after.Signature);
    }

    [Test]
    public void ToggleExposesOnOffAndSelectedState()
    {
        control = new GameObject("Narration Enabled", typeof(RectTransform), typeof(Toggle));
        var toggle = control.GetComponent<Toggle>();
        toggle.isOn = true;
        var on = UnityAccessibilityNarration.Describe(control);
        toggle.isOn = false;
        var off = UnityAccessibilityNarration.Describe(control);
        Assert.AreEqual(AccessibilityRole.Toggle, on.Role);
        Assert.AreEqual("On", on.Value);
        Assert.AreEqual(AccessibilityState.Selected, on.State);
        Assert.AreEqual("Off", off.Value);
        Assert.AreEqual(AccessibilityState.None, off.State);
    }

    [Test]
    public void InvisiblePanelControlsAreNotExposed()
    {
        control = new GameObject("Hidden panel", typeof(CanvasGroup));
        control.GetComponent<CanvasGroup>().alpha = 0;
        Assert.IsFalse(UnityAccessibilityNarration.IsVisible(control));
        control.GetComponent<CanvasGroup>().alpha = 1;
        Assert.IsTrue(UnityAccessibilityNarration.IsVisible(control));
        control.SetActive(false);
        Assert.IsFalse(UnityAccessibilityNarration.IsVisible(control));
    }

    [TestCase("<b>Start Game</b>", "Start Game")]
    [TestCase("<color=red>Welcome</color>", "Welcome")]
    public void RichTextMarkupIsNotReadAloud(string input, string expected)
    { Assert.AreEqual(expected, UnityAccessibilityNarration.CleanText(input)); }

    [TestCase("Press <sprite=\"Keyboard and Mouse_Flat\" name=\"ENTER\"> to make it rain", "Press Enter to make it rain")]
    [TestCase("Press <sprite name=\"RIGHTARROW\"> to move", "Press Right arrow to move")]
    [TestCase("Hold <sprite=\"Keyboard and Mouse_Grey\" name=\"F\"> to choose", "Hold F to choose")]
    [TestCase("Press <sprite=\"XBOX\" name=\"BUTTONSOUTH\"> to choose", "Press A to choose")]
    [TestCase("Press <sprite=\"PS5\" name=\"BUTTONSOUTH\"> to choose", "Press Cross to choose")]
    [TestCase("Press <sprite=\"XBOX\" name=\"DPAD/RIGHT\"> to move", "Press D-pad right to move")]
    [TestCase("Press <mark=#FFFFFF29><b> F </b></mark> to choose", "Press F to choose")]
    public void ButtonIconsAreReadAsTheButtonsName(string input, string expected)
    { Assert.AreEqual(expected, UnityAccessibilityNarration.CleanText(input)); }

    [Test]
    public void PasswordIsNeverUsedAsInputLabelOrValue()
    {
        control = new GameObject("Password", typeof(RectTransform), typeof(InputField));
        var field = control.GetComponent<InputField>();
        field.contentType = InputField.ContentType.Password;
        field.text = "do-not-read-this";
        var description = UnityAccessibilityNarration.Describe(control);
        Assert.AreEqual(AccessibilityRole.TextField, description.Role);
        Assert.AreEqual("Password", description.Label);
        Assert.AreEqual("", description.Value);
    }
}
