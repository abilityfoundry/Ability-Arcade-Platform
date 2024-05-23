using System.Collections;
using System.Collections.Generic;
using Unity.XR.CoreUtils;
using UnityEngine;
using TMPro;
using UnityEngine.InputSystem.HID;

public class RecenterCheck : MonoBehaviour
{

    //Transform xROriginTransform;
    TextMeshProUGUI RecenterReminder;
    public float threshold= 40f;
    [SerializeField]
    private float Timer;
    float angle;
   // public TextMeshProUGUI recenterText;
    public CanvasGroup canvasGroup;
    public float showDuration = 2.0f; // 显示文本的时间
    public float hideDuration = 0.5f; // 隐藏文本的时间
    [SerializeField]
    private bool isTextShown = false;
    public GameObject firstHUDButton;
    
    private void Awake()
    {
        //  xROriginTransform = GameObject.Find("XR Origin").transform;
        //canvasGroup = GetComponent<CanvasGroup>();
        if (canvasGroup == null)
            canvasGroup = RecenterReminder.gameObject.AddComponent<CanvasGroup>();
    }
    void Start()
    {
        Timer = 0;
        if (DynamicInputManager.instance.currentInputMode == DynamicInputManager.InputMode.DualButtonHolding)
        {
            firstHUDButton.GetComponent<BaseButton>().tag = "Recenter";
        }
        else if (DynamicInputManager.instance.currentInputMode == DynamicInputManager.InputMode.SingleButtonHolding) {
            firstHUDButton.GetComponent<BaseButton>().tag = "Recenter";
        }
        else if (DynamicInputManager.instance.currentInputMode == DynamicInputManager.InputMode.DualButtonLite)
        {
            firstHUDButton.GetComponent<BaseButton>().tag = "Recenter";
        }
        else if (DynamicInputManager.instance.currentInputMode == DynamicInputManager.InputMode.SingleButtonLite)
        {
            firstHUDButton.GetComponent<BaseButton>().tag = "Recenter";
        }
        // RecenterReminder = this.GetComponent<TextMeshProUGUI>();
    }

    // Update is called once per frame
    void Update()
    {
        Vector3 currentForward = Camera.main.transform.forward;
        angle = Vector3.Angle(GameManager.initialForward, currentForward);
       // RecenterReminder.text = angle + "\n" + threshold + "\n" + Timer;

        if (angle > threshold)
        {
            Timer += Time.deltaTime;
            GameManager.isLookingAway = true;
//            Debug.Log(GameManager.currentButton.name);
            if (Timer > 5f && !isTextShown)
            {
                ShowRecenterText();
                GameManager.BufferButton(firstHUDButton);
                Debug.Log("触发重新校准panel");
                isTextShown = true;
                DynamicInputManager.isGameMode = false;
                DynamicInputManager.isOneTapMode = false;
                GameManager.recenterOverrideInput = true;
            }
        }
        else
        {
            GameManager.isLookingAway = false;
//            Debug.Log(angle-threshold);
            if (isTextShown)
            {
                HideRecenterText();
                GameManager.ReleaseBuffer();
               // DynamicInputManager.isGameMode = false;
               
                
                isTextShown = false;
               // GameManager.recenterOverrideInput = false;
            }
            Timer = 0;
        }
        RaycastHit hit;
        if (Physics.Raycast( Camera.main.transform.position, Camera.main.transform.forward, out hit,5f))
        {
            // 检查射线是否击中带有"PauseUI"标签的物体
            if (hit.collider.CompareTag("PauseUI"))
            {
                Timer = 0;

            }
            

        }

        
    }

   

  

    public void ShowRecenterText()
    {
        StopAllCoroutines();
        StartCoroutine(FadeTextToFullAlpha(showDuration));
    }

    public void HideRecenterText()
    {
        StopAllCoroutines();
        StartCoroutine(FadeTextToZeroAlpha(hideDuration));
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
