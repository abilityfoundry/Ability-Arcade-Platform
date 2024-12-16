using UnityEngine;
using TMPro;
using System.Collections;

public class HeadStabilityChecker : MonoBehaviour
{
    public Transform playerHead;
    public TextMeshProUGUI statusText;
    public float rotationThreshold = 5f; // 头部旋转的阈值，超过这个值会重置倒计时
    public float requiredStillTime = 3.0f; // 需要保持静止的总时间
    public float preStillTime = 0.5f; // 需要连续静止的时间，以开始主倒计时
    public GameObject xROrigin;
    public SceneTransationManager sceneTransationManager;

    private Quaternion lastStableRotation;
    private float stillTimeCounter = 0f;
    private float preStillCounter = 0f;
    private bool isCounting = false;
    private bool isComplete = false;

    private void Awake()
    {
        sceneTransationManager = GameObject.Find("Transation Manager").GetComponent<SceneTransationManager>();
    }
    void Start()
    {
        ResetChecker();
    }

    void Update()
    {
        if (!isComplete)
        {
            CheckPlayerRotation();
        }
    }

    void CheckPlayerRotation()
    {
        float angle = Quaternion.Angle(playerHead.rotation, lastStableRotation);
        if (angle > rotationThreshold)
        {
            ResetChecker();
        }
        else
        {
            if (!isCounting && preStillCounter < preStillTime)
            {
                preStillCounter += Time.deltaTime;
                statusText.text = "Please sit still in a comfortable way";
            }
            else if (!isCounting && preStillCounter >= preStillTime)
            {
                isCounting = true;
                stillTimeCounter = requiredStillTime;
                statusText.text = Mathf.CeilToInt(stillTimeCounter).ToString();
                lastStableRotation = playerHead.rotation; // 更新最后稳定的旋转状态
            }
            else if (isCounting)
            {
                stillTimeCounter -= Time.deltaTime;
                statusText.text = Mathf.CeilToInt(stillTimeCounter).ToString();
                if (stillTimeCounter <= 0)
                {
                    CompleteStillness();
                }
            }
        }
    }

    void ResetChecker()
    {
     
        preStillCounter = 0f;
        stillTimeCounter = requiredStillTime;
        statusText.text = "Please sit still in a comfortable way";
        isCounting = false;
        isComplete = false;
        lastStableRotation = playerHead.rotation; // 记录当前头部旋转作为最后稳定状态
    }

    void CompleteStillness()
    {
        isCounting = false;
        isComplete = true;
        statusText.text = "Thank you, starting the game...";
        AdjustPlayerHeight();
    }

    void AdjustPlayerHeight()
    {

        // 获取摄像机的前向向量
        Vector3 cameraForward = Camera.main.transform.forward;
        cameraForward.y = 0; // 移除Y分量以获取水平方向的向量

        // 计算视线与水平方向的夹角
        float angle = Vector3.Angle(cameraForward, Camera.main.transform.forward);

        // 检查视线是向上还是向下
        //float heightOffset = 0;
        if (Camera.main.transform.forward.y > 0) // 视线向上
        {
            GameManager.HeightOffset = -Mathf.Min(angle, 45.0f) / 45.0f * 1.8f;
        }
        else // 视线向下
        {
            GameManager.HeightOffset = Mathf.Min(angle, 45.0f) / 45.0f * 1.8f;
        }
        SceneTransationManager.Instance.LoadSceneByName("Main Menu");
    }
}