using UnityEngine;

/// <summary>
/// Looks up player-facing copy from <see cref="XogoCopyCatalog"/>.
/// VR does not use the Unity Localization package; Quest builds should not
/// depend on Addressables catalogs.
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

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Ready()
    {
        IsReady = true;
    }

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

    public static int IndexFromSystemLanguage()
    {
        return IndexFromCode("", "", Application.systemLanguage);
    }

    public static int CurrentLocaleIndex()
    {
        return IndexFromCode(XogoLocale.CurrentCode(), "", SystemLanguage.English);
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

    public static string LocalizeExisting(string text)
    {
        if (string.IsNullOrEmpty(text))
        {
            return text ?? "";
        }
        string key = KeyForEnglishOrAny(text);
        return key == null ? text : Get(key);
    }

    public static string KeyForEnglishOrAny(string text)
    {
        if (string.IsNullOrEmpty(text))
        {
            return null;
        }
        string trimmed = Normalize(text);
        if (trimmed.Length == 0)
        {
            return null;
        }
        if (XogoCopyCatalog.EnglishAliases.TryGetValue(trimmed, out string aliasKey))
        {
            return aliasKey;
        }
        string itemKey = null;
        foreach (var pair in XogoCopyCatalog.Entries)
        {
            if (pair.Value == null)
            {
                continue;
            }
            for (int i = 0; i < pair.Value.Length; i++)
            {
                if (string.Equals(Normalize(pair.Value[i]), trimmed, System.StringComparison.Ordinal))
                {
                    if (pair.Key.StartsWith("item.", System.StringComparison.Ordinal))
                    {
                        if (itemKey == null)
                        {
                            itemKey = pair.Key;
                        }
                    }
                    else
                    {
                        return pair.Key;
                    }
                    break;
                }
            }
        }
        return itemKey;
    }

    private static string Normalize(string text)
    {
        if (string.IsNullOrEmpty(text))
        {
            return "";
        }
        string[] parts = text.Split((char[])null, System.StringSplitOptions.RemoveEmptyEntries);
        return string.Join(" ", parts);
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
