using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// The word art one scene uses, in every language. Lives in each game scene, so
/// the art travels with that scene: on the web it downloads with the game, not
/// with the menu. Filled in by Xogo > Localization > Update word art in scenes;
/// <see cref="XogoLocalizedSprite"/> reads it.
/// </summary>
public class LocalizedWordArt : MonoBehaviour
{
    [Serializable]
    public class Entry
    {
        /// <summary>The English sprite the scene is authored with.</summary>
        public Sprite english;

        /// <summary>One per <see cref="XogoCopyCatalog.LocaleCodes"/>; index 0 (English) stays empty.</summary>
        public Sprite[] byLocale = new Sprite[0];
    }

    public List<Entry> entries = new List<Entry>();

    private static readonly List<LocalizedWordArt> Active = new List<LocalizedWordArt>();

    private void OnEnable()
    {
        if (!Active.Contains(this))
        {
            Active.Add(this);
        }
    }

    private void OnDisable()
    {
        Active.Remove(this);
    }

    /// <summary>The variant of the sprite named <paramref name="englishName"/> for a locale, if any loaded scene has it.</summary>
    public static Sprite Find(string englishName, int localeIndex)
    {
        for (int i = Active.Count - 1; i >= 0; i--)
        {
            foreach (Entry entry in Active[i].entries)
            {
                if (entry.english != null && entry.english.name == englishName &&
                    localeIndex < entry.byLocale.Length && entry.byLocale[localeIndex] != null)
                {
                    return entry.byLocale[localeIndex];
                }
            }
        }
        return null;
    }
}
