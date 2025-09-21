using UnityEngine;
using TMPro;
using System.Collections;
using System.Collections.Generic;
using System.Linq;

public class HeadStabilityChecker : MonoBehaviour
{
    public Transform playerHead;
    public TextMeshProUGUI statusText;
    public float rotationThreshold = 5f; // Head rotation threshold; exceeding this resets the countdown
    public float requiredStillTime = 3.0f; // Total stillness time required
    public float preStillTime = 0.5f; // Continuous stillness time required before starting main countdown
    public GameObject xROrigin;
    public SceneTransationManager sceneTransationManager;
    public int maxAttempts = 5; // Maximum attempts; after exceeding, use average of recorded values

    private Quaternion lastStableRotation;
    private float stillTimeCounter = 0f;
    private float preStillCounter = 0f;
    private bool isCounting = false;
    private bool isComplete = false;
    private int attemptCount = 0;
    private List<float> recordedHeightOffsets = new List<float>();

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
            ResetChecker(true);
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
                lastStableRotation = playerHead.rotation; // Update last stable rotation state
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

    void ResetChecker(bool countAttempt = false)
    {
        if (countAttempt)
        {
            attemptCount++;
            // Record one estimated height offset using current gaze
            recordedHeightOffsets.Add(ComputeEstimatedHeightOffset());

            if (attemptCount >= maxAttempts)
            {
                float averageOffset = recordedHeightOffsets.Count > 0 ? recordedHeightOffsets.Average() : 0f;
                GameManager.HeightOffset = averageOffset;
                statusText.text = "Maximum attempts reached, starting with average calibration...";
                isCounting = false;
                isComplete = true;
                SceneTransationManager.Instance.LoadSceneByName("Main Menu");
                return;
            }
        }

        preStillCounter = 0f;
        stillTimeCounter = requiredStillTime;
        statusText.text = "Please sit still in a comfortable way";
        isCounting = false;
        isComplete = false;
        lastStableRotation = playerHead.rotation; // Record current head rotation as last stable state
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

        // Get camera forward vector
        Vector3 cameraForward = Camera.main.transform.forward;
        cameraForward.y = 0; // Remove Y component to get horizontal direction vector

        // Compute angle between gaze and horizontal direction
        float angle = Vector3.Angle(cameraForward, Camera.main.transform.forward);

        // Check whether gaze is upward or downward
        //float heightOffset = 0;
        if (Camera.main.transform.forward.y > 0) // Gaze upward
        {
            GameManager.HeightOffset = -Mathf.Min(angle, 45.0f) / 45.0f * 1.8f;
        }
        else // Gaze downward
        {
            GameManager.HeightOffset = Mathf.Min(angle, 45.0f) / 45.0f * 1.8f;
        }
        SceneTransationManager.Instance.LoadSceneByName("Main Menu");
    }

    float ComputeEstimatedHeightOffset()
    {
        Vector3 cameraForward = Camera.main.transform.forward;
        cameraForward.y = 0;
        float angle = Vector3.Angle(cameraForward, Camera.main.transform.forward);
        if (Camera.main.transform.forward.y > 0)
        {
            return -Mathf.Min(angle, 45.0f) / 45.0f * 1.8f;
        }
        else
        {
            return Mathf.Min(angle, 45.0f) / 45.0f * 1.8f;
        }
    }
}