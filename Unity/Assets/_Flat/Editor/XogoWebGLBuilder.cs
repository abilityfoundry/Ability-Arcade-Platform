using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.Build;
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

    private static bool _building;

    static XogoWebGLBuilder()
    {
        EditorApplication.update += Tick;
    }

    private static void Tick()
    {
        // Recover a voice left in Editor/ if Unity was interrupted during a build.
        if (!_building && !BuildPipeline.isBuildingPlayer &&
            File.Exists(VoiceExcluded + VoiceFiles[0])) RestoreVoice();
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
        PlayerSettings.WebGL.template = "PROJECT:Xogo";
        PlayerSettings.WebGL.decompressionFallback = true;
        // Unity includes every Resources asset in every player, even though WebGL
        // uses browser speech and never loads the Overtone voice. Keep the model
        // in the repo for VR, but move it into the package's existing Editor folder
        // for this build, then restore it even if BuildPlayer fails.
        RestoreVoice();
        try
        {
            ExcludeVoice();
            var options = new BuildPlayerOptions
            {
                scenes = FlatScenes,
                locationPathName = OutputPath,
                target = BuildTarget.WebGL,
                options = BuildOptions.None
            };
            BuildReport report = BuildPipeline.BuildPlayer(options);
            if (report.summary.result != BuildResult.Succeeded)
                throw new System.Exception("WebGL build failed: " + report.summary.result);
            Debug.Log("[XogoWebGLBuilder] WebGL build written to " + OutputPath);
        }
        finally
        {
            RestoreVoice();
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
        try
        {
            BuildToWebGame();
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
    }

    public void OnPostprocessBuild(BuildReport report)
    {
        if (ExcludesOvertone(report.summary.platform)) XogoWebGLBuilder.RestoreVoice();
    }
}
