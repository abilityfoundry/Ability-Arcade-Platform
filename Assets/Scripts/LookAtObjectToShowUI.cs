using System.Collections;
using Unity.VisualScripting;
using UnityEngine;

public class LookAtObjectToShowUI : MonoBehaviour
{
    public Transform cameraTransform; // 玩家相机的Transform
    public static LookAtObjectToShowUI Instance;
    public GameObject settingsPanel; // 设置面板
    public float maxDistance = 5f; // 射线检测的最大距离
    private float showDuration = 0.4f;
    private float hideDuration = 0.4f;
    public CanvasGroup canvasGroup;
    [SerializeField]
    private float staringTime = 0f;
    [SerializeField]
    private bool isPanelActive = false;
    [SerializeField]
    public bool shouldShowPanel = false;// 追踪设置面板的当前状态
    private void Awake()
    {
     
            if (Instance == null)
            {
                Instance = this;

            }
            else if (Instance != this)
            {
                Destroy(gameObject);
            }

            canvasGroup = settingsPanel.GetComponent<CanvasGroup>();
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
                if (FlowerGameManager.Instance)
                {
                    if (FlowerGameManager.Instance.FinishPanel.activeSelf)
                    {

                        shouldShowPanel = false;
                    }
                }
                else if (MusicManager.Instance)
                {
                 if (MusicManager.Instance.completionPanel.activeSelf) {

                        shouldShowPanel = false;
                    }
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
          
            Debug.Log("面板显示状态"+isPanelActive);



        }
    }

    public void ShowText()
    {
        StopAllCoroutines();
        StartCoroutine(FadeTextToFullAlpha(showDuration));
        // 面板变为可见时的逻辑

        // 使用新方法查找第一个激活的、具有UIButton组件的物体
        GameObject buttonObj = FindFirstActiveButton(settingsPanel);
        if (buttonObj != null)
        {
            Debug.Log("找到的UIButton对象：" + buttonObj.name);
            GameManager.BufferButton(buttonObj);
        }
        else
        {
            Debug.LogWarning("未找到激活的、具有UIButton组件的物体！");
        }

        isPanelActive = true;
        GameManager.recenterOverrideInput = true;
        DynamicInputManager.isGameMode = false;
        DynamicInputManager.isOneTapMode = false;
    }
    public GameObject FindFirstActiveButton(GameObject parent)
    {
        // 检查当前物体是否处于激活状态且有UIButton组件
        if (parent.activeInHierarchy && parent.GetComponent<BaseButton>() != null)
        {
            return parent;
        }

        // 如果没有，则遍历所有激活状态的子物体
        foreach (Transform child in parent.transform)
        {
            if (child.gameObject.activeInHierarchy)
            {
                GameObject found = FindFirstActiveButton(child.gameObject);
                if (found != null)
                {
                    return found;
                }
            }
        }

        // 如果这个物体和所有激活的子物体中都没有找到，返回null
        return null;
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

        // 重置settingsPanel的子物体状态，并调整包含UI Container组件的Alpha值
        if (settingsPanel.transform.childCount > 0)
        {
            // 仅第一个子物体设置为激活
            settingsPanel.transform.GetChild(0).gameObject.SetActive(true);

            for (int i = 0; i < settingsPanel.transform.childCount; i++)
            {
                GameObject child = settingsPanel.transform.GetChild(i).gameObject;

                // 对于第一个以外的子物体，设置为不激活
                if (i > 0)
                {
                    child.SetActive(false);
                }

                // 检查是否包含自定义的UI Container组件，并调整Alpha值
                UIContainer uiContainer = child.GetComponent<UIContainer>();
                if (uiContainer != null)
                {
                    uiContainer.alpha = 1f; // 假设Alpha是公开的属性可以直接设置
                }
            }
        }

        staringTime = 0;
        isPanelActive = false;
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