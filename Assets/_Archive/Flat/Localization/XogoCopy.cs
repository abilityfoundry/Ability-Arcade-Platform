using UnityEngine;

/// <summary>
/// Looks up player-facing copy from the Unity Localization string table
/// <c>Xogo</c>. English is also kept here so the game still has text if the
/// table has not been generated yet (first import, missing Addressables).
/// </summary>
public static class XogoCopy
{
    public const string Table = "Xogo";

    /// <summary>
    /// Keys live in <see cref="XogoCopyKeys"/> under <c>Assets/_Shared</c> so the VR
    /// project and the Flat shell cannot drift apart. Inherited constants keep every
    /// existing <c>XogoCopy.Key.Something</c> call site working.
    /// </summary>
    public sealed class Key : XogoCopyKeys
    {
        private Key() { }
    }

    public static bool IsReady { get; private set; }

#if UNITY_WEBGL && !UNITY_EDITOR
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void ReadyForWebGL()
    {
        IsReady = true;
    }
#endif

    public static string Get(string key)
    {
        if (string.IsNullOrEmpty(key))
        {
            return "";
        }
        return FromCatalog(key);
    }

    public static System.Collections.IEnumerator WhenReady()
    {
        float deadline = Time.realtimeSinceStartup + 8f;
        while (!IsReady && Time.realtimeSinceStartup < deadline)
        {
            yield return null;
        }
        if (!IsReady)
        {
            MarkReady();
        }
    }

    public static void MarkReady()
    {
        IsReady = true;
    }

    public static int IndexFromSystemLanguage()
    {
        return IndexFromCode("", "", Application.systemLanguage);
    }

    public static int CurrentLocaleIndex()
    {
        string code = "";
        string localeName = "";
#if !UNITY_WEBGL || UNITY_EDITOR
        try
        {
            var locale = UnityEngine.Localization.Settings.LocalizationSettings.SelectedLocale;
            if (locale != null)
            {
                code = locale.Identifier.Code ?? "";
                localeName = locale.LocaleName ?? "";
            }
        }
        catch (System.Exception)
        {
        }
#endif

        if (string.IsNullOrEmpty(code))
        {
            code = PlayerPrefs.GetString(XogoLocale.PlayerPrefKey, "");
        }
        return IndexFromCode(code, localeName, Application.systemLanguage);
    }

    public static string Format(string key, params object[] args)
    {
        string pattern = Get(key);
        try
        {
            return args == null || args.Length == 0 ? pattern : string.Format(pattern, args);
        }
        catch (System.FormatException)
        {
            return pattern;
        }
    }

    public static string Item(string itemTag)
    {
        if (string.IsNullOrEmpty(itemTag))
        {
            return "";
        }
        string key = "item." + itemTag.Trim().ToLowerInvariant().Replace(' ', '_');
        string localized = Get(key);
        return localized == key ? itemTag : localized;
    }

    public static string FromCatalog(string key)
    {
        if (!XogoCopyCatalog.Entries.TryGetValue(key, out var row) || row.Length == 0)
        {
            return XogoCopyCatalog.English(key);
        }
        int index = CurrentLocaleIndex();
        return index < row.Length ? row[index] : row[0];
    }

    private static int IndexFromCode(string code, string localeName, SystemLanguage system)
    {
        string c = (code ?? "").ToLowerInvariant();
        string n = (localeName ?? "").ToLowerInvariant();

        if (c.StartsWith("zh-hant") || c.StartsWith("zh-tw") || c.StartsWith("zh-hk") ||
            n.Contains("traditional") || n.Contains("zh-hant"))
        {
            return 2;
        }
        if (c.StartsWith("zh-hans") || c.StartsWith("zh-cn") || c.StartsWith("zh-sg") ||
            n.Contains("simplified") || n.Contains("zh-hans") || c == "zh")
        {
            return 1;
        }
        if (c.StartsWith("ja") || n.Contains("japanese") || n.Contains("日本語"))
        {
            return 3;
        }
        if (c.StartsWith("es") || n.Contains("spanish") || n.Contains("español"))
        {
            return 4;
        }
        if (c.StartsWith("en"))
        {
            return 0;
        }

        switch (system)
        {
            case SystemLanguage.ChineseTraditional:
                return 2;
            case SystemLanguage.ChineseSimplified:
            case SystemLanguage.Chinese:
                return 1;
            case SystemLanguage.Japanese:
                return 3;
            case SystemLanguage.Spanish:
                return 4;
            default:
                return 0;
        }
    }
}
