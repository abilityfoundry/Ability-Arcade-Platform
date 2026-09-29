using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

/// <summary>
/// Builds only Flat scenes into site/public/game/ for the website /play iframe.
/// Does not change the VR Editor Build Settings scene list.
/// Drop an empty file at Temp/xogo-build-webgl to run from the open Editor.
/// </summary>
[InitializeOnLoad]
public static class XogoWebGLBuilder
{
    public static readonly string[] FlatScenes =
    {
        "Assets/_Flat/Scenes/Calibration Flat.unity",
        "Assets/_Flat/Scenes/MainMenu Flat.unity",
        "Assets/_Flat/Scenes/Monster Mash Flat.unity",
        "Assets/_Flat/Scenes/Music Cafe Flat.unity",
    };

    public const string OutputPath = "site/public/game";
    public const string RequestPath = "Temp/xogo-build-webgl";
    public const string ResultPath = "Temp/xogo-webgl-build-result.txt";

    private static bool _building;

    static XogoWebGLBuilder()
    {
        EditorApplication.update += Tick;
    }

    private static void Tick()
    {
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

    [MenuItem("Xogo/Build/WebGL to site/public/game")]
    public static void BuildToWebGame()
    {
        PlayerSettings.WebGL.template = "PROJECT:Xogo";
        PlayerSettings.WebGL.decompressionFallback = true;
        var options = new BuildPlayerOptions
        {
            scenes = FlatScenes,
            locationPathName = OutputPath,
            target = BuildTarget.WebGL,
            options = BuildOptions.None
        };
        BuildReport report = BuildPipeline.BuildPlayer(options);
        if (report.summary.result != BuildResult.Succeeded)
        {
            throw new System.Exception("WebGL build failed: " + report.summary.result);
        }

        Debug.Log("[XogoWebGLBuilder] WebGL build written to " + OutputPath);
    }
}
