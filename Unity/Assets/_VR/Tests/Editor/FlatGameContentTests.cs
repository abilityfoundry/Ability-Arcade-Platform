using NUnit.Framework;

public class FlatGameContentTests
{
    [TestCase("Monster Mash Flat")]
    [TestCase("Music Cafe Flat")]
    [TestCase("Cloudy Garden Flat")]
    public void ShippedFlatGames_AreStaged(string sceneName)
    {
        Assert.IsTrue(FlatGameContent.IsStagedScene(sceneName));
        Assert.IsTrue(SceneLookup.IsFlatSceneAvailable(sceneName));
    }

    [TestCase("MainMenu Flat")]
    [TestCase("Calibration Flat")]
    [TestCase("Endless Runner Flat")]
    [TestCase("")]
    public void NonStagedScenes_AreNotReportedAsStaged(string sceneName)
    {
        Assert.IsFalse(FlatGameContent.IsStagedScene(sceneName));
    }

    [Test]
    public void WebGlStartupBuild_ContainsOnlyBootstrapScenes()
    {
        CollectionAssert.AreEquivalent(
            new[]
            {
                "Assets/_Flat/Scenes/Calibration Flat.unity",
                "Assets/_Flat/Scenes/MainMenu Flat.unity",
            },
            XogoWebGLBuilder.FlatPlayerScenes);

        foreach (string stagedPath in FlatGameContent.ScenePaths)
        {
            CollectionAssert.DoesNotContain(XogoWebGLBuilder.FlatPlayerScenes, stagedPath);
            CollectionAssert.Contains(XogoWebGLBuilder.FlatScenes, stagedPath);
        }
    }
}
