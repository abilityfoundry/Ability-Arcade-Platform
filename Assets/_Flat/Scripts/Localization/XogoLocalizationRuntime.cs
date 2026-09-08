#if UNITY_WEBGL && !UNITY_EDITOR
public static class XogoLocalizationRuntime
{
}
#else
using System;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;

/// <summary>
/// Stands up Unity Localization when the project has no Localization Settings
/// asset yet (before <c>Xogo/Generate Localization Tables</c> has been run).
/// WebGL players skip this entirely and use <see cref="XogoCopyCatalog"/>.
/// </summary>
public static class XogoLocalizationRuntime
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Install()
    {
        try
        {
            if (LocalizationSettings.Instance == null)
            {
                CreateRuntimeSettings();
                return;
            }

            var available = LocalizationSettings.AvailableLocales;
            if (available != null && available.Locales != null && available.Locales.Count > 0)
            {
                return;
            }
        }
        catch (Exception)
        {
        }
    }

    private static void CreateRuntimeSettings()
    {
        var settings = ScriptableObject.CreateInstance<LocalizationSettings>();
        var locales = new LocalesProvider();
        foreach (string code in XogoCopyCatalog.LocaleCodes)
        {
            locales.AddLocale(Locale.CreateLocale(new LocaleIdentifier(code)));
        }
        settings.SetAvailableLocales(locales);

        var selectors = settings.GetStartupLocaleSelectors();
        selectors.Clear();
        selectors.Add(new PlayerPrefLocaleSelector { PlayerPreferenceKey = XogoLocale.PlayerPrefKey });
        selectors.Add(new SpecificLocaleSelector { LocaleId = new LocaleIdentifier("en") });

        LocalizationSettings.Instance = settings;
    }
}
#endif
