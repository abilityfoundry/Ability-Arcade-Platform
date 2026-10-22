using UnityEngine;

/// <summary>
/// Shared gaze tests used by pause/recenter/AAC panels. Each of those scripts
/// used to reimplement the same raycast-and-tag check, including per-frame
/// Debug.Log spam when the hit changed.
/// </summary>
public static class GazeRay
{
    public static bool HitsTag(Transform cameraTransform, float maxDistance, string tag)
    {
        if (cameraTransform == null)
        {
            return false;
        }

        if (!Physics.Raycast(cameraTransform.position, cameraTransform.forward, out RaycastHit hit, maxDistance))
        {
            return false;
        }

        return hit.collider != null && hit.collider.CompareTag(tag);
    }

    public static bool HitsTag(Camera camera, float maxDistance, string tag)
    {
        return camera != null && HitsTag(camera.transform, maxDistance, tag);
    }

    public static bool AnyHitsTag(Transform cameraTransform, float maxDistance, string tag)
    {
        if (cameraTransform == null)
        {
            return false;
        }

        RaycastHit[] hits = Physics.RaycastAll(cameraTransform.position, cameraTransform.forward, maxDistance);
        for (int i = 0; i < hits.Length; i++)
        {
            if (hits[i].collider != null && hits[i].collider.CompareTag(tag))
            {
                return true;
            }
        }

        return false;
    }
}
