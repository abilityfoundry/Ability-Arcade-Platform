using System.Collections.Generic;
using TMPro;
using UnityEngine;

/// <summary>
/// Flat-screen port of the VR project's DynamicButtonIcon. It composes
/// prefix + bound-button icon + suffix into a TMP label, picking the sprite sheet
/// that matches the device the player bound. If the sheet has no glyph for that control
/// the name is drawn as a highlighted text chip instead, so nothing ever renders
/// as a missing sprite.
/// </summary>
[RequireComponent(typeof(TextMeshProUGUI))]
public class DynamicButtonLabel : MonoBehaviour
{
    /// <summary>Resources-relative folder holding the TMP sprite sheets.</summary>
    private const string SheetFolder = "Sprite Assets/";

    [Header("Composition")]
    public string prefix = "";
    public string suffix = "";

    [Tooltip("Show the primary button when on, the secondary button when off.")]
    public bool isPrimary = true;

    [Tooltip("Skip the button icon entirely and just show prefix + suffix.")]
    public bool noIcon;

    [Header("Icon style")]
    [Tooltip("Draw the bound control as an inline sprite when a matching sheet exists.")]
    public bool useSpriteIcons = true;

    [Tooltip("Highlight colour behind the button name when falling back to text.")]
    public Color chipColor = new Color(1f, 1f, 1f, 0.16f);

    [Tooltip("Placeholder shown before anything is bound.")]
    public string unboundPlaceholder = "...";

    private TextMeshProUGUI target;
    private string lastRendered;
    private TMP_SpriteAsset appliedSheet;

    private static readonly Dictionary<string, TMP_SpriteAsset> SheetCache =
        new Dictionary<string, TMP_SpriteAsset>();

    private void Awake()
    {
        target = GetComponent<TextMeshProUGUI>();
    }

    private void OnEnable()
    {
        InputProfile.Changed += Refresh;
        Refresh();
    }

    private void OnDisable()
    {
        InputProfile.Changed -= Refresh;
    }

    public void Refresh()
    {
        if (target == null)
        {
            target = GetComponent<TextMeshProUGUI>();
        }

        string composed = prefix + BuildIcon() + suffix;
        if (composed == lastRendered)
        {
            return;
        }
        lastRendered = composed;
        target.text = composed;
    }

    private string BuildIcon()
    {
        if (noIcon)
        {
            return "";
        }

        // A fixed hint can name several keys at once, e.g. "LEFTARROW|RIGHTARROW".
        if (fixedControl != null && fixedControl.IndexOf('|') >= 0)
        {
            var glyphs = new System.Text.StringBuilder();
            foreach (string part in fixedControl.Split('|'))
            {
                glyphs.Append(BuildIconFor(part, fixedDevice));
            }
            return glyphs.ToString();
        }

        return BuildIconFor(GetBoundControlName(), GetBoundDevice());
    }

    private string BuildIconFor(string control, string device)
    {
        if (string.IsNullOrEmpty(control))
        {
            return TextChip(unboundPlaceholder);
        }

        if (useSpriteIcons)
        {
            var sheet = ResolveSheet(device);
            string glyph = sheet != null ? ResolveGlyph(sheet, control) : null;
            if (glyph != null)
            {
                // The sheet is assigned to the component, so the tag needs no sheet name.
                if (appliedSheet != sheet)
                {
                    target.spriteAsset = sheet;
                    appliedSheet = sheet;
                }
                return $"<sprite name=\"{glyph}\">";
            }
        }

        return TextChip(control);
    }

    private string TextChip(string content)
    {
        string hex = ColorUtility.ToHtmlStringRGBA(chipColor);
        return $"<mark=#{hex}><b> {content} </b></mark>";
    }

    /// <summary>
    /// Maps a device to its sprite sheet, mirroring the VR project's device switch.
    /// A generic gamepad falls back to the Xbox layout, which is the usual convention.
    /// </summary>
    private static string SheetNameForDevice(string device)
    {
        switch ((device ?? "").ToLowerInvariant())
        {
            case "mouse":
            case "keyboard":
                return "Keyboard and Mouse_Grey";
            case "xbox":
            case "gamepad":
                return "XBOX";
            case "ps5":
                return "PS5";
            case "ps4":
                return "PS4";
            case "switch":
                return "Nintendo Switch";
            default:
                return null;
        }
    }

    private static TMP_SpriteAsset ResolveSheet(string device)
    {
        string sheetName = SheetNameForDevice(device);
        if (string.IsNullOrEmpty(sheetName))
        {
            return null;
        }
        if (SheetCache.TryGetValue(sheetName, out var cached))
        {
            return cached;
        }
        var loaded = Resources.Load<TMP_SpriteAsset>(SheetFolder + sheetName);
        SheetCache[sheetName] = loaded;
        return loaded;
    }

    /// <summary>
    /// Glyph names that differ from the control name. The sheets are authored around
    /// gamepad semantics, so a device that exposes the same physical control under a
    /// raw-HID name has to be pointed at the existing art.
    /// </summary>
    private static readonly Dictionary<string, string> GlyphAliases =
        new Dictionary<string, string>
        {
            // The Xbox Adaptive Controller is bound as a generic HID, so its d-pad
            // arrives as a HID hat switch. Same control, different vocabulary.
            { "HAT/UP", "DPAD/UP" },
            { "HAT/DOWN", "DPAD/DOWN" },
            { "HAT/LEFT", "DPAD/LEFT" },
            { "HAT/RIGHT", "DPAD/RIGHT" },
        };

    /// <summary>
    /// Finds the glyph for a control, or null if the sheet has none. Tries the bare
    /// name, then the alias table, then the digit convention: the sheets name number
    /// keys <c>DIGIT1</c> where the Input System calls the control <c>1</c>.
    /// </summary>
    private static string ResolveGlyph(TMP_SpriteAsset sheet, string control)
    {
        if (HasGlyph(sheet, control))
        {
            return control;
        }

        if (GlyphAliases.TryGetValue(control, out var alias) && HasGlyph(sheet, alias))
        {
            return alias;
        }

        if (control.Length == 1 && control[0] >= '0' && control[0] <= '9')
        {
            string digit = "DIGIT" + control;
            if (HasGlyph(sheet, digit))
            {
                return digit;
            }
        }

        return null;
    }

    private static bool HasGlyph(TMP_SpriteAsset sheet, string glyphName)
    {
        var table = sheet.spriteCharacterTable;
        if (table == null)
        {
            return false;
        }
        for (int i = 0; i < table.Count; i++)
        {
            if (table[i].name == glyphName)
            {
                return true;
            }
        }
        return false;
    }

    // Read from InputProfile rather than the calibrator so these labels also work in
    // the main menu, which has no BindingCalibrator in it.
    private string GetBoundControlName()
    {
        if (fixedControl != null)
        {
            return fixedControl;
        }
        return isPrimary ? InputProfile.PrimaryButtonName : InputProfile.SecondaryButtonName;
    }

    private string GetBoundDevice()
    {
        if (fixedControl != null)
        {
            return fixedDevice;
        }
        return isPrimary ? InputProfile.PrimaryDevice : InputProfile.SecondaryDevice;
    }

    // Standard controls name a fixed key (Tab, A) instead of a calibrated button.
    private string fixedControl;
    private string fixedDevice;

    /// <summary>
    /// Shows a named control rather than the player's calibrated one, e.g. "TAB" on
    /// "Keyboard" or "BUTTONSOUTH" on "Xbox". Drawn like any other glyph.
    /// </summary>
    public void ConfigureFixed(string newPrefix, string controlName, string device, string newSuffix)
    {
        fixedControl = controlName ?? "";
        fixedDevice = device ?? "";
        prefix = newPrefix;
        suffix = newSuffix;
        noIcon = false;
        lastRendered = null;
        Refresh();
    }

    /// <summary>Sets prefix/suffix and which binding to show, then redraws immediately.</summary>
    public void Configure(string newPrefix, bool usePrimary, bool hideIcon, string newSuffix)
    {
        fixedControl = null;
        fixedDevice = null;
        prefix = newPrefix;
        suffix = newSuffix;
        isPrimary = usePrimary;
        noIcon = hideIcon;
        lastRendered = null;
        Refresh();
    }
}
