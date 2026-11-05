using UnityEngine;

public class SmoothFollowCanvas : MonoBehaviour
{
    public Transform cameraTransform; // Camera transform
    public float distanceFromCamera = 2.0f; // Distance between the canvas and camera
    public float positionSmoothFactor = 10.0f; // Position smoothing factor
    public float rotationSmoothFactor = 10.0f; // Rotation smoothing factor

    void Update()
    {
        if (cameraTransform == null) return;

        // Calculate the target position
        Vector3 forward = cameraTransform.forward;
        Vector3 targetPosition = cameraTransform.position + forward * distanceFromCamera;

        // Calculate the target rotation
        Quaternion targetRotation = Quaternion.LookRotation(forward, cameraTransform.up);

        // Smoothly transition to the target position and rotation
        transform.position = Vector3.Lerp(transform.position, targetPosition, positionSmoothFactor * Time.deltaTime);
        transform.rotation = Quaternion.Lerp(transform.rotation, targetRotation, rotationSmoothFactor * Time.deltaTime);
    }
}