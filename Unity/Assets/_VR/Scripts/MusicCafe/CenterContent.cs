using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

public class CenterContent : MonoBehaviour
{
    public RectTransform content; // Content的RectTransform
    public RectTransform viewport; // Viewport的RectTransform

    void Start()
    {
        // 初始化时居中一次
        CenterTheContent();

        // 监听content尺寸变化
        LayoutRebuilder.MarkLayoutForRebuild(content);
        content.GetComponent<ContentSizeFitter>().SetLayoutHorizontal();
        content.GetComponent<ContentSizeFitter>().SetLayoutVertical();

        // 注册RectTransform变化事件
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

        // 计算中心偏移量
        float offset = (viewportWidth - contentWidth) / 2;
        // 设置新的位置
        content.localPosition = new Vector3(offset, content.localPosition.y, content.localPosition.z);
    }

    // 确保移除事件监听
    void OnDestroy()
    {
        RectTransformChangeListener.RemoveListenerFrom(content, OnRectTransformDimensionsChange);
    }
}

// 辅助类用于监听RectTransform尺寸的变化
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