using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.XR;

// 运行时修复：将所有 Screen Space - Overlay 画布在 XR 下切换为 Screen Space - Camera 并绑定主摄像机，
// 以解决“UI 仅渲染到左眼”的问题。对 World Space/Screen Space - Camera 画布不做改动。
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
        // 仅在 XR 启用时处理
        if (!XRSettings.enabled) return;

        var cam = Camera.main != null ? Camera.main : Object.FindObjectOfType<Camera>();
        if (cam == null) return;

        var canvases = Object.FindObjectsOfType<Canvas>(true);
        foreach (var c in canvases)
        {
            if (c == null || !c.isActiveAndEnabled) continue;

            // 仅修复 Overlay
            if (c.renderMode == RenderMode.ScreenSpaceOverlay)
            {
                c.renderMode = RenderMode.ScreenSpaceCamera;
                c.worldCamera = cam;
                // 合理的平面距离，按照 sortingOrder 略作区分，避免层级互相遮挡
                if (c.planeDistance <= 0f)
                {
                    c.planeDistance = 0.5f + Mathf.Clamp(c.sortingOrder, -1000, 1000) * 0.001f;
                }
            }
            // 对已是 ScreenSpaceCamera 但未绑定相机的情况也兜底绑定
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

