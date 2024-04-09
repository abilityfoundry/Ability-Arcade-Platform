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
                else if (MusicManager.Instance.completionPanel.activeSelf) {

                    shouldShowPanel = false;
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
        Debug.Log("需要设置为当前按钮的物体："+settingsPanel.transform.Find("NextLevel").gameObject);
        GameManager.BufferButton(settingsPanel.transform.Find("NextLevel").gameObject);
        isPanelActive = true;
        GameManager.recenterOverrideInput = true;
        DynamicInputManager.isGameMode = false;
        
        DynamicInputManager.isOneTapMode = false;
       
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