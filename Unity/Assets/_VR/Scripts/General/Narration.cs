using System.Threading.Tasks;
using UnityEngine;
using LeastSquares.Overtone;

/// <summary>
/// Single entry point for focus accessibility and informational announcements.
/// WebGL uses browser-native DOM/ARIA and optional Web Speech. Quest and the Mac
/// Editor VR shell use offline real-time speech; other players use Unity Accessibility.
/// The preserved Overtone path is enabled by the explicit
/// ABILITY_ARCADE_OVERTONE_NARRATION build define outside WebGL.
/// <para>
/// Call sites used to spell out
/// <c>GameManager.TTCControler.GetComponent&lt;OvertoneManager&gt;().ReadText()</c>
/// and guard it with their own <c>if (GameManager.isTTSOn)</c>. That repeated the
/// component lookup, repeated the on/off check, and threw a NullReferenceException
/// whenever the Overtone prefab had not been instantiated yet.
/// </para>
/// <para>
/// Everything routes through here instead. The narrator-off check lives inside, so
/// callers only add conditions that are genuinely their own. When the Flat shell needs
/// narration it can swap this one file rather than every call site.
/// </para>
/// </summary>
public static class Narration
{
    public static bool UsesRealtimeSpeech
    {
        get
        {
#if ABILITY_ARCADE_OVERTONE_NARRATION || (UNITY_WEBGL && !UNITY_EDITOR)
            return false;
#elif UNITY_ANDROID && !UNITY_EDITOR
            return !XogoShell.IsFlat;
#elif UNITY_EDITOR_OSX
            return !XogoShell.IsFlat;
#else
            return false;
#endif
        }
    }

    // Explicit build-time rollback for Quest; WebGL never instantiates Overtone.
    public static bool UsesUnityAccessibility
    {
        get
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            return true;
#elif ABILITY_ARCADE_OVERTONE_NARRATION
            return false;
#else
            return !UsesRealtimeSpeech;
#endif
        }
    }

    public static void Initialize()
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        WebGLAccessibilityBridge.EnsureInitialized();
#else
        if (UsesRealtimeSpeech)
            RealtimeSpeech.EnsureInitialized();
        else if (UsesUnityAccessibility)
            UnityAccessibilityNarration.EnsureInitialized();
#endif
    }

    private static OvertoneManager cachedManager;
    private static GameObject cachedHost;

    /// <summary>
    /// The live OvertoneManager, or null when the Overtone prefab is not spawned.
    /// Re-resolved whenever GameManager swaps the host GameObject.
    /// </summary>
    private static OvertoneManager Manager
    {
        get
        {
            GameObject host = GameManager.TTCControler;
            if (host == null)
            {
                cachedManager = null;
                cachedHost = null;
                return null;
            }

            if (cachedHost != host || cachedManager == null)
            {
                cachedHost = host;
                cachedManager = host.GetComponent<OvertoneManager>();
            }

            return cachedManager;
        }
    }

    /// <summary>True when narration is switched on and the TTS voice is ready to speak.</summary>
    public static bool IsAvailable
    {
        get
        {
            if (!GameManager.isTTSOn)
            {
                return false;
            }

#if UNITY_WEBGL && !UNITY_EDITOR
            return true;
#else
            if (UsesRealtimeSpeech)
                return RealtimeSpeech.IsAvailable;
            if (UsesUnityAccessibility)
                return UnityAccessibilityNarration.IsAvailable;

            OvertoneManager manager = Manager;
            return manager != null
                && manager.ttsPlayer != null
                && manager.ttsPlayer.Voice != null
                && manager.ttsPlayer.Voice.VoiceModel != null;
#endif
        }
    }

    /// <summary>
    /// Reads out the label of <see cref="GameManager.currentButton"/>.
    /// Does nothing when narration is off or nothing is focused.
    /// </summary>
    public static void SpeakCurrentButton()
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        WebGLAccessibilityBridge.Focus(GameManager.currentButton);
        return;
#else
        if (UsesUnityAccessibility)
        {
            UnityAccessibilityNarration.Focus(GameManager.currentButton);
            return;
        }

        if (!IsAvailable)
        {
            return;
        }

        GameObject focused = GameManager.currentButton;
        if (focused == null)
        {
            return;
        }

        var button = focused.GetComponent<BaseButton>();
        if (button == null)
        {
            return;
        }

        // Like the screen-reader paths, an empty tag falls back to the visible label.
        string label = button.tag;
        if (string.IsNullOrWhiteSpace(label) && button.txt != null)
        {
            label = button.txt.text;
        }
        Speak(UnityAccessibilityNarration.CleanText(label));
#endif
    }

    /// <summary>Reads out an arbitrary string. Does nothing when narration is off.</summary>
    public static void Speak(string text)
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        WebGLAccessibilityBridge.Announce(text);
        return;
#else
        if (UsesRealtimeSpeech)
        {
            _ = RealtimeSpeech.SpeakAndWait(text);
            return;
        }
        if (UsesUnityAccessibility)
        {
            UnityAccessibilityNarration.Announce(text);
            return;
        }

        if (string.IsNullOrEmpty(text) || !IsAvailable)
        {
            return;
        }

        SpeakAsync(text);
#endif
    }

    /// <summary>
    /// Submits an informational announcement. This task does not wait for audible
    /// playback: the realtime and legacy Overtone paths await synthesis, while
    /// Unity Accessibility returns after submission.
    /// </summary>
    public static async Task SpeakAndWait(string text)
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        WebGLAccessibilityBridge.Announce(text);
        await Task.CompletedTask;
        return;
#else
        if (UsesRealtimeSpeech)
        {
            await RealtimeSpeech.SpeakAndWait(text);
            return;
        }
        if (UsesUnityAccessibility)
        {
            UnityAccessibilityNarration.Announce(text);
            return;
        }
        if (string.IsNullOrEmpty(text) || !IsAvailable)
        {
            return;
        }

        TTSPlayer player = Manager.ttsPlayer;
        try
        {
            await player.Speak(text);
        }
        catch (System.Exception e)
        {
            Debug.LogWarning($"Narration failed for \"{text}\": {e.Message}");
        }
#endif
    }

    /// <summary>
    /// Fire-and-forget wrapper. Overtone's Speak is awaitable, but callers are Unity
    /// event handlers with nothing to await into, so failures are logged here rather
    /// than being swallowed by an <c>async void</c>.
    /// </summary>
    private static async void SpeakAsync(string text)
    {
        TTSPlayer player = Manager != null ? Manager.ttsPlayer : null;
        if (player == null)
        {
            return;
        }

        try
        {
            await player.Speak(text);
        }
        catch (System.Exception e)
        {
            Debug.LogWarning($"Narration failed for \"{text}\": {e.Message}");
        }
    }

    /// <summary>
    /// Enables or disables the narrator, keeping <see cref="GameManager.isTTSOn"/> and
    /// the Overtone player in sync. Safe to call before Overtone exists.
    /// </summary>
    public static void SetEnabled(bool enabled)
    {
        GameManager.isTTSOn = enabled;

#if UNITY_WEBGL && !UNITY_EDITOR
        WebGLAccessibilityBridge.SetSpeechEnabled(enabled);
        return;
#else
        if (UsesRealtimeSpeech)
        {
            RealtimeSpeech.SetEnabled(enabled);
            return;
        }
        if (UsesUnityAccessibility)
        {
            UnityAccessibilityNarration.RefreshEnabledState();
            return;
        }

        OvertoneManager manager = Manager;
        if (manager != null && manager.ttsPlayer != null)
        {
            manager.ttsPlayer.enabled = enabled;
        }
#endif
    }

    /// <summary>
    /// Drops the cached component so a play session never starts holding a reference
    /// to an Overtone host from the previous run.
    /// </summary>
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetCache()
    {
        cachedManager = null;
        cachedHost = null;
    }
}
