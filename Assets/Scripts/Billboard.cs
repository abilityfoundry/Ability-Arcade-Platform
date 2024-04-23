using UnityEngine;

public class Billboard : MonoBehaviour
{
    private Camera playerCamera;

    void Start()
    {
        // 自动获取标记为"Main Camera"的摄像机
        playerCamera = Camera.main;
    }

    void Update()
    {
        // 确保已经获取到摄像机
        if (playerCamera != null)
        {
            // 使当前GameObject面向摄像机
            // 可以选择取消注释下一行，使对象完全面向摄像机（包括上下方向）
             transform.LookAt(playerCamera.transform.position);

            // 或者只在Y轴（水平方向）上面向摄像机
           // Vector3 targetPosition = new Vector3(playerCamera.transform.position.x,
                                              //   transform.position.y,
                                               //  playerCamera.transform.position.z);
            //transform.LookAt(targetPosition);
        }
    }
}