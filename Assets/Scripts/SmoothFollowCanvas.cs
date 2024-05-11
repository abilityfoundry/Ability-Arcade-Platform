using UnityEngine;

public class SmoothFollowCanvas : MonoBehaviour
{
    public Transform cameraTransform; // 摄像机的Transform
    public float distanceFromCamera = 2.0f; // Canvas距离摄像机的距离
    public float positionSmoothFactor = 10.0f; // 位置平滑过渡的因子
    public float rotationSmoothFactor = 10.0f; // 旋转平滑过渡的因子

    void Update()
    {
        if (cameraTransform == null) return;

        // 计算目标位置
        Vector3 forward = cameraTransform.forward;
        Vector3 targetPosition = cameraTransform.position + forward * distanceFromCamera;

        // 计算目标旋转
        Quaternion targetRotation = Quaternion.LookRotation(forward, cameraTransform.up);

        // 平滑过渡到目标位置和旋转
        transform.position = Vector3.Lerp(transform.position, targetPosition, positionSmoothFactor * Time.deltaTime);
        transform.rotation = Quaternion.Lerp(transform.rotation, targetRotation, rotationSmoothFactor * Time.deltaTime);
    }
}