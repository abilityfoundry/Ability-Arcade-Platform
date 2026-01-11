using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.XR;

// 全局 XR 运行时修复（相机+World Space 画布）
// 目标：即使 UI 使用 World Space，也确保有“立体相机(双眼)”实际把它们渲染出来，避免只左眼可见
public static class XRCanvasCameraRuntimeFix
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Init()
    {
        TryFixCamerasAndWorldSpaceCanvases();
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        TryFixCamerasAndWorldSpaceCanvases();
    }

    private static void TryFixCamerasAndWorldSpaceCanvases()
    {
        if (!XRSettings.enabled) return;

        var allCameras = Object.FindObjectsOfType<Camera>(true);
        if (allCameras == null || allCameras.Length == 0) return;

        // 优先选择具有 XR 渲染的主相机
        var main = Camera.main ?? allCameras.FirstOrDefault(c => c != null && c.enabled);
        if (main == null) return;

        // 确保主相机为双眼渲染
        if (main.stereoTargetEye != StereoTargetEyeMask.Both)
        {
            main.stereoTargetEye = StereoTargetEyeMask.Both;
        }

        // 如果存在其他相机把 UI 层从主相机剥离，确保至少有一台 stereo 相机包含这些层
        var canvases = Object.FindObjectsOfType<Canvas>(true);
        if (canvases == null) return;

        foreach (var canvas in canvases)
        {
            if (canvas == null) continue;
            if (canvas.renderMode != RenderMode.WorldSpace) continue;

            int layer = canvas.gameObject.layer;
            // 是否已有“启用且 stereo 双眼”的相机在渲染此层
            bool hasStereoCameraForLayer =
                allCameras.Any(cam =>
                    cam != null
                 && cam.enabled
                 && cam.stereoTargetEye == StereoTargetEyeMask.Both
                 && ((cam.cullingMask & (1 << layer)) != 0)
                );

            if (!hasStereoCameraForLayer)
            {
                // 将该层加入主相机的可见层，确保至少有一台双眼相机渲染它
                main.cullingMask |= (1 << layer);
            }
        }
    }
}

