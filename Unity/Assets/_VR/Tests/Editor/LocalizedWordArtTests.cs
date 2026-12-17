using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEditor;

/// <summary>
/// Word art no longer comes from Resources, so a scene only has a language's
/// variant if its LocalizedWordArt table lists it. Run
/// Xogo > Localization > Update word art in scenes when this fails.
/// </summary>
public class LocalizedWordArtTests
{
    [Test]
    public void WordArtIsNotInAResourcesFolder()
    {
        Assert.IsFalse(XogoLocalizedSprite.Folder.Contains("/Resources"));
        Assert.IsFalse(Directory.Exists("Assets/Resources/LocalizedSprites"));
    }

    [Test]
    public void EveryLanguageVariantExists()
    {
        foreach (string stem in XogoLocalizedSprite.StemBySpriteName.Values)
        {
            for (int i = 1; i < XogoCopyCatalog.LocaleCodes.Length; i++)
            {
                string path = XogoLocalizedSprite.Folder + "/" + stem + "_" + XogoCopyCatalog.LocaleCodes[i] + ".png";
                Assert.IsTrue(File.Exists(path), path);
            }
        }
    }

    [Test]
    public void WordArtSidesAreAMultipleOfFour_SoWebGLCanCompressIt()
    {
        foreach (string guid in AssetDatabase.FindAssets("t:Texture2D", new[] { XogoLocalizedSprite.Folder }))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.GetSourceTextureWidthAndHeight(out int width, out int height);
            Assert.IsTrue(width % 4 == 0 && height % 4 == 0, path + " is " + width + "x" + height);
        }
    }

    [Test]
    public void EverySceneUsingWordArtCarriesAllItsLanguages()
    {
        foreach (string scene in LocalizedWordArtConfigurator.AllScenes())
        {
            var dependencies = AssetDatabase.GetDependencies(scene, true);
            foreach (string english in LocalizedWordArtConfigurator.WordArtUsedBy(scene))
            {
                for (int i = 1; i < XogoCopyCatalog.LocaleCodes.Length; i++)
                {
                    string variant = LocalizedWordArtConfigurator.VariantPath(english, i);
                    Assert.IsTrue(dependencies.Contains(variant), scene + " uses " + english + " but not " + variant);
                }
            }
        }
    }

    [Test]
    public void TheStartupScenesUseNoWordArt()
    {
        foreach (string scene in XogoWebGLBuilder.FlatPlayerScenes)
        {
            CollectionAssert.IsEmpty(LocalizedWordArtConfigurator.WordArtUsedBy(scene), scene);
        }
    }
}
