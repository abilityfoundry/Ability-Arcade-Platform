using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.XR;

// Runtime fix: in XR, switch Screen Space - Overlay canvases to Screen Space - Camera and assign the main camera
// to fix UI rendering only in the left eye. Leave World Space and Screen Space - Camera canvases unchanged.
public static class XRCanvasRuntimeFix
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Init()
    {
        TryFixAllCanvasesInScene();
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        TryFixAllCanvasesInScene();
    }

    private static void TryFixAllCanvasesInScene()
    {
        // Only process when XR is enabled
        if (!XRSettings.enabled) return;

        var cam = Camera.main != null ? Camera.main : Object.FindObjectOfType<Camera>();
        if (cam == null) return;

        var canvases = Object.FindObjectsOfType<Canvas>(true);
        foreach (var c in canvases)
        {
            if (c == null || !c.isActiveAndEnabled) continue;

            // Only fix overlay canvases
            if (c.renderMode == RenderMode.ScreenSpaceOverlay)
            {
                c.renderMode = RenderMode.ScreenSpaceCamera;
                c.worldCamera = cam;
                // Use a reasonable plane distance with a small sortingOrder offset to prevent overlapping layers
                if (c.planeDistance <= 0f)
                {
                    c.planeDistance = 0.5f + Mathf.Clamp(c.sortingOrder, -1000, 1000) * 0.001f;
                }
            }
            // Also assign a fallback camera to ScreenSpaceCamera canvases without one
            else if (c.renderMode == RenderMode.ScreenSpaceCamera && c.worldCamera == null)
            {
                c.worldCamera = cam;
                if (c.planeDistance <= 0f)
                {
                    c.planeDistance = 0.5f + Mathf.Clamp(c.sortingOrder, -1000, 1000) * 0.001f;
                }
            }
        }
    }
}

