using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Layouts;

/// <summary>
/// Identifies the device a control belongs to and turns that control into the
/// inline TMP sprite tag that draws it.
///
/// Device identification reads the Input System layout the device was created
/// from rather than matching text in the control path: the path spells the
/// device out differently per platform (an Xbox pad is XInputControllerWindows
/// on Windows and XInputControllerOSX on macOS) and a pad Unity does not
/// recognise reports nothing usable in its path at all.
///
/// Glyph resolution is needed because the sprite sheets were authored by hand
/// and their names do not line up with Input System control names: number keys
/// are DIGIT1, Quest thumbstick clicks are RIGHTSTICKPRESS, and some sheets
/// spell the same control with a space or a hyphen. Anything the sheets cannot
/// draw falls back to the control name as text so it is never a broken sprite.
/// </summary>
public static class InputGlyphResolver
{
    /// <summary>Resources-relative sheet folder, matching TMP_Settings.defaultSpriteAssetPath.</summary>
    private const string SheetFolder = "Sprite Assets/";

    public const string KeyboardSheetGrey = "Keyboard and Mouse_Grey";
    public const string KeyboardSheetFlat = "Keyboard and Mouse_Flat";

    #region Device identification

    public static string DetectDevice(string path, InputDevice device)
    {
        if (device == null)
        {
            return GuessDeviceFromPath(path);
        }

        if (device is Keyboard) return "Keyboard";
        if (device is Mouse) return "Mouse";
        if (device is Touchscreen) return "Touch";

        string layout = device.layout;

        // XR comes first: a Quest controller is not a Gamepad, and QUEST is the
        // only headset sheet we ship, so every XR controller uses it.
        if (IsLayoutBasedOn(layout, "XRController")) return "Quest";

        if (IsLayoutBasedOn(layout, "DualSenseGamepadHID")) return "PS5";
        if (IsLayoutBasedOn(layout, "DualShock4GamepadHID")) return "PS4";
        if (IsLayoutBasedOn(layout, "DualShock3GamepadHID")) return "PS3";
        if (IsLayoutBasedOn(layout, "SwitchProControllerHID")) return "Switch";
        if (IsLayoutBasedOn(layout, "XInputController")) return "Xbox";
        if (IsLayoutBasedOn(layout, "DualShockGamepad")) return "PS4";

        string described = DetectFromDescription(device.description);
        if (!string.IsNullOrEmpty(described))
        {
            return described;
        }

        // A pad we cannot place still gets pad glyphs rather than a text chip.
        if (device is Gamepad) return "Gamepad";

        return GuessDeviceFromPath(path);
    }

    private static bool IsLayoutBasedOn(string layout, string baseLayout)
    {
        // Returns false for layouts this platform never registered, which is what
        // we want; it only throws on a null or empty argument.
        return !string.IsNullOrEmpty(layout) &&
               InputSystem.IsFirstLayoutBasedOnSecond(layout, baseLayout);
    }

    /// <summary>
    /// Last usable signal when the layout is generic: the product string. On
    /// Android and WebGL this is the id the platform reports, which embeds the
    /// USB vendor and product ids.
    /// </summary>
    private static string DetectFromDescription(InputDeviceDescription description)
    {
        string blob = ((description.manufacturer ?? "") + " " +
                       (description.product ?? "")).Trim().ToLowerInvariant();
        if (blob.Length == 0)
        {
            return "";
        }

        if (blob.Contains("dualsense")) return "PS5";
        if (blob.Contains("dualshock") || blob.Contains("ps4")) return "PS4";
        if (blob.Contains("pro controller") || blob.Contains("switch")) return "Switch";
        if (blob.Contains("xbox")) return "Xbox";
        if (blob.Contains("oculus") || blob.Contains("quest")) return "Quest";

        // Vendor ids. Sony reuses "Wireless Controller" for both pads, so the
        // DualSense product ids are checked before falling back to PS4 glyphs.
        if (blob.Contains("054c"))
        {
            return blob.Contains("0ce6") || blob.Contains("0df2") ? "PS5" : "PS4";
        }
        if (blob.Contains("045e")) return "Xbox";
        if (blob.Contains("057e")) return "Switch";

        return "";
    }

    /// <summary>Only reached when no device object is available.</summary>
    private static string GuessDeviceFromPath(string path)
    {
        string s = (path ?? "").ToLowerInvariant();
        if (s.Length == 0) return "";
        if (s.Contains("mouse")) return "Mouse";
        if (s.Contains("keyboard")) return "Keyboard";
        if (s.Contains("touch") && !s.Contains("touchcontroller")) return "Touch";
        if (s.Contains("openxr") || s.Contains("xrcontroller") ||
            s.Contains("touchcontroller") || s.Contains("quest")) return "Quest";
        if (s.Contains("xbox") || s.Contains("xinput")) return "Xbox";
        if (s.Contains("dualsense")) return "PS5";
        if (s.Contains("dualshock4") || s.Contains("ps4")) return "PS4";
        if (s.Contains("dualshock")) return "PS4";
        if (s.Contains("switchpro")) return "Switch";
        if (s.Contains("gamepad")) return "Gamepad";
        return "";
    }

    #endregion

    #region Sprite tags

    /// <summary>
    /// Builds the tag that draws <paramref name="buttonName"/> for the given
    /// device, or a highlighted text chip when no sheet can draw it.
    /// </summary>
    public static string BuildSpriteTag(string buttonName, string deviceType,
                                        string keyboardSheet = KeyboardSheetGrey)
    {
        if (string.IsNullOrEmpty(buttonName))
        {
            return "";
        }

        string sheetName = SheetNameForDevice(deviceType, keyboardSheet);
        var sheet = string.IsNullOrEmpty(sheetName) ? null : LoadSheet(sheetName);
        string glyph = sheet != null ? ResolveGlyph(sheetName, sheet, buttonName) : null;

        if (glyph == null)
        {
            return TextChip(buttonName);
        }
        return $"<sprite=\"{sheetName}\" name=\"{glyph}\">";
    }

    private static string SheetNameForDevice(string deviceType, string keyboardSheet)
    {
        switch ((deviceType ?? "").ToLowerInvariant())
        {
            case "mouse":
            case "keyboard":
                return keyboardSheet;
            case "quest":
                return "QUEST";
            case "xbox":
            case "gamepad":
                return "XBOX";
            case "ps5":
                return "PS5";
            case "ps4":
                return "PS4";
            case "ps3":
                return "PS3";
            case "switch":
                return "Nintendo Switch";
            default:
                return null;
        }
    }

    private static readonly Dictionary<string, string> SpokenNames = new Dictionary<string, string>
    {
        { "ENTER", "Enter" }, { "NUMPADENTER", "Enter" }, { "SPACE", "Space" },
        { "ESCAPE", "Escape" }, { "TAB", "Tab" }, { "BACKSPACE", "Backspace" },
        { "UPARROW", "Up arrow" }, { "DOWNARROW", "Down arrow" },
        { "LEFTARROW", "Left arrow" }, { "RIGHTARROW", "Right arrow" },
        { "LEFTBUTTON", "Left mouse button" }, { "RIGHTBUTTON", "Right mouse button" },
        { "MIDDLEBUTTON", "Middle mouse button" },
        { "DPAD", "D-pad" }, { "DPAD/UP", "D-pad up" }, { "DPAD/DOWN", "D-pad down" },
        { "DPAD/LEFT", "D-pad left" }, { "DPAD/RIGHT", "D-pad right" },
        { "HAT/UP", "D-pad up" }, { "HAT/DOWN", "D-pad down" },
        { "HAT/LEFT", "D-pad left" }, { "HAT/RIGHT", "D-pad right" },
        { "LEFTSHOULDER", "Left bumper" }, { "RIGHTSHOULDER", "Right bumper" },
        { "LEFTTRIGGER", "Left trigger" }, { "RIGHTTRIGGER", "Right trigger" },
        { "START", "Start" }, { "SELECT", "Select" },
    };

    // South, east, west, north as each controller family prints them.
    private static readonly string[] XboxFace = { "A", "B", "X", "Y" };
    private static readonly string[] PlayStationFace = { "Cross", "Circle", "Square", "Triangle" };
    private static readonly string[] NintendoFace = { "B", "A", "Y", "X" };

    /// <summary>
    /// What a screen reader or the narrator says for a button: the same control
    /// name the glyph is drawn from ("ENTER" -> "Enter", "BUTTONSOUTH" on a
    /// PlayStation pad -> "Cross"). <paramref name="deviceOrSheet"/> is a device
    /// kind or sprite sheet name; it only matters for face buttons.
    /// </summary>
    public static string SpokenName(string name, string deviceOrSheet)
    {
        if (string.IsNullOrEmpty(name))
        {
            return "";
        }
        string key = name.ToUpperInvariant();
        if (SpokenNames.TryGetValue(key, out string spoken))
        {
            return spoken;
        }

        int face = key == "BUTTONSOUTH" ? 0 : key == "BUTTONEAST" ? 1 : key == "BUTTONWEST" ? 2 : key == "BUTTONNORTH" ? 3 : -1;
        if (face >= 0)
        {
            string family = (deviceOrSheet ?? "").ToLowerInvariant();
            string[] labels = family.StartsWith("ps") ? PlayStationFace
                : family.Contains("switch") ? NintendoFace
                : XboxFace;
            return labels[face];
        }

        // Letters, digits and anything unmapped are read as they are named.
        return name;
    }

    private static string TextChip(string content)
    {
        return $"<mark=#FFFFFF29><b> {content} </b></mark>";
    }

    #endregion

    #region Glyph lookup

    private static readonly Dictionary<string, TMP_SpriteAsset> SheetCache =
        new Dictionary<string, TMP_SpriteAsset>();

    private static readonly Dictionary<string, Dictionary<string, string>> GlyphIndexCache =
        new Dictionary<string, Dictionary<string, string>>();

    /// <summary>
    /// Rewrites applied in order, so the longest control name wins: a Quest
    /// thumbstick click has to become STICKPRESS before THUMBSTICK becomes STICK.
    /// </summary>
    private static readonly string[][] FragmentAliases =
    {
        // Quest: the sheets use the shorter gamepad words for the thumbstick.
        new[] { "THUMBSTICKCLICKED", "STICKPRESS" },
        new[] { "THUMBSTICKTOUCHED", "STICKPRESS" },
        new[] { "THUMBSTICK", "STICK" },
        // Quest: the capacitive sensors sit on buttons the sheets already draw,
        // so a touch binding borrows the art of the press.
        new[] { "PRIMARYTOUCHED", "PRIMARYBUTTON" },
        new[] { "SECONDARYTOUCHED", "SECONDARYBUTTON" },
        new[] { "TRIGGERTOUCHED", "TRIGGERPRESSED" },
        // A pad Unity treats as a generic HID reports its d-pad as a hat switch.
        new[] { "HAT/", "DPAD/" },
    };

    /// <summary>
    /// Whole-name equivalents. These cannot be substring rewrites: the keyboard
    /// sheet has a real CONTEXTMENU glyph that a blind MENU rewrite would break.
    /// </summary>
    private static readonly Dictionary<string, string> NameAliases =
        new Dictionary<string, string>
        {
            // The Quest sheet draws the controller menu button as START.
            { "MENU", "START" },
            { "SYSTEM", "START" },
        };

    private static TMP_SpriteAsset LoadSheet(string sheetName)
    {
        if (SheetCache.TryGetValue(sheetName, out var cached))
        {
            return cached;
        }
        var loaded = Resources.Load<TMP_SpriteAsset>(SheetFolder + sheetName);
        SheetCache[sheetName] = loaded;
        return loaded;
    }

    private static string ResolveGlyph(string sheetName, TMP_SpriteAsset sheet, string control)
    {
        var index = GetGlyphIndex(sheetName, sheet);

        foreach (var candidate in Candidates(control))
        {
            string glyph = Lookup(index, candidate);
            if (glyph != null)
            {
                return glyph;
            }
        }
        return null;
    }

    /// <summary>
    /// Names to try for a control, in decreasing fidelity. Glyphs shared by both
    /// XR controllers (START, SELECT) carry no hand, so a handed name that found
    /// nothing is retried without its prefix.
    /// </summary>
    private static IEnumerable<string> Candidates(string control)
    {
        yield return control;
        yield return ApplyFragmentAliases(control);

        if (NameAliases.TryGetValue(control, out var aliased))
        {
            yield return aliased;
        }

        // The sheets name number keys DIGIT1 where the Input System calls the
        // control 1.
        if (control.Length == 1 && control[0] >= '0' && control[0] <= '9')
        {
            yield return "DIGIT" + control;
        }

        string unhanded = StripHand(control);
        if (unhanded == null)
        {
            yield break;
        }

        yield return unhanded;
        yield return ApplyFragmentAliases(unhanded);
        if (NameAliases.TryGetValue(unhanded, out var unhandedAlias))
        {
            yield return unhandedAlias;
        }
    }

    private static string Lookup(Dictionary<string, string> index, string name)
    {
        if (index.TryGetValue(name, out var exact))
        {
            return exact;
        }
        return index.TryGetValue(Normalize(name), out var loose) ? loose : null;
    }

    /// <summary>
    /// Indexes a sheet under both its glyph names and their normalised forms, so
    /// a sheet that spells a control "LEFTSTICK PRESS" or "D-PAD/DOWN" still
    /// answers to the name the Input System produced.
    /// </summary>
    private static Dictionary<string, string> GetGlyphIndex(string sheetName, TMP_SpriteAsset sheet)
    {
        if (GlyphIndexCache.TryGetValue(sheetName, out var cached))
        {
            return cached;
        }

        var index = new Dictionary<string, string>();
        var table = sheet.spriteCharacterTable;
        if (table != null)
        {
            for (int i = 0; i < table.Count; i++)
            {
                string name = table[i].name;
                if (string.IsNullOrEmpty(name))
                {
                    continue;
                }
                index[name] = name;
            }
            for (int i = 0; i < table.Count; i++)
            {
                string name = table[i].name;
                if (string.IsNullOrEmpty(name))
                {
                    continue;
                }
                string normalized = Normalize(name);
                if (!index.ContainsKey(normalized))
                {
                    index[normalized] = name;
                }
            }
        }

        GlyphIndexCache[sheetName] = index;
        return index;
    }

    private static string Normalize(string name)
    {
        var builder = new StringBuilder(name.Length);
        for (int i = 0; i < name.Length; i++)
        {
            char c = name[i];
            if (c == ' ' || c == '-' || c == '_' || c == '/')
            {
                continue;
            }
            builder.Append(char.ToUpperInvariant(c));
        }
        return builder.ToString();
    }

    private static string ApplyFragmentAliases(string control)
    {
        string result = control;
        for (int i = 0; i < FragmentAliases.Length; i++)
        {
            result = result.Replace(FragmentAliases[i][0], FragmentAliases[i][1]);
        }
        return result;
    }

    /// <summary>Removes a LEFT/RIGHT prefix, or returns null if there is none.</summary>
    private static string StripHand(string control)
    {
        if (control.StartsWith("LEFT") && control.Length > 4)
        {
            return control.Substring(4);
        }
        if (control.StartsWith("RIGHT") && control.Length > 5)
        {
            return control.Substring(5);
        }
        return null;
    }

    #endregion
}
