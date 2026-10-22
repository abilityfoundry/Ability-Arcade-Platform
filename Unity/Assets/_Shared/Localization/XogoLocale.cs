using System;
using UnityEngine;

/// <summary>
/// Stores the active language and notifies listeners.
/// Confirming the Settings Language row cycles the five locales so a
/// one-button player can still change it.
///
/// First launch (and every Editor Play Mode) starts at English. Player builds
/// remember the last choice in <see cref="PlayerPrefs"/>; VR and Flat use
/// different keys so one shell cannot overwrite the other in this project.
/// The Editor does not persist: Play Mode changes live only for that session.
/// </summary>
public static class XogoLocale
{
    public const string DefaultCode = "en";

    /// <summary>
    /// VR and Flat must not share a key: the Editor is one Unity product, so
    /// <see cref="PlayerPrefs"/> would otherwise leak a language from one shell
    /// into the other. Chosen at runtime from the active scene.
    /// </summary>
    public static string PlayerPrefKey =>
        XogoShell.IsFlat ? "Xogo.Locale.Flat" : "Xogo.Locale";

    public static event Action Changed;

    /// <summary>
    /// WebGL (and VR) look up copy from <see cref="XogoCopyCatalog"/> only.
    /// The Flat editor/standalone shell still waits on Unity Localization Addressables.
    /// </summary>
    public static bool UseCatalogOnly
    {
        get
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            return true;
#else
            return !XogoShell.IsFlat;
#endif
        }
    }

    private static string sessionCode;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetSession()
    {
        sessionCode = null;
#if UNITY_EDITOR
        PlayerPrefs.DeleteKey("Xogo.Locale");
        PlayerPrefs.DeleteKey("Xogo.Locale.Flat");
#endif
    }

    public static void Cycle()
    {
        int fallback = (XogoCopy.CurrentLocaleIndex() + 1) % XogoCopyCatalog.LocaleCodes.Length;
        ApplyCode(XogoCopyCatalog.LocaleCodes[fallback]);
    }

    public static string CurrentDisplayName()
    {
        return XogoCopy.Get("locale." + CurrentCode());
    }

    public static string LanguageRowLabel()
    {
        return XogoCopy.Format(XogoCopy.Key.Language, CurrentDisplayName());
    }

    public static string CurrentCode()
    {
        if (!string.IsNullOrEmpty(sessionCode))
        {
            return sessionCode;
        }

#if !UNITY_EDITOR
        string saved = PlayerPrefs.GetString(PlayerPrefKey, "");
        if (!string.IsNullOrEmpty(saved))
        {
            return saved;
        }
#endif
        return DefaultCode;
    }

    /// <summary>True once a language was chosen on this device (or this Play Mode session).</summary>
    public static bool HasDeviceChoice
    {
        get
        {
            if (!string.IsNullOrEmpty(sessionCode))
            {
                return true;
            }
#if !UNITY_EDITOR
            return !string.IsNullOrEmpty(PlayerPrefs.GetString(PlayerPrefKey, ""));
#else
            return false;
#endif
        }
    }

    /// <summary>
    /// Applies a locale stored on PlayerSave only when this device has no choice
    /// yet. Saves default to "en", so loading a Player (now often automatic, in
    /// the middle of calibration) must not undo the language picked on the
    /// headset; that language is written back to the save on the next save.
    /// </summary>
    public static void ApplySavedCode(string code)
    {
        if (string.IsNullOrEmpty(code) || HasDeviceChoice)
        {
            return;
        }

        ApplyCode(code);
    }

    private static void ApplyCode(string code)
    {
        if (string.IsNullOrEmpty(code))
        {
            return;
        }

        sessionCode = code;
#if !UNITY_EDITOR
        PlayerPrefs.SetString(PlayerPrefKey, code);
        PlayerPrefs.Save();
#endif
        Changed?.Invoke();
    }
}
