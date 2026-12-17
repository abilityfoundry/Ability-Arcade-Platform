using System;
using UnityEngine;

/// <summary>
/// The Flat shell keeps calibration and the menu in the WebGL player, while
/// game scenes are downloaded as separate Addressables bundles on demand.
/// </summary>
public static class FlatGameContent
{
    public const string MonsterMashScene = "Monster Mash Flat";
    public const string MusicCafeScene = "Music Cafe Flat";
    public const string CloudyGardenScene = "Cloudy Garden Flat";

    public static readonly string[] SceneNames =
    {
        MonsterMashScene,
        MusicCafeScene,
        CloudyGardenScene,
    };

    public static readonly string[] ScenePaths =
    {
        "Assets/_Flat/Scenes/Monster Mash Flat.unity",
        "Assets/_Flat/Scenes/Music Cafe Flat.unity",
        "Assets/_Flat/Scenes/Cloudy Garden Flat.unity",
    };

    public static bool IsStagedScene(string sceneName)
    {
        if (string.IsNullOrEmpty(sceneName))
        {
            return false;
        }

        for (int i = 0; i < SceneNames.Length; i++)
        {
            if (string.Equals(SceneNames[i], sceneName, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }

        return false;
    }

    public static string GroupName(string sceneName)
    {
        return "Flat Game - " + sceneName.Replace(" Flat", "");
    }

    public static Color AccentColor(string sceneName)
    {
        if (string.Equals(sceneName, MonsterMashScene, StringComparison.OrdinalIgnoreCase))
        {
            return new Color32(145, 82, 214, 255);
        }
        if (string.Equals(sceneName, MusicCafeScene, StringComparison.OrdinalIgnoreCase))
        {
            return new Color32(37, 157, 203, 255);
        }
        if (string.Equals(sceneName, CloudyGardenScene, StringComparison.OrdinalIgnoreCase))
        {
            return new Color32(55, 174, 122, 255);
        }
        return new Color32(42, 184, 116, 255);
    }

    public static Color SoftColor(string sceneName)
    {
        if (string.Equals(sceneName, MonsterMashScene, StringComparison.OrdinalIgnoreCase))
        {
            return new Color32(239, 224, 255, 255);
        }
        if (string.Equals(sceneName, MusicCafeScene, StringComparison.OrdinalIgnoreCase))
        {
            return new Color32(218, 242, 250, 255);
        }
        if (string.Equals(sceneName, CloudyGardenScene, StringComparison.OrdinalIgnoreCase))
        {
            return new Color32(222, 247, 230, 255);
        }
        return new Color32(225, 245, 235, 255);
    }

    public static string DisplayName(string sceneName)
    {
        if (string.Equals(sceneName, MonsterMashScene, StringComparison.OrdinalIgnoreCase))
        {
            return XogoCopy.Get(XogoCopy.Key.MonsterMash);
        }
        if (string.Equals(sceneName, MusicCafeScene, StringComparison.OrdinalIgnoreCase))
        {
            return XogoCopy.Get(XogoCopy.Key.MusicCafe);
        }
        if (string.Equals(sceneName, CloudyGardenScene, StringComparison.OrdinalIgnoreCase))
        {
            return XogoCopy.Get(XogoCopy.Key.CloudyGarden);
        }
        return sceneName.Replace(" Flat", "");
    }
}
