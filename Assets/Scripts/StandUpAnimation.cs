using UnityEngine;
using System.Collections;

public class StandUpAnimation : MonoBehaviour
{
    public float standUpDuration = 0.5f;  // 竖起来的动画持续时间
    public float delayBeforeStanding = 0.0f;  // 延迟站立时间
    private Vector3 originalPosition;
    private Quaternion originalRotation;
    private Vector3 originalScale;
    private Vector3 lyingRotation = new Vector3(0, 0, 0);  // 躺下时的旋转
    private Vector3 standingRotation = new Vector3(90, 0, 0);
    public bool transformSaved = false;// 站立时的旋转
    [HideInInspector]
    public bool IsStandingComplete = false;
    void Awake()
    {
        Debug.Log("Awake scale: " + transform.localScale);
    }
    void Start()
    {
       
        Debug.Log(originalScale);
        transformSaved = true;
        FlowerGameManager.Instance.Register(this);
   // 在游戏开始时触发一次重置和站立过程
        ResetAndStandUp();
    }

    public void ResetAndStandUp()
    {
       // resetTransformAfterMoving();
        if (GetComponent<WalkAndWobble>())
            GetComponent<WalkAndWobble>().enabled = false;
        if (GetComponent<FlowerWobble>())
            GetComponent<FlowerWobble>().enabled = false;
        if (GetComponent<JumpAndTurn>())
            GetComponent<JumpAndTurn>().enabled = false;
        transform.eulerAngles = lyingRotation;
        // 停止所有可能正在进行的动画协程
        StopAllCoroutines();
        // 开始延迟站立协程
       
        StartCoroutine(DelayedStandUp());
    }

    IEnumerator DelayedStandUp()
    {
        // 等待设定的延迟时间
        yield return new WaitForSeconds(delayBeforeStanding);

        // 开始竖起来的动画
        float time = 0;
        while (time < standUpDuration)
        {
            transform.eulerAngles = Vector3.Lerp(lyingRotation, standingRotation, time / standUpDuration);
            time += Time.deltaTime;
            yield return null;
        }

        // 确保动画结束时精确达到站立状态
        transform.eulerAngles = standingRotation;
        if (GetComponent<WalkAndWobble>())
        GetComponent<WalkAndWobble>().enabled = true;
        if (GetComponent<JumpAndTurn>())
            GetComponent<JumpAndTurn>().enabled = true;
        if (GetComponent<FlowerWobble>())
            GetComponent<FlowerWobble>().enabled = true;
    }
   
}