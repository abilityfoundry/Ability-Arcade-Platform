using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Swaps baked English word-art sprites for the current language. Shared by VR
/// and Flat; English keeps the original inspector sprite. The variants are
/// referenced by a <see cref="LocalizedWordArt"/> in each scene that uses them,
/// not loaded from Resources, so they never ship with the menu.
/// </summary>
public static class XogoLocalizedSprite
{
    /// <summary>Folder holding the variants, named "&lt;stem&gt;_&lt;locale&gt;.png".</summary>
    public const string Folder = "Assets/_Shared/Localization/WordArt";

    /// <summary>Every word-art sprite (by its English sprite's name) and its variants' file stem.</summary>
    public static readonly IReadOnlyDictionary<string, string> StemBySpriteName =
        new Dictionary<string, string>
        {
            { "MusicCafe_Good", "music_good" },
            { "MusicCafe_Great", "music_great" },
            { "MusicCafe_Perfect", "music_perfect" },
            { "MusicCafe_Squeeze", "music_squeeze" },
            { "Click to Start", "click_to_start" },
            { "Monster Mash Start", "mash_start" },
            { "UI_NextLevel", "ui_next_level" },
            { "UI_Continue", "ui_continue" },
            { "UI_Levels", "ui_levels" },
            { "UI_Quit", "ui_quit" },
            { "UI_Replay", "ui_replay" },
            { "UI_Menu", "ui_menu" },
        };

    public static Sprite Resolve(Sprite source)
    {
        if (source == null)
        {
            return null;
        }
        int index = XogoCopy.CurrentLocaleIndex();
        if (index <= 0 || index >= XogoCopyCatalog.LocaleCodes.Length)
        {
            return source;
        }
        if (!StemBySpriteName.ContainsKey(source.name))
        {
            return source;
        }
        Sprite localized = LocalizedWordArt.Find(source.name, index);
        return localized != null ? localized : source;
    }

    public static bool IsWordArt(Sprite source)
    {
        return source != null && StemBySpriteName.ContainsKey(source.name);
    }
}
