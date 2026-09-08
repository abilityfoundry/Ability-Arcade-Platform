using System;
using UnityEngine;
#if !UNITY_WEBGL || UNITY_EDITOR
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;
#endif

/// <summary>
/// Picks and stores the active language. First launch follows the device
/// language; later launches read PlayerPrefs. Confirming the Settings language
/// row cycles the list so a one-button player can still change it.
///
/// WebGL builds do not reference Unity Localization at all.
/// </summary>
public static class XogoLocale
{
    public const string PlayerPrefKey = "Xogo.Locale";

    public static event Action Changed;

    public static bool UseCatalogOnly
    {
        get
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            return true;
#else
            return false;
#endif
        }
    }

    public static void Cycle()
    {
#if !UNITY_WEBGL || UNITY_EDITOR
        try
        {
            var available = LocalizationSettings.AvailableLocales != null
                ? LocalizationSettings.AvailableLocales.Locales
                : null;
            if (available != null && available.Count > 0)
            {
                int index = 0;
                var current = LocalizationSettings.SelectedLocale;
                if (current != null)
                {
                    index = available.IndexOf(current);
                    if (index < 0)
                    {
                        index = 0;
                    }
                }
                index = (index + 1) % available.Count;
                Select(available[index]);
                return;
            }
        }
        catch (Exception)
        {
        }
#endif

        int fallback = (XogoCopy.CurrentLocaleIndex() + 1) % XogoCopyCatalog.LocaleCodes.Length;
        ApplyCode(XogoCopyCatalog.LocaleCodes[fallback]);
    }

#if !UNITY_WEBGL || UNITY_EDITOR
    public static void Select(Locale locale)
    {
        if (locale == null)
        {
            return;
        }
        ApplyCode(locale.Identifier.Code);
        try
        {
            LocalizationSettings.SelectedLocale = locale;
        }
        catch (Exception)
        {
        }
    }
#endif

    public static string CurrentDisplayName()
    {
        string code = CurrentCode();
        return XogoCopy.Get("locale." + code);
    }

    public static string LanguageRowLabel()
    {
        return XogoCopy.Format(XogoCopy.Key.Language, CurrentDisplayName());
    }

    public static string CurrentCode()
    {
        string saved = PlayerPrefs.GetString(PlayerPrefKey, "");
        if (!string.IsNullOrEmpty(saved))
        {
            return saved;
        }

#if !UNITY_WEBGL || UNITY_EDITOR
        try
        {
            var locale = LocalizationSettings.SelectedLocale;
            if (locale != null && !string.IsNullOrEmpty(locale.Identifier.Code))
            {
                return locale.Identifier.Code;
            }
        }
        catch (Exception)
        {
        }
#endif

        return XogoCopyCatalog.LocaleCodes[XogoCopy.IndexFromSystemLanguage()];
    }

    private static void ApplyCode(string code)
    {
        if (string.IsNullOrEmpty(code))
        {
            return;
        }
        PlayerPrefs.SetString(PlayerPrefKey, code);
        PlayerPrefs.Save();
        Changed?.Invoke();
    }
}
