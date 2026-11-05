using System.IO;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEditor;

public class FlatSceneRuntimeTests
{
    /// <summary>
    /// A Flat scene with GameplayInput but no GameManager has no saved progress or
    /// music when entered first. After a scene that does have one, its GameManager
    /// persists but this scene's input stays alive beside it, so every press fires twice.
    /// </summary>
    [Test]
    public void FlatGameplayScenes_HaveGameManagerWhereverTheyHaveGameplayInput()
    {
        string inputGuid = AssetDatabase.AssetPathToGUID("Assets/_VR/Scripts/General/GameplayInput.cs");
        string managerGuid = AssetDatabase.AssetPathToGUID("Assets/_VR/Scripts/General/GameManager.cs");
        Assert.IsNotEmpty(inputGuid);
        Assert.IsNotEmpty(managerGuid);

        int gameplayScenes = 0;
        foreach (string scene in XogoWebGLBuilder.FlatScenes)
        {
            string yaml = File.ReadAllText(scene);
            if (!yaml.Contains("guid: " + inputGuid))
            {
                continue;
            }

            gameplayScenes++;
            StringAssert.Contains("guid: " + managerGuid, yaml, scene + " has GameplayInput but no GameManager.");
        }

        Assert.Greater(gameplayScenes, 0, "No Flat scene with GameplayInput was found.");
    }

    /// <summary>
    /// With no XR subsystem, XROrigin leaves Camera Offset where the scene put it and
    /// ignores Camera Y Offset. With one, it applies Camera Y Offset instead. The two
    /// must match or the same Flat scene shows a different view on each.
    /// </summary>
    [Test]
    public void FlatScenes_WithXrOrigin_HaveOneCameraHeight()
    {
        const string prefab = "612ab8de2469b40dd8ff47d1a5c156ab";
        const string cameraOffsetTransform = "2817419587991293664";
        const string xrOriginComponent = "5594337001503151940";

        int scenes = 0;
        foreach (string scene in XogoWebGLBuilder.FlatScenes)
        {
            string yaml = File.ReadAllText(scene);
            if (!yaml.Contains("guid: " + prefab))
            {
                continue;
            }

            scenes++;
            string height = Override(yaml, prefab, cameraOffsetTransform, "m_LocalPosition.y");
            string offset = Override(yaml, prefab, xrOriginComponent, "m_CameraYOffset");
            Assert.AreEqual(height, offset, scene + ": Camera Offset height and Camera Y Offset differ.");
        }

        Assert.Greater(scenes, 0, "No Flat scene with the XR Origin prefab was found.");
    }

    private static string Override(string yaml, string prefab, string target, string property)
    {
        Match match = Regex.Match(yaml,
            $@"target: \{{fileID: {target}, guid: {prefab}, type: 3\}}\s+propertyPath: {Regex.Escape(property)}\s+value: (\S+)");
        Assert.IsTrue(match.Success, $"No override of {property} on {target}.");
        return match.Groups[1].Value;
    }
}
