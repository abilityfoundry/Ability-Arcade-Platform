using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Swaps baked English word-art sprites for a locale variant loaded from
/// Resources/LocalizedSprites. Shared by VR and Flat; English keeps the
/// original inspector sprite.
/// </summary>
public static class XogoLocalizedSprite
{
    private static readonly Dictionary<string, string> ResourceStemBySpriteName =
        new Dictionary<string, string>
        {
            { "MusicCafe_Good", "LocalizedSprites/music_good" },
            { "MusicCafe_Great", "LocalizedSprites/music_great" },
            { "MusicCafe_Perfect", "LocalizedSprites/music_perfect" },
            { "MusicCafe_Squeeze", "LocalizedSprites/music_squeeze" },
            { "Click to Start", "LocalizedSprites/click_to_start" },
            { "Monster Mash Start", "LocalizedSprites/mash_start" },
            { "UI_NextLevel", "LocalizedSprites/ui_next_level" },
            { "UI_Continue", "LocalizedSprites/ui_continue" },
            { "UI_Levels", "LocalizedSprites/ui_levels" },
            { "UI_Quit", "LocalizedSprites/ui_quit" },
            { "UI_Replay", "LocalizedSprites/ui_replay" },
            { "UI_Menu", "LocalizedSprites/ui_menu" },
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
        if (!ResourceStemBySpriteName.TryGetValue(source.name, out string stem))
        {
            return source;
        }
        Sprite loaded = Resources.Load<Sprite>(stem + "_" + XogoCopyCatalog.LocaleCodes[index]);
        return loaded != null ? loaded : source;
    }

    public static bool IsWordArt(Sprite source)
    {
        return source != null && ResourceStemBySpriteName.ContainsKey(source.name);
    }
}
