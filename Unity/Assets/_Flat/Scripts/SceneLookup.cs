using System;
using System.IO;
using UnityEngine.SceneManagement;

/// <summary>
/// Answers "is this scene actually in the build?" so a missing scene shows a message
/// instead of throwing. Most of the games are not ported to this project yet, and the
/// menu still has to list them.
/// </summary>
public static class SceneLookup
{
    public static bool IsInBuild(string sceneName)
    {
        if (string.IsNullOrEmpty(sceneName))
        {
            return false;
        }
        for (int i = 0; i < SceneManager.sceneCountInBuildSettings; i++)
        {
            string path = SceneUtility.GetScenePathByBuildIndex(i);
            if (IsSceneName(path, sceneName))
            {
                return true;
            }
        }
        return false;
    }

    /// <summary>
    /// True only when <paramref name="sceneName"/> is a scene under
    /// <c>Assets/_Flat</c>. VR scenes that happen to share a short name
    /// (Cloudy Garden, Endless Runner) must not count.
    /// </summary>
    public static bool IsFlatSceneInBuild(string sceneName)
    {
        if (string.IsNullOrEmpty(sceneName))
        {
            return false;
        }
        for (int i = 0; i < SceneManager.sceneCountInBuildSettings; i++)
        {
            string path = SceneUtility.GetScenePathByBuildIndex(i);
            if (IsSceneName(path, sceneName) &&
                path.IndexOf("/_Flat/", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                return true;
            }
        }
        return false;
    }

    /// <summary>
    /// A Flat scene is available when it is either compiled into the player or
    /// registered as staged game content. WebGL intentionally keeps staged game
    /// scenes out of the player build so they download only when selected.
    /// </summary>
    public static bool IsFlatSceneAvailable(string sceneName)
    {
        return IsFlatSceneInBuild(sceneName) || FlatGameContent.IsStagedScene(sceneName);
    }

    private static bool IsSceneName(string path, string sceneName)
    {
        return string.Equals(Path.GetFileNameWithoutExtension(path), sceneName,
                             StringComparison.OrdinalIgnoreCase);
    }
}
