using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class UIContainer : MonoBehaviour
{
    [Range(0, 1)] public float alpha = 1; // Transparency control
    [SerializeField] private RectTransform rectTransform;
    private List<UIElementData> uiElementDatas = new List<UIElementData>(); // List to store UI elements' original data
    private Animator anim;
    public UIContainer nextContainer; // Reference to the next container in the sequence

    private void Awake()
    {
        rectTransform = GetComponent<RectTransform>();
        anim = this.GetComponent<Animator>();

        // Store the original alpha values of all graphic elements
        foreach (var graphic in GetComponentsInChildren<Graphic>(true))
        {
            float originalAlpha = graphic.color.a;
            UIElementData data = new UIElementData(graphic, originalAlpha);
            uiElementDatas.Add(data);
        }
        UpdateAlphas();
    }
    private void Start()
    {
        UpdateAlphas();
    }
    private void Update()
    {
        UpdateAlphas();
    }

    /// <summary>
    /// Account slots are spawned after this panel first wakes. Include their
    /// graphics so they fade with the container instead of popping in opaque.
    /// </summary>
    public void RegisterNewChildGraphics()
    {
        var seen = new HashSet<Graphic>();
        for (int i = 0; i < uiElementDatas.Count; i++)
        {
            if (uiElementDatas[i].graphic != null)
            {
                seen.Add(uiElementDatas[i].graphic);
            }
        }
        foreach (var graphic in GetComponentsInChildren<Graphic>(true))
        {
            if (graphic == null || seen.Contains(graphic))
            {
                continue;
            }
            float original = graphic.color.a;
            if (original < 0.01f)
            {
                original = 1f;
            }
            uiElementDatas.Add(new UIElementData(graphic, original));
        }
        UpdateAlphas();
    }

    public RectTransform GetRectTransform()
    {
        return rectTransform;
    }

    // Update the alpha values of all UI elements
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

    // Move the UI container up
    public void GoUp()
    {
        StartCoroutine(Move(new Vector2(0f, 5f), 0.5f));
    }

    // Move the UI container down
    public void GoDown()
    {
        StartCoroutine(Move(new Vector2(0f, -5f), 0.5f));
    }

    // Move the UI container left
    public void GoLeft()
    {
        StartCoroutine(Move(new Vector2(-11f, 0f), 0.5f));
    }

    // Move the UI container right
    public void GoRight()
    {
        StartCoroutine(Move(new Vector2(11f, 0f), 0.5f));
    }

    // Set the position of the UI container above the given RectTransform
    public void SetPositionUp(RectTransform rt)
    {
        this.rectTransform.anchoredPosition = rt.anchoredPosition + new Vector2(0f, 5f);
    }

    // Set the position of the UI container below the given RectTransform
    public void SetPositionDown(RectTransform rt)
    {
        this.rectTransform.anchoredPosition = rt.anchoredPosition + new Vector2(0f, -5f);
    }

    // Coroutine to move the UI container by a specified offset over a duration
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

    
    public void GoInvisibleAndShowNext(UIContainer nextContainer)
    {
        nextContainer.alpha = 0f;
        nextContainer.UpdateAlphas();   
        nextContainer.gameObject.SetActive(true);
        StartCoroutine(FadeToAlpha(0f, () =>
        {
           
            gameObject.SetActive(false); 
            if (nextContainer != null)
            {
               nextContainer.GoVisible(); 
            }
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


   

    // Coroutine to fade the UI container to a target alpha value
    private IEnumerator FadeToAlpha(float targetAlpha, System.Action onComplete = null)
    {
        float fadeTime = 0.5f;
        float startAlpha = alpha;
        float elapsed = 0f;

        while (elapsed < fadeTime)
        {
            elapsed += Time.deltaTime;
            alpha = Mathf.Lerp(startAlpha, targetAlpha, elapsed / fadeTime);
            UpdateAlphas(); // Apply the new alpha value
            yield return null;
        }

        onComplete?.Invoke();
    }
}