using UnityEngine;

/// <summary>
/// Hides UI canvases until localized copy has been applied, so the player never
/// sees the English scene defaults flash on the first frame.
/// WebGL skips this: copy is already in <see cref="XogoCopyCatalog"/> and a
/// failed Addressables init must not leave the screen black.
/// </summary>
public static class LocalizationViewGate
{
    public static void Hide(Component host)
    {
        if (XogoLocale.UseCatalogOnly || XogoCopy.IsReady)
        {
            return;
        }
        CanvasGroup group = GroupFor(host);
        if (group == null)
        {
            return;
        }
        group.alpha = 0f;
        group.interactable = false;
        group.blocksRaycasts = false;
    }

    public static void Show(Component host)
    {
        CanvasGroup group = GroupFor(host);
        if (group == null)
        {
            return;
        }
        group.alpha = 1f;
        group.interactable = true;
        group.blocksRaycasts = true;
    }

    public static void HideAll()
    {
        if (XogoLocale.UseCatalogOnly)
        {
            return;
        }
        foreach (var canvas in Object.FindObjectsOfType<Canvas>(true))
        {
            Hide(canvas);
        }
    }

    public static void ShowAll()
    {
        foreach (var canvas in Object.FindObjectsOfType<Canvas>(true))
        {
            Show(canvas);
        }
    }

    private static CanvasGroup GroupFor(Component host)
    {
        if (host == null)
        {
            return null;
        }
        Canvas canvas = host as Canvas;
        if (canvas == null)
        {
            canvas = host.GetComponentInParent<Canvas>();
        }
        if (canvas == null)
        {
            return null;
        }
        var group = canvas.GetComponent<CanvasGroup>();
        if (group == null)
        {
            group = canvas.gameObject.AddComponent<CanvasGroup>();
        }
        return group;
    }
}
