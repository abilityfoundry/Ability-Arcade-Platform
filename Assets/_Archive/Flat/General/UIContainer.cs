using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class UIContainer : MonoBehaviour
{
    [Range(0, 1)] public float alpha = 1f;
    [SerializeField] private RectTransform rectTransform;
    private readonly List<UIElementData> uiElementDatas = new List<UIElementData>();
    public UIContainer nextContainer;

    private void Awake()
    {
        rectTransform = GetComponent<RectTransform>();
        foreach (var graphic in GetComponentsInChildren<Graphic>(true))
        {
            uiElementDatas.Add(new UIElementData(graphic, graphic.color.a));
        }
        UpdateAlphas();
    }

    public RectTransform GetRectTransform()
    {
        return rectTransform;
    }

    public void UpdateAlphas()
    {
        foreach (var data in uiElementDatas)
        {
            if (data.graphic == null)
            {
                continue;
            }
            Color color = data.graphic.color;
            color.a = data.originalAlpha * alpha;
            data.graphic.color = color;
        }
    }

    public void GoUp() { StartCoroutine(Move(new Vector2(0f, 5f), 0.5f)); }
    public void GoDown() { StartCoroutine(Move(new Vector2(0f, -5f), 0.5f)); }
    public void GoLeft() { StartCoroutine(Move(new Vector2(-11f, 0f), 0.5f)); }
    public void GoRight() { StartCoroutine(Move(new Vector2(11f, 0f), 0.5f)); }

    public void SetPositionUp(RectTransform rt)
    {
        rectTransform.anchoredPosition = rt.anchoredPosition + new Vector2(0f, 5f);
    }

    public void SetPositionDown(RectTransform rt)
    {
        rectTransform.anchoredPosition = rt.anchoredPosition + new Vector2(0f, -5f);
    }

    private IEnumerator Move(Vector2 offset, float duration)
    {
        Vector2 initialPosition = rectTransform.anchoredPosition;
        Vector2 targetPosition = initialPosition + offset;
        float elapsedTime = 0f;
        InputProfile.isAnimating = true;
        while (elapsedTime < duration)
        {
            rectTransform.anchoredPosition = Vector2.Lerp(initialPosition, targetPosition, elapsedTime / duration);
            elapsedTime += Time.deltaTime;
            yield return null;
        }
        InputProfile.isAnimating = false;
        rectTransform.anchoredPosition = targetPosition;
    }

    public void GoInvisibleAndShowNext(UIContainer next)
    {
        if (next == null)
        {
            return;
        }
        next.alpha = 0f;
        next.UpdateAlphas();
        next.gameObject.SetActive(true);
        StartCoroutine(FadeToAlpha(0f, () =>
        {
            gameObject.SetActive(false);
            next.GoVisible();
        }));
    }

    public void GoInvisible()
    {
        StartCoroutine(FadeToAlpha(0f, () => gameObject.SetActive(false)));
    }

    public void GoVisible()
    {
        alpha = 0f;
        UpdateAlphas();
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
            UpdateAlphas();
            yield return null;
        }
        alpha = targetAlpha;
        UpdateAlphas();
        onComplete?.Invoke();
    }
}
