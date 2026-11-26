using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.Build;
using UnityEditor.AddressableAssets.Build;
using UnityEditor.AddressableAssets.Settings;
using UnityEngine;

/// <summary>
/// Builds only Flat scenes into Website/public/game/ (outside this Unity/ project)
/// for the website /play iframe.
/// Does not change the VR Editor Build Settings scene list.
/// Drop an empty file at Temp/xogo-build-webgl to run from the open Editor.
/// </summary>
[InitializeOnLoad]
public static class XogoWebGLBuilder
{
    private const string VoiceResources = "Assets/Overtone/Resources/";
    private const string VoiceExcluded = "Assets/Overtone/Editor/";
    private static readonly string[] VoiceFiles =
    {
        "en-us-amy-medium.bytes",
        "en-us-amy-medium.config.json"
    };
    // Third-party Resources folders the web game never loads by name. Unity ships
    // everything in a Resources folder, so these 3D textures were downloaded on
    // every first visit. Renamed for the WebGL build only; direct references
    // are by GUID and keep working.
    private static readonly string[] WebGLUnusedResources =
    {
        "Assets/All Assets/Low Poly Underwater Scene Assets/Lunar Landscape 3D/Resources",
        "Assets/All Assets/SineVFX/TranslucentCrystals/Resources",
        "Assets/All Assets/TextMesh Pro/Examples & Extras/Resources",
        // The headset's pointing glove; the 2D shell never shows the ray.
        "Assets/_VR/Art/PointingGlove/Resources",
    };
    private const string ExcludedResourcesName = "ResourcesExcludedFromWebGL";

    // Large UI art that was shipped uncompressed: the button icon sheets (most of
    // the startup download) and the localized word art (in each game's download).
    // Compressed for WebGL only, at full size: icon positions are stored in pixels
    // of the original sheet. DXT needs sides that are a multiple of 4.
    private static readonly string[] WebGLCompressedFolders =
    {
        "Assets/All Assets/TextMesh Pro/Resources/Sprite Assets",
        XogoLocalizedSprite.Folder,
    };
    private const int WebGLCrunchQuality = 75;

    public static readonly string[] FlatPlayerScenes =
    {
        "Assets/_Flat/Scenes/Calibration Flat.unity",
        "Assets/_Flat/Scenes/MainMenu Flat.unity",
    };

    // All Flat scenes, including staged content. Editor tests use this list;
    // only FlatPlayerScenes are compiled into the WebGL startup build.
    public static readonly string[] FlatScenes =
    {
        "Assets/_Flat/Scenes/Calibration Flat.unity",
        "Assets/_Flat/Scenes/MainMenu Flat.unity",
        "Assets/_Flat/Scenes/Monster Mash Flat.unity",
        "Assets/_Flat/Scenes/Music Cafe Flat.unity",
        "Assets/_Flat/Scenes/Cloudy Garden Flat.unity",
    };

    public const string OutputPath = "../Website/public/game";
    public const string RequestPath = "Temp/xogo-build-webgl";
    public const string ResultPath = "Temp/xogo-webgl-build-result.txt";

    // Local test build: the whole game, including the staged bundles, served from
    // one folder on this machine. Nothing is uploaded and Website/public/game is
    // left alone. Serve LocalTestRoot on LocalTestPort and open /game/.
    public const string LocalTestRoot = "Builds/WebGL-LocalTest";
    public const string LocalTestPort = "8791";
    public const string LocalTestAddressablesUrl =
        "http://localhost:" + LocalTestPort + "/Addressables/[BuildTarget]";
    private const string ProductionAssetsLine =
        "var remoteAssetsUrl = \"https://assets.abilityarcade.com/\" + (location.hostname.indexOf(\"staging.\") === 0 ? \"staging/\" : \"\") + \"Build\";";
    private const string LocalAssetsLine = "var remoteAssetsUrl = \"Build\";";

    private static bool _building;

    static XogoWebGLBuilder()
    {
        EditorApplication.update += Tick;
    }

    private static void Tick()
    {
        // Recover a voice or Resources folders left aside if Unity was interrupted
        // during a build.
        if (!_building && !BuildPipeline.isBuildingPlayer)
        {
            if (File.Exists(VoiceExcluded + VoiceFiles[0])) RestoreVoice();
            if (AnyUnusedResourcesExcluded()) RestoreUnusedResources();
        }
        if (_building || EditorApplication.isCompiling || EditorApplication.isPlayingOrWillChangePlaymode)
        {
            return;
        }

        if (!File.Exists(RequestPath))
        {
            return;
        }

        try
        {
            File.Delete(RequestPath);
        }
        catch (IOException)
        {
            return;
        }

        _building = true;
        try
        {
            BuildToWebGame();
            Directory.CreateDirectory("Temp");
            File.WriteAllText(ResultPath, "SUCCESS\n");
        }
        catch (System.Exception e)
        {
            Directory.CreateDirectory("Temp");
            File.WriteAllText(ResultPath, "FAILED\n" + e);
            Debug.LogError("[XogoWebGLBuilder] " + e);
        }
        finally
        {
            _building = false;
        }
    }

    [MenuItem("Xogo/Build/WebGL to Website/public/game")]
    public static void BuildToWebGame()
    {
        Build(OutputPath, FlatGameContentConfigurator.RemoteLoadPath);
    }

    [MenuItem("Xogo/Build/WebGL local test (localhost:" + LocalTestPort + ")")]
    public static void BuildLocalTest()
    {
        string playerPath = LocalTestRoot + "/game";
        if (Directory.Exists(LocalTestRoot))
        {
            Directory.Delete(LocalTestRoot, true);
        }

        try
        {
            Build(playerPath, LocalTestAddressablesUrl);
        }
        finally
        {
            // The load path lives in the checked-in Addressables profile. Put the
            // production address back so a local test never leaks into a release.
            FlatGameContentConfigurator.Configure();
        }

        // The template loads the large player files from R2. For a local test
        // they sit next to the loader instead.
        string indexPath = playerPath + "/index.html";
        string html = File.ReadAllText(indexPath);
        if (!html.Contains(ProductionAssetsLine))
        {
            throw new System.Exception(
                "Local test: the WebGL template no longer contains the expected remoteAssetsUrl line.");
        }
        File.WriteAllText(indexPath, html.Replace(ProductionAssetsLine, LocalAssetsLine));

        CopyDirectory("ServerData/WebGL", LocalTestRoot + "/Addressables/WebGL");
        Debug.Log("[XogoWebGLBuilder] Local test build written to " + LocalTestRoot +
                  ". Serve that folder on port " + LocalTestPort + " and open /game/.");
    }

    private static void CopyDirectory(string source, string target)
    {
        if (!Directory.Exists(source))
        {
            throw new DirectoryNotFoundException("Addressables output is missing: " + source);
        }

        Directory.CreateDirectory(target);
        foreach (string file in Directory.GetFiles(source))
        {
            File.Copy(file, Path.Combine(target, Path.GetFileName(file)), true);
        }
        foreach (string directory in Directory.GetDirectories(source))
        {
            CopyDirectory(directory, Path.Combine(target, Path.GetFileName(directory)));
        }
    }

    private static void Build(string outputPath, string addressablesLoadPath)
    {
        PlayerSettings.WebGL.template = "PROJECT:Xogo";
        PlayerSettings.WebGL.decompressionFallback = true;
        // Unity includes every Resources asset in every player, even though WebGL
        // uses browser speech and never loads the Overtone voice. Keep the model
        // in the repo for VR, but move it into the package's existing Editor folder
        // for this build, then restore it even if BuildPlayer fails.
        RestoreVoice();
        RestoreUnusedResources();
        try
        {
            ExcludeVoice();
            ExcludeUnusedResources();
            CompressUiArtForWebGL();
            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.WebGL &&
                !EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.WebGL, BuildTarget.WebGL))
            {
                throw new System.Exception("Could not switch the active build target to WebGL.");
            }

            FlatGameContentConfigurator.Configure(addressablesLoadPath);
            AddressableAssetSettings.CleanPlayerContent();
            AddressableAssetSettings.BuildPlayerContent(out AddressablesPlayerBuildResult addressablesResult);
            if (!string.IsNullOrEmpty(addressablesResult.Error))
            {
                throw new System.Exception("Addressables build failed: " + addressablesResult.Error);
            }

            // Apply after the Addressables build, which may reload settings.
            // New URLs keep browser caches from mixing old data with new code.
            PlayerSettings.WebGL.nameFilesAsHashes = true;
            var options = new BuildPlayerOptions
            {
                scenes = FlatPlayerScenes,
                locationPathName = outputPath,
                target = BuildTarget.WebGL,
                options = BuildOptions.None
            };
            BuildReport report = BuildPipeline.BuildPlayer(options);
            if (report.summary.result != BuildResult.Succeeded)
                throw new System.Exception("WebGL build failed: " + report.summary.result);
            Debug.Log("[XogoWebGLBuilder] WebGL build written to " + outputPath);
        }
        finally
        {
            RestoreVoice();
            RestoreUnusedResources();
        }
    }

    internal static void ExcludeUnusedResources()
    {
        foreach (string folder in WebGLUnusedResources)
        {
            if (!AssetDatabase.IsValidFolder(folder))
            {
                continue;
            }
            string error = AssetDatabase.RenameAsset(folder, ExcludedResourcesName);
            if (!string.IsNullOrEmpty(error)) throw new IOException(error);
        }
        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
    }

    internal static void RestoreUnusedResources()
    {
        foreach (string folder in WebGLUnusedResources)
        {
            string excluded = Path.GetDirectoryName(folder).Replace('\\', '/') + "/" + ExcludedResourcesName;
            if (!AssetDatabase.IsValidFolder(excluded))
            {
                continue;
            }
            if (AssetDatabase.IsValidFolder(folder))
                throw new IOException("Resources folder exists in both places: " + folder);
            string error = AssetDatabase.RenameAsset(excluded, "Resources");
            if (!string.IsNullOrEmpty(error)) throw new IOException(error);
        }
        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
    }

    private static bool AnyUnusedResourcesExcluded()
    {
        foreach (string folder in WebGLUnusedResources)
        {
            if (Directory.Exists(Path.GetDirectoryName(folder) + "/" + ExcludedResourcesName)) return true;
        }
        return false;
    }

    /// <summary>
    /// WebGL override for large UI art: DXT5 crunched at the image's own size.
    /// Reimports only an image whose settings differ, so repeat builds cost nothing.
    /// </summary>
    [MenuItem("Xogo/Build/Compress UI art for WebGL")]
    public static void CompressUiArtForWebGL()
    {
        foreach (string guid in AssetDatabase.FindAssets("t:Texture2D", WebGLCompressedFolders))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            if (!(AssetImporter.GetAtPath(path) is TextureImporter importer))
            {
                continue;
            }
            importer.GetSourceTextureWidthAndHeight(out int width, out int height);
            int fullSize = Mathf.NextPowerOfTwo(Mathf.Max(width, height));

            TextureImporterPlatformSettings webgl = importer.GetPlatformTextureSettings("WebGL");
            if (webgl.overridden &&
                webgl.format == TextureImporterFormat.DXT5Crunched &&
                webgl.compressionQuality == WebGLCrunchQuality &&
                webgl.maxTextureSize >= fullSize)
            {
                continue;
            }
            webgl.overridden = true;
            webgl.format = TextureImporterFormat.DXT5Crunched;
            webgl.crunchedCompression = true;
            webgl.compressionQuality = WebGLCrunchQuality;
            webgl.maxTextureSize = Mathf.Max(webgl.maxTextureSize, fullSize);
            importer.SetPlatformTextureSettings(webgl);
            importer.SaveAndReimport();
        }
    }

    internal static void RestoreVoice()
    {
        MoveVoice(VoiceExcluded, VoiceResources, false);
        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
    }

    internal static void ExcludeVoice()
    {
        MoveVoice(VoiceResources, VoiceExcluded);
        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
    }

    private static void MoveVoice(string sourceFolder, string targetFolder, bool required = true)
    {
        foreach (string name in VoiceFiles)
        {
            string source = sourceFolder + name;
            string target = targetFolder + name;
            if (AssetDatabase.LoadMainAssetAtPath(source) == null)
            {
                if (required && AssetDatabase.LoadMainAssetAtPath(target) == null)
                    throw new FileNotFoundException("Overtone voice asset missing", source);
                continue;
            }
            if (AssetDatabase.LoadMainAssetAtPath(target) != null)
                throw new IOException("Overtone voice exists in both build locations: " + name);
            string error = AssetDatabase.MoveAsset(source, target);
            if (!string.IsNullOrEmpty(error)) throw new IOException(error);
        }
    }

    /// <summary>
    /// Unity batchmode: -executeMethod XogoWebGLBuilder.BatchBuildAndQuit
    /// </summary>
    public static void BatchBuildAndQuit()
    {
        BatchRunAndQuit(BuildToWebGame);
    }

    /// <summary>
    /// Unity batchmode: -executeMethod XogoWebGLBuilder.BatchBuildLocalTestAndQuit
    /// </summary>
    public static void BatchBuildLocalTestAndQuit()
    {
        BatchRunAndQuit(BuildLocalTest);
    }

    private static void BatchRunAndQuit(System.Action build)
    {
        try
        {
            build();
            Directory.CreateDirectory("Temp");
            File.WriteAllText(ResultPath, "SUCCESS\n");
            EditorApplication.Exit(0);
        }
        catch (System.Exception e)
        {
            Directory.CreateDirectory("Temp");
            File.WriteAllText(ResultPath, "FAILED\n" + e);
            Debug.LogError("[XogoWebGLBuilder] " + e);
            EditorApplication.Exit(1);
        }
    }
}

// WebGL and Android VR use their own speech providers. Keep the large legacy
// Overtone model in the repository, but exclude it from either player build.
public sealed class OvertoneBuildExclusion : IPreprocessBuildWithReport, IPostprocessBuildWithReport
{
    public int callbackOrder => -10000;

    private static bool ExcludesOvertone(BuildTarget target)
    {
        return target == BuildTarget.WebGL || target == BuildTarget.Android;
    }

    public void OnPreprocessBuild(BuildReport report)
    {
        if (ExcludesOvertone(report.summary.platform)) XogoWebGLBuilder.ExcludeVoice();
        if (report.summary.platform == BuildTarget.WebGL) XogoWebGLBuilder.ExcludeUnusedResources();
    }

    public void OnPostprocessBuild(BuildReport report)
    {
        if (ExcludesOvertone(report.summary.platform)) XogoWebGLBuilder.RestoreVoice();
        if (report.summary.platform == BuildTarget.WebGL) XogoWebGLBuilder.RestoreUnusedResources();
    }
}
