using UnityEngine;
using System.Collections;

public class WalkAndWobble : MonoBehaviour
{
    public float speed = 3.0f;  // 前进速度
    public float distance = 5.0f;  // 转身前的总距离
    public float wobbleAmount = 15.0f;  // 抖动幅度
    public float wobbleSpeed = 10.0f;  // 抖动速度
    public float rotationDuration = 0.5f;  // 转身动画持续时间
    public float pauseDuration = 0.5f;  // 在转身前的停顿时间
      // 存储初始旋转
    private Vector3 originalPosition;
    private Vector3 originalRotation;
    private float currentScaleX;  // 当前scale.x的值
    private float direction = 1;  // 初始方向向左
    private float totalDistanceTraveled = 0.0f;  // 已经行走的总距离
    private bool isTurning = false;
    public StandUpAnimation standUpAnimation;
    void Start()
    {
        originalRotation = transform.eulerAngles;
        currentScaleX = transform.localScale.x;  // 获取并保存当前scale.x的值
        StartCoroutine(WalkRoutine());
    }

    IEnumerator WalkRoutine()
    {
        while (totalDistanceTraveled < distance)
        {
            if (!isTurning)
            {
                yield return StartCoroutine(WobbleMovement());
                if (totalDistanceTraveled >= distance)
                {
                    StartCoroutine(TurnAround());
                }
            }
            yield return null;
        }
    }

    IEnumerator WobbleMovement()
    {
        float startTime = Time.time;
        while (Time.time - startTime < 1.0f / wobbleSpeed)
        {
            float wobble = Mathf.Sin(Time.time * wobbleSpeed) * wobbleAmount;
            transform.eulerAngles = new Vector3(originalRotation.x, originalRotation.y, originalRotation.z + wobble);
            transform.position += Vector3.right * speed * direction * Time.deltaTime;
            totalDistanceTraveled += speed * Time.deltaTime;
            yield return null;
        }
        // Reset rotation
        transform.eulerAngles = originalRotation;
    }

    IEnumerator TurnAround()
    {
        isTurning = true;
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
        isTurning = false;
        StartCoroutine(WalkRoutine());  // 重新开始行走循环
    }
}