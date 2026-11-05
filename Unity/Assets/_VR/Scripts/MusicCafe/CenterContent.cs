using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

public class CenterContent : MonoBehaviour
{
    public RectTransform content; // Content RectTransform
    public RectTransform viewport; // Viewport RectTransform

    void Start()
    {
        // Center once during initialization
        CenterTheContent();

        // Listen for content size changes
        LayoutRebuilder.MarkLayoutForRebuild(content);
        content.GetComponent<ContentSizeFitter>().SetLayoutHorizontal();
        content.GetComponent<ContentSizeFitter>().SetLayoutVertical();

        // Register for RectTransform changes
        RectTransformChangeListener.AddListenerTo(content, OnRectTransformDimensionsChange);
    }

    void OnRectTransformDimensionsChange()
    {
        CenterTheContent();
    }

    void CenterTheContent()
    {
        float contentWidth = content.rect.width;
        float viewportWidth = viewport.rect.width;

        // Calculate the center offset
        float offset = (viewportWidth - contentWidth) / 2;
        // Set the new position
        content.localPosition = new Vector3(offset, content.localPosition.y, content.localPosition.z);
    }

    // Remove event listeners
    void OnDestroy()
    {
        RectTransformChangeListener.RemoveListenerFrom(content, OnRectTransformDimensionsChange);
    }
}

// Helper for observing RectTransform size changes
public class RectTransformChangeListener : MonoBehaviour
{
    public UnityAction onRectTransformDimensionsChange;

    public static void AddListenerTo(RectTransform rectTransform, UnityAction action)
    {
        RectTransformChangeListener listener = rectTransform.GetComponent<RectTransformChangeListener>();
        if (listener == null)
        {
            listener = rectTransform.gameObject.AddComponent<RectTransformChangeListener>();
        }
        listener.onRectTransformDimensionsChange += action;
    }

    public static void RemoveListenerFrom(RectTransform rectTransform, UnityAction action)
    {
        RectTransformChangeListener listener = rectTransform.GetComponent<RectTransformChangeListener>();
        if (listener != null)
        {
            listener.onRectTransformDimensionsChange -= action;
        }
    }

    void OnRectTransformDimensionsChange()
    {
        if (onRectTransformDimensionsChange != null)
            onRectTransformDimensionsChange.Invoke();
    }
}