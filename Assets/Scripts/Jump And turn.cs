using UnityEngine;
using System.Collections;

public class JumpAndTurn : MonoBehaviour
{
    public float speed = 3.0f;  // 前进速度
    public float distance = 5.0f;  // 转身前的总距离
    public float jumpHeight = 1.0f;  // 跳跃高度
    public float jumpDuration = 1.0f;  // 单次跳跃的持续时间
    public float pauseBetweenJumps = 1.0f;  // 跳跃之间的间隔时间
    public float rotationDuration = 0.5f;  // 转身动画持续时间
    public float pauseDuration = 0.5f;  // 在转身前的停顿时间

    private Vector3 startPos;
    private float currentScaleX;  // 当前scale.x的值
    private float direction = 1;  // 初始方向向左
    private bool isJumping = false;
    private float totalDistanceTraveled = 0.0f;  // 已经行走的总距离

    void Start()
    {
        startPos = transform.position;
        currentScaleX = transform.localScale.x;  // 获取并保存当前scale.x的值
        StartCoroutine(JumpRoutine());
    }

    IEnumerator JumpRoutine()
    {
        while (totalDistanceTraveled < distance)
        {
            if (!isJumping)
            {
                isJumping = true;
                yield return StartCoroutine(Jump());
                isJumping = false;
                yield return new WaitForSeconds(pauseBetweenJumps);
            }
            yield return null;
        }
        StartCoroutine(TurnAround());
    }

    IEnumerator Jump()
    {
        // 执行跳跃
        float elapsedTime = 0;
        Vector3 jumpStartPos = transform.position;
        while (elapsedTime < jumpDuration)
        {
            float height = Mathf.Sin(Mathf.PI * elapsedTime / jumpDuration) * jumpHeight;
            float newX = jumpStartPos.x + (speed * direction * elapsedTime / jumpDuration);  // 计算新的X位置
            transform.position = new Vector3(newX, startPos.y + height, transform.position.z);
            elapsedTime += Time.deltaTime;
            yield return null;
        }

        // 跳跃结束，确保精确落地
        transform.position = new Vector3(jumpStartPos.x + speed * direction * jumpDuration, startPos.y, transform.position.z);
        totalDistanceTraveled += speed * jumpDuration;
    }

    IEnumerator TurnAround()
    {
        yield return new WaitForSeconds(pauseDuration);  // 停顿一段时间

        float time = 0;
        while (time < rotationDuration)
        {
            float newScaleX = Mathf.Lerp(currentScaleX, -currentScaleX, time / rotationDuration);
            transform.localScale = new Vector3(newScaleX, transform.localScale.y, transform.localScale.z);
            time += Time.deltaTime;
            yield return null;
        }

        currentScaleX = -currentScaleX;  // 更新当前scale.x的值
        transform.localScale = new Vector3(currentScaleX, transform.localScale.y, transform.localScale.z);  // 完成转向
        direction *= -1;
        totalDistanceTraveled = 0;  // 重置距离计算
        startPos = transform.position;  // 重设开始位置
        StartCoroutine(JumpRoutine());  // 重新开始跳跃循环
    }
}