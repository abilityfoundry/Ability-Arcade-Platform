using System.Collections;
using UnityEngine;

public class LookAtObjectToShowUI : MonoBehaviour
{
    public Transform cameraTransform; // 玩家相机的Transform
    public GameObject settingsPanel; // 设置面板
    public float maxDistance = 5f; // 射线检测的最大距离
    private float showDuration = 0.4f;
    private float hideDuration = 0.4f;
    public CanvasGroup canvasGroup;
    private float staringTime = 0f;
    private bool isPanelActive = false; // 追踪设置面板的当前状态
    private void Awake()
    {
      
            canvasGroup = settingsPanel.GetComponent<CanvasGroup>();
    }
    void Update()
    {
        RaycastHit hit;
        bool shouldShowPanel = false;

        // 从玩家相机的位置向前方发射射线
        if (Physics.Raycast(cameraTransform.position, cameraTransform.forward, out hit, maxDistance))
        {
            // 检查射线是否击中带有"PauseUI"标签的物体
            if (hit.collider.CompareTag("PauseUI"))
            {
                staringTime += Time.deltaTime;
                if (staringTime > 0.3f)
                {
                    shouldShowPanel = true; // 应当显示设置面板
                }

            }
            else {

                staringTime = 0;

            }

        }
        else {
            staringTime = 0;

        }
        // 只在状态改变时更新面板状态
        if (shouldShowPanel != isPanelActive)
        {
            if (shouldShowPanel)
            {
                Debug.Log("显示设置按钮");
                ShowText();

            }
            else {
                HideText();
            }
            isPanelActive = shouldShowPanel;

           
           
            
        }
    }

    public void ShowText()
    {
        StopAllCoroutines();
        StartCoroutine(FadeTextToFullAlpha(showDuration));
        // 面板变为可见时的逻辑
        GameManager.BufferButton(settingsPanel.transform.Find("NextLevel").gameObject);
        GameManager.recenterOverrideInput = true;
        DynamicInputManager.isGameMode = false;
    }

    public void HideText()
    {
        StopAllCoroutines();
        StartCoroutine(FadeTextToZeroAlpha(hideDuration));
        // 面板变为不可见时的逻辑
        if (GameManager.recenterOverrideInput)
        {
            GameManager.ReleaseBuffer();
        }
    }

    public IEnumerator FadeTextToFullAlpha(float time)
    {
        canvasGroup.alpha = 0;
        while (canvasGroup.alpha < 1.0f)
        {
            canvasGroup.alpha += Time.deltaTime / time;
            yield return null;
        }
    }

    public IEnumerator FadeTextToZeroAlpha(float time)
    {
        canvasGroup.alpha = 1;
        while (canvasGroup.alpha > 0.0f)
        {
            canvasGroup.alpha -= Time.deltaTime / time;
            yield return null;
        }
    }
}