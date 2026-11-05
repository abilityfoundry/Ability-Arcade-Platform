using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.XR;

// Global XR runtime fix for cameras and world-space canvases
// Ensure world-space UI is rendered by a stereo camera in both eyes, rather than only the left eye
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

        // Prefer the main camera with XR rendering
        var main = Camera.main ?? allCameras.FirstOrDefault(c => c != null && c.enabled);
        if (main == null) return;

        // Ensure the main camera renders both eyes
        if (main.stereoTargetEye != StereoTargetEyeMask.Both)
        {
            main.stereoTargetEye = StereoTargetEyeMask.Both;
        }

        // If other cameras exclude UI layers from the main camera, ensure at least one stereo camera includes them
        var canvases = Object.FindObjectsOfType<Canvas>(true);
        if (canvases == null) return;

        foreach (var canvas in canvases)
        {
            if (canvas == null) continue;
            if (canvas.renderMode != RenderMode.WorldSpace) continue;

            int layer = canvas.gameObject.layer;
            // Check whether an enabled stereo camera already renders this layer in both eyes
            bool hasStereoCameraForLayer =
                allCameras.Any(cam =>
                    cam != null
                 && cam.enabled
                 && cam.stereoTargetEye == StereoTargetEyeMask.Both
                 && ((cam.cullingMask & (1 << layer)) != 0)
                );

            if (!hasStereoCameraForLayer)
            {
                // Add the layer to the main camera mask so at least one stereo camera renders it
                main.cullingMask |= (1 << layer);
            }
        }
    }
}

