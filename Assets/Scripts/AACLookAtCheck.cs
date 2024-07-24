using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class AACLookAtCheck : MonoBehaviour
{
    public Transform cameraTransform; // 玩家相机的Transform
    public float maxDistance = 10f; // 射线检测的最大距离
    private float showDuration = 0.4f;
    private float hideDuration = 0.4f;
    public CanvasGroup canvasGroup;
    [SerializeField]
    private float staringTime = 0f;
    [SerializeField]
    private bool isPanelActive = false;
    [SerializeField]
    public bool shouldShowPanel = false;// 追踪设置面板的当前状态
    public BaseButton firstSelectButton;
    public GameObject currentHighlitedButton;
    public UIContainer firstSelectContainer;
    private void Awake()
    {

        canvasGroup = this.GetComponent<CanvasGroup>();
    }
    void Update()
    {
        RaycastHit hit;
        shouldShowPanel = false;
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
                /*
                if (FlowerGameManager.Instance)
                {
                    if (FlowerGameManager.Instance.FinishPanel.activeSelf)
                    {
                        shouldShowPanel = false;
                    }
                }
                else if (MusicManager.Instance)
                {
                    if (MusicManager.Instance.completionPanel.activeSelf)
                    {
                        shouldShowPanel = false;
                    }
                }
                */
            }
            else
            {
                staringTime = 0;
            }
        }
        else
        {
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
            else
            {
                Debug.Log("隐藏设置按钮");
                HideText();
            }
            Debug.Log("面板显示状态" + isPanelActive);
        }
    }
    public void ShowText()
    {
        isPanelActive = true;
        StopAllCoroutines();
        StartCoroutine(FadeTextToFullAlpha(showDuration));
        // 面板变为可见时的逻辑
        // 使用新方法查找第一个激活的、具有UIButton组件的物体
        if (currentHighlitedButton == null)
        {
            GameObject buttonObj = firstSelectButton.gameObject;
            if (buttonObj != null)
            {
                Debug.Log("找到的UIButton对象：" + buttonObj.name);
                GameManager.BufferButton(buttonObj);
            }
            else
            {
                Debug.LogWarning("未找到激活的、具有UIButton组件的物体！");
            }
        }
        else {
            GameManager.BufferButton(currentHighlitedButton);

        }
        
        GameManager.recenterOverrideInput = true;
        DynamicInputManager.isGameMode = false;
        DynamicInputManager.isOneTapMode = false;
    }

    
    public void HideText()
    {
        isPanelActive = false;
        currentHighlitedButton = GameManager.currentButton;
        StopAllCoroutines();
        StartCoroutine(FadeTextToZeroAlpha(hideDuration));
        // 面板变为不可见时的逻辑
        if (GameManager.recenterOverrideInput)
        {
            GameManager.ReleaseBuffer();
        }
        staringTime = 0;
       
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
