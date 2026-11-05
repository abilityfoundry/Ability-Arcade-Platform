using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;

/// <summary>
/// Flat scenes only load by name in Play mode when Build Settings lists them, but that
/// list belongs to the VR build. So when Play starts from a Flat scene, this swaps the
/// Flat scenes in and puts the VR list back when Play stops. Nobody has to edit
/// Build Settings by hand to test Flat, and it cannot end up committed that way.
/// </summary>
[InitializeOnLoad]
public static class FlatPlayModeScenes
{
    private const string SavedListKey = "Xogo.FlatPlayModeScenes.SavedList";

    static FlatPlayModeScenes()
    {
        EditorApplication.playModeStateChanged += OnPlayModeChanged;

        // Also recovers the list if a domain reload interrupted the last Play session.
        if (!EditorApplication.isPlayingOrWillChangePlaymode)
        {
            RestoreVrList();
        }
    }

    private static void OnPlayModeChanged(PlayModeStateChange state)
    {
        if (state == PlayModeStateChange.ExitingEditMode &&
            XogoShell.SceneIsFlat(EditorSceneManager.GetActiveScene()))
        {
            UseFlatList();
        }
        else if (state == PlayModeStateChange.EnteredEditMode)
        {
            RestoreVrList();
        }
    }

    private static void UseFlatList()
    {
        EditorBuildSettingsScene[] saved = EditorBuildSettings.scenes;
        SessionState.SetString(SavedListKey,
            string.Join("\n", saved.Select(scene => (scene.enabled ? "1" : "0") + scene.path)));

        var scenes = new List<EditorBuildSettingsScene>();
        foreach (string path in XogoWebGLBuilder.FlatScenes)
        {
            scenes.Add(new EditorBuildSettingsScene(path, true));
        }
        EditorBuildSettings.scenes = scenes.ToArray();
    }

    private static void RestoreVrList()
    {
        string saved = SessionState.GetString(SavedListKey, "");
        if (saved.Length == 0)
        {
            return;
        }

        SessionState.EraseString(SavedListKey);
        EditorBuildSettings.scenes = saved.Split('\n')
            .Select(line => new EditorBuildSettingsScene(line.Substring(1), line[0] == '1'))
            .ToArray();
    }
}
