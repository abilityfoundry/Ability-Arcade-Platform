using UnityEngine;

/// <summary>
/// One-shot scene fixes for ported gameplay levels: hide the AR session,
/// force desktop cameras that fit any window shape, and hide the VR headset HUD
/// that sits on the camera.
/// </summary>
[DefaultExecutionOrder(-200)]
public class GameplayBootstrap : MonoBehaviour
{
    private void Awake()
    {
        DisableNamed("AR Session");
        FlattenCameras();
        HideHeadsetHud();
    }

    private static void DisableNamed(string objectName)
    {
        var found = GameObject.Find(objectName);
        if (found != null)
        {
            found.SetActive(false);
        }
    }

    private static void FlattenCameras()
    {
        foreach (var cam in FindObjectsOfType<Camera>(true))
        {
            cam.stereoTargetEye = StereoTargetEyeMask.None;
            if (cam.CompareTag("MainCamera") && cam.GetComponent<FlatCameraFit>() == null)
            {
                cam.gameObject.AddComponent<FlatCameraFit>();
            }
        }
    }

    private static bool IsFadeOverlay(Transform child)
    {
        return child != null && child.name.IndexOf("Fade", System.StringComparison.OrdinalIgnoreCase) >= 0;
    }

    private static void HideHeadsetHud()
    {
        foreach (var cam in FindObjectsOfType<Camera>(true))
        {
            for (int i = 0; i < cam.transform.childCount; i++)
            {
                var child = cam.transform.GetChild(i);
                if (IsFadeOverlay(child))
                {
                    continue;
                }
                if (child.GetComponent<Canvas>() != null || child.GetComponentInChildren<Canvas>(true) != null)
                {
                    child.gameObject.SetActive(false);
                }
            }
        }
    }
}
