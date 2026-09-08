using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;

/// <summary>
/// Serialized Noto SDF fallbacks often ship with a 0×0 atlas or glyphs that
/// point at a missing atlas. Rebuild them in memory from the source OTF so
/// TMP can add CJK at runtime instead of drawing tofu.
/// </summary>
public static class TmpFallbackSanitizer
{
    private static bool ran;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        ran = false;
    }

    /// <summary>
    /// TMP fallbacks are rebuilt for every player so CJK copy is not tofu.
    /// </summary>
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void AutoRun()
    {
        Run();
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void AutoRunAfterScene()
    {
        Run();
    }

    public static void Run()
    {
        if (ran)
        {
            return;
        }

        List<TMP_FontAsset> fallbacks = TMP_Settings.fallbackFontAssets;
        if (fallbacks == null)
        {
            return;
        }

        var rebuilt = new List<TMP_FontAsset>();
        var usedSources = new HashSet<int>();

        for (int i = 0; i < fallbacks.Count; i++)
        {
            AddRebuilt(rebuilt, usedSources, fallbacks[i]);
        }

        CjkSourceFonts sources = Resources.Load<CjkSourceFonts>("CjkSourceFonts");
        if (sources != null && sources.fonts != null)
        {
            for (int i = 0; i < sources.fonts.Length; i++)
            {
                AddFromFont(rebuilt, usedSources, sources.fonts[i]);
            }
        }

        if (rebuilt.Count == 0)
        {
            return;
        }

        string catalog = CatalogCharacters();
        fallbacks.Clear();
        for (int i = 0; i < rebuilt.Count; i++)
        {
            if (!string.IsNullOrEmpty(catalog))
            {
                rebuilt[i].HasCharacters(catalog, out uint[] _, false, true);
            }
            fallbacks.Add(rebuilt[i]);
        }

        ran = true;
    }

    private static void AddRebuilt(
        List<TMP_FontAsset> rebuilt, HashSet<int> usedSources, TMP_FontAsset existing)
    {
        if (existing == null)
        {
            return;
        }

        Font source = existing.sourceFontFile;
        if (source == null)
        {
            return;
        }

        AddFromFont(rebuilt, usedSources, source);
    }

    private static void AddFromFont(
        List<TMP_FontAsset> rebuilt, HashSet<int> usedSources, Font source)
    {
        if (source == null || !usedSources.Add(source.GetInstanceID()))
        {
            return;
        }

        TMP_FontAsset fresh = TMP_FontAsset.CreateFontAsset(
            source, 90, 9, GlyphRenderMode.SDFAA, 1024, 1024,
            AtlasPopulationMode.Dynamic, true);
        if (fresh == null)
        {
            usedSources.Remove(source.GetInstanceID());
            return;
        }

        fresh.name = source.name + " SDF Runtime";
        rebuilt.Add(fresh);
    }

    private static string CatalogCharacters()
    {
        var seen = new HashSet<char>();
        var sb = new StringBuilder();
        foreach (var pair in XogoCopyCatalog.Entries)
        {
            string[] cells = pair.Value;
            if (cells == null)
            {
                continue;
            }
            for (int i = 0; i < cells.Length; i++)
            {
                string text = cells[i];
                if (string.IsNullOrEmpty(text))
                {
                    continue;
                }
                for (int c = 0; c < text.Length; c++)
                {
                    if (seen.Add(text[c]))
                    {
                        sb.Append(text[c]);
                    }
                }
            }
        }
        return sb.ToString();
    }
}
