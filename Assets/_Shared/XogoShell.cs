using System;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Which shell is running. VR and Flat compile in the same assemblies; a scene
/// under <c>Assets/_Flat</c> (or named like "MainMenu Flat") starts a Flat
/// session. Once Flat, the session stays Flat so an unmapped game name cannot
/// drop into a VR scene and then return to the VR lobby.
/// </summary>
public static class XogoShell
{
    private static bool? sessionIsFlat;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetSession()
    {
        sessionIsFlat = null;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void CaptureSessionFromLoadedScene()
    {
        if (SceneIsFlat(SceneManager.GetActiveScene()))
        {
            sessionIsFlat = true;
        }
    }

    public static bool IsFlat
    {
        get
        {
            if (sessionIsFlat == true)
            {
                return true;
            }
            return SceneIsFlat(SceneManager.GetActiveScene());
        }
    }

    public static bool SceneIsFlat(Scene scene)
    {
        if (!string.IsNullOrEmpty(scene.path) &&
            scene.path.IndexOf("/_Flat/", StringComparison.OrdinalIgnoreCase) >= 0)
        {
            return true;
        }

        return !string.IsNullOrEmpty(scene.name) && scene.name.EndsWith(" Flat");
    }

    /// <summary>
    /// Maps VR scene names to Flat counterparts while Flat is active.
    /// Names without a Flat port become "<paramref name="sceneName"/> Flat" so
    /// they never resolve to a VR scene in the build.
    /// </summary>
    public static string ResolveSceneName(string sceneName)
    {
        if (!IsFlat || string.IsNullOrEmpty(sceneName))
        {
            return sceneName;
        }

        if (sceneName.EndsWith(" Flat", StringComparison.Ordinal))
        {
            return sceneName;
        }

        switch (sceneName)
        {
            case "Main Menu":
            case "MainMenu":
                return "MainMenu Flat";
            case "Monster Mash":
                return "Monster Mash Flat";
            case "Music Cafe":
                return "Music Cafe Flat";
            case "Calibration":
                return "Calibration Flat";
            default:
                return sceneName + " Flat";
        }
    }
}
