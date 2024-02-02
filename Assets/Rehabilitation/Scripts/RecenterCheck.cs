using System.Collections;
using System.Collections.Generic;
using Unity.XR.CoreUtils;
using UnityEngine;
using TMPro;
public class RecenterCheck : MonoBehaviour
{

    //Transform xROriginTransform;
    TextMeshProUGUI RecenterReminder;
    public float threshold= 40f;
    private float Timer;
    float angle;
   // public TextMeshProUGUI recenterText;
    private CanvasGroup canvasGroup;
    public float showDuration = 2.0f; // 显示文本的时间
    public float hideDuration = 0.5f; // 隐藏文本的时间
    private bool isTextShown = false;
    
    private void Awake()
    {
        //  xROriginTransform = GameObject.Find("XR Origin").transform;
        canvasGroup = GetComponent<CanvasGroup>();
        if (canvasGroup == null)
            canvasGroup = RecenterReminder.gameObject.AddComponent<CanvasGroup>();
    }
    void Start()
    {
        Timer = 0;
        if (DynamicInputManager.instance.currentInputMode == DynamicInputManager.InputMode.DualButtonHolding)
        {
            this.GetComponent<UIButton>().tag = "Hold your primary button to recenter";
        }
        else if (DynamicInputManager.instance.currentInputMode == DynamicInputManager.InputMode.SingleButtonHolding) {
            this.GetComponent<UIButton>().tag = "Hold button to recenter";
        }
        else if (DynamicInputManager.instance.currentInputMode == DynamicInputManager.InputMode.DualButtonLite)
        {
            this.GetComponent<UIButton>().tag = "Double click primary button to recenter";
        }
        else if (DynamicInputManager.instance.currentInputMode == DynamicInputManager.InputMode.SingleButtonLite)
        {
            this.GetComponent<UIButton>().tag = "Double click button to recenter";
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
            if (Timer > 5f && !isTextShown)
            {
                ShowRecenterText();
                GameManager.BufferButton(this.gameObject);
                Debug.Log("触发");
                isTextShown = true;
              //  GameManager.recenterOverrideInput = true;
            }
        }
        else
        {
           
//            Debug.Log(angle-threshold);
            if (isTextShown)
            {
                HideRecenterText();
                GameManager.ReleaseBuffer();
                isTextShown = false;
              //  GameManager.recenterOverrideInput = false;
            }
            Timer = 0;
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
