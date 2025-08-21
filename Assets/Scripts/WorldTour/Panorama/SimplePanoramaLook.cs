using UnityEngine;

/// <summary>
/// Simple mouse-drag camera look controller for panorama viewing on desktop.
/// Hold left mouse button and drag to look around. Clamp vertical angle to avoid flipping.
/// For VR/XR, prefer head tracking instead of this script.
/// </summary>
public class SimplePanoramaLook : MonoBehaviour
{
    [Header("Target camera to rotate; if null, will try Camera.main")]
    public Transform targetCamera;

    [Header("Mouse sensitivity degrees per second")]
    [Range(10f, 500f)] public float mouseSensitivity = 180f;

    [Header("Vertical clamp in degrees")]
    [Range(10f, 89f)] public float verticalClamp = 85f;

    private void Reset()
    {
        if (targetCamera == null && Camera.main != null)
        {
            targetCamera = Camera.main.transform;
        }
    }

    private void Update()
    {
        if (targetCamera == null)
            return;

        // Only rotate while holding left mouse button
        if (Input.GetMouseButton(0))
        {
            float deltaX = Input.GetAxis("Mouse X") * mouseSensitivity * Time.deltaTime;
            float deltaY = -Input.GetAxis("Mouse Y") * mouseSensitivity * Time.deltaTime;

            Vector3 eulers = targetCamera.eulerAngles;
            float yaw = eulers.y + deltaX;
            float pitch = WrapAngle(eulers.x) + deltaY;
            pitch = Mathf.Clamp(pitch, -verticalClamp, verticalClamp);

            targetCamera.rotation = Quaternion.Euler(pitch, yaw, 0f);
        }
    }

    /// <summary>
    /// Converts angle from [0, 360) to (-180, 180] range for sane arithmetic.
    /// </summary>
    private static float WrapAngle(float angle)
    {
        angle %= 360f;
        if (angle > 180f) angle -= 360f;
        return angle;
    }
}


