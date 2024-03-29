using System.Collections;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

public class UIContainer : MonoBehaviour
{
    [Range(0, 1)] public float alpha = 1; // 透明度控制
    [SerializeField] private RectTransform rectTransform;
    private List<UIElementData> uiElementDatas = new List<UIElementData>();
    private Animator anim;
    public UIContainer nextContainer;
    private void Awake()
    {
        rectTransform = GetComponent<RectTransform>();
        anim = this.GetComponent<Animator>();
        foreach (var graphic in GetComponentsInChildren<Graphic>(true))
        {
            float originalAlpha = graphic.color.a;
            UIElementData data = new UIElementData(graphic, originalAlpha);
            uiElementDatas.Add(data);
        }
    }

    private void Update()
    {
        UpdateAlphas();
    }
    public RectTransform GetRectTransform() {

        return rectTransform;
    }
    private void UpdateAlphas()
    {
        foreach (var data in uiElementDatas)
        {
            Color color = data.graphic.color;
            color.a = data.originalAlpha * alpha;
            data.graphic.color = color;
        }
    }
   
    public void GoUp()
    {
        StartCoroutine(Move(new Vector2(0f, 5f), 0.5f));
    }

    public void GoDown()
    {
        StartCoroutine(Move(new Vector2(0f, -5f), 0.5f));
    }
    public void GoLeft()
    {
        StartCoroutine(Move(new Vector2(-11f, 0f), 0.5f));
    }

    public void GoRight()
    {
        StartCoroutine(Move(new Vector2(11f, 0f), 0.5f));
    }
    public void SetPositionUp(RectTransform rt) {

        this.rectTransform.anchoredPosition = rt.anchoredPosition + new Vector2(0f,5f);
    }

    public void SetPositionDown(RectTransform rt)
    {

        this.rectTransform.anchoredPosition = rt.anchoredPosition + new Vector2(0f, -5f);
    }

    private IEnumerator Move(Vector2 offset, float duration)
    {
        Vector2 initialPosition = rectTransform.anchoredPosition;
        Vector2 targetPosition = initialPosition + offset;

        float elapsedTime = 0f;
        DynamicInputManager.instance.isAnimating = true;
      //  DynamicInputManager.instance.controls.DynamicControls.PrimaryAction.Disable();
      //  DynamicInputManager.instance.controls.DynamicControls.SecondaryAction.Disable();
        while (elapsedTime < duration)
        {
            rectTransform.anchoredPosition = Vector2.Lerp(initialPosition, targetPosition, elapsedTime / duration);
            elapsedTime += Time.deltaTime;
            yield return null;
        }
        //  DynamicInputManager.instance.controls.DynamicControls.PrimaryAction.Enable();
        DynamicInputManager.instance.isAnimating = false;
            rectTransform.anchoredPosition = targetPosition;
    }
    
 


   
 

    public void GoInvisible()
    {
        StartCoroutine(FadeToAlpha(0f, () => gameObject.SetActive(false)));
    }

    public void GoVisible()
    {
        alpha = 0f;               
       
        StartCoroutine(FadeToAlpha(1f));
    }

    private IEnumerator FadeToAlpha(float targetAlpha, System.Action onComplete = null)
    {
        float fadeTime = 0.5f;
        float startAlpha = alpha;
        float elapsed = 0f;

        while (elapsed < fadeTime)
        {
            elapsed += Time.deltaTime;
            alpha = Mathf.Lerp(startAlpha, targetAlpha, elapsed / fadeTime);
            UpdateAlphas(); // 这将应用新的alpha值
            yield return null;
        }

        onComplete?.Invoke();
    }
}
