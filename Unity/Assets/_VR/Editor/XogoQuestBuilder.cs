using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

/// <summary>
/// Builds the VR scenes from Build Settings into an APK for the Quest.
/// Drop an empty file at Temp/xogo-build-android to run from the open Editor
/// (same pattern as XogoWebGLBuilder). Signing uses the keystore passwords
/// already entered in this Editor session.
/// </summary>
[InitializeOnLoad]
public static class XogoQuestBuilder
{
    public const string OutputPath = "Builds/Quest/AbilityArcade.apk";
    public const string RequestPath = "Temp/xogo-build-android";
    public const string ResultPath = "Temp/xogo-android-build-result.txt";

    private static bool _building;

    static XogoQuestBuilder()
    {
        EditorApplication.update += Tick;
    }

    private static void Tick()
    {
        if (_building || EditorApplication.isCompiling || EditorApplication.isPlayingOrWillChangePlaymode ||
            !File.Exists(RequestPath))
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
            BuildQuestApk();
            Directory.CreateDirectory("Temp");
            File.WriteAllText(ResultPath, "SUCCESS\n" + Path.GetFullPath(OutputPath) + "\n");
        }
        catch (System.Exception e)
        {
            Directory.CreateDirectory("Temp");
            File.WriteAllText(ResultPath, "FAILED\n" + e);
            Debug.LogError("[XogoQuestBuilder] " + e);
        }
        finally
        {
            _building = false;
        }
    }

    [MenuItem("Xogo/Build/Android APK (Quest)")]
    public static void BuildQuestApk()
    {
        string[] scenes = EditorBuildSettings.scenes
            .Where(scene => scene.enabled)
            .Select(scene => scene.path)
            .ToArray();
        if (scenes.Length == 0)
            throw new System.Exception("No scenes are enabled in Build Settings.");

        Directory.CreateDirectory(Path.GetDirectoryName(OutputPath));
        EditorUserBuildSettings.buildAppBundle = false;
        var options = new BuildPlayerOptions
        {
            scenes = scenes,
            locationPathName = OutputPath,
            target = BuildTarget.Android,
            targetGroup = BuildTargetGroup.Android,
            options = BuildOptions.None
        };
        BuildReport report = BuildPipeline.BuildPlayer(options);
        if (report.summary.result != BuildResult.Succeeded)
            throw new System.Exception("Android build failed: " + report.summary.result);
        Debug.Log("[XogoQuestBuilder] APK written to " + OutputPath);
    }
}
