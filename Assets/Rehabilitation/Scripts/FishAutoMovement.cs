
using UnityEngine;

public class FishMovement : MonoBehaviour
{
    public float speed = 5.0f; // 移动速度
    public float movementRadius = 10.0f; // 鱼活动区域半径

    private Vector3 originalPosition; // 保存鱼群的原始位置
    private Vector3 targetPosition; // 目标位置

    private void Start()
    {
        originalPosition = transform.position; // 在开始时记录鱼群的原始位置
        ChooseNewTarget();
    }

    private void Update()
    {
        MoveTowardsTarget();
        if (Vector3.Distance(transform.position, targetPosition) < 1.0f)
        {
            ChooseNewTarget();
        }
    }

    void MoveTowardsTarget()
    {
        float step = speed * Time.deltaTime; // 计算这一帧要移动的距离
        transform.position = Vector3.MoveTowards(transform.position, targetPosition, step);
    }

    void ChooseNewTarget()
    {
        // 在原始位置周围的一个球体内随机选择一个新的目标位置
        targetPosition = originalPosition + Random.insideUnitSphere * movementRadius;
        targetPosition.y = originalPosition.y; // 如果你不想让鱼上下移动，保持y坐标不变

        // 让鱼面向新的目标位置
        transform.LookAt(targetPosition);
    }
}