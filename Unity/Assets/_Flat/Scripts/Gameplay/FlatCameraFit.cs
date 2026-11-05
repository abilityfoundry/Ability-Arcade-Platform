using UnityEngine;

/// <summary>
/// Keeps a Flat game's full width in view. Unity's field of view is vertical, so a
/// narrow window crops the sides. The website's game frame changes shape with the
/// window, so below <see cref="DesignAspect"/> this widens the view to keep the same
/// horizontal coverage. At the design shape or wider the camera is left as authored.
/// </summary>
[RequireComponent(typeof(Camera))]
public class FlatCameraFit : MonoBehaviour
{
    public const float DesignAspect = 16f / 9f;

    /// <summary>Past this, perspective stretching hurts more than the crop it avoids.</summary>
    public const float MaxVerticalFov = 120f;

    private Camera cam;
    private float authoredFov;
    private float fittedAspect = -1f;

    public static float VerticalFovFor(float authoredVerticalFov, float aspect)
    {
        if (aspect <= 0f || aspect >= DesignAspect)
        {
            return authoredVerticalFov;
        }

        float halfHeight = Mathf.Tan(authoredVerticalFov * 0.5f * Mathf.Deg2Rad) * DesignAspect / aspect;
        float fitted = 2f * Mathf.Atan(halfHeight) * Mathf.Rad2Deg;
        return Mathf.Min(fitted, Mathf.Max(MaxVerticalFov, authoredVerticalFov));
    }

    private void Awake()
    {
        cam = GetComponent<Camera>();
        authoredFov = cam.fieldOfView;
    }

    private void LateUpdate()
    {
        if (Mathf.Approximately(cam.aspect, fittedAspect))
        {
            return;
        }

        fittedAspect = cam.aspect;
        cam.fieldOfView = VerticalFovFor(authoredFov, fittedAspect);
    }
}
