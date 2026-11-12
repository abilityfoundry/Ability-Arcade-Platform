using System;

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
}
