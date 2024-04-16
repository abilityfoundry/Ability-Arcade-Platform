using UnityEngine;

public class FlowerWobble : MonoBehaviour
{
    public float boundaryOffset = 5.0f;  // 边界偏移量
    public float speed = 3.0f;  // 移动速度
    public float wobbleAmount = 15.0f;  // 摇晃幅度
    public float wobbleSpeed = 10.0f;  // 摇晃速度

    private float originalX;  // 初始位置的X坐标
    private float leftBoundary;  // 计算得到的左边界
    private float rightBoundary;  // 计算得到的右边界
    private float direction = 1.0f;  // 移动方向
    private Quaternion originalRotation;  // 存储初始旋转
    private Vector3 originalPosition;
    void Start()
    {
        originalX = transform.position.x;
        originalRotation = transform.rotation;  // 保存初始旋转
        originalPosition = transform.position;
        leftBoundary = originalX - boundaryOffset;
        rightBoundary = originalX + boundaryOffset;
    }

    void Update()
    {
        // 根据当前方向和速度更新位置
        transform.position += new Vector3(direction * speed * Time.deltaTime, 0, 0);

        // 摇晃效果
        float wobble = Mathf.Sin(Time.time * wobbleSpeed) * wobbleAmount;
        transform.rotation = Quaternion.Euler(90, 0, wobble);

        // 检查是否达到任一边界
        if (transform.position.x >= rightBoundary || transform.position.x <= leftBoundary)
        {
            // 反转移动方向
            direction *= -1;
        }
    }

    // 公共方法来重置旋转
    public void ResetTransform()
    {
        transform.rotation = originalRotation;
        transform.position = originalPosition;
    }
    public void ResetRotation()
    {
        transform.rotation = originalRotation;
    
    }
}
