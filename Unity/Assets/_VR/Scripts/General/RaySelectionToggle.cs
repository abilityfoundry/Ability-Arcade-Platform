using UnityEngine;

/// <summary>Marks the runtime settings row and keeps its on/off label in the current language.</summary>
public class RaySelectionToggle : MonoBehaviour
{
    private void OnEnable()
    {
        XogoLocale.Changed += Show;
        RaySelection.Changed += Show;
        Show();
    }

    private void OnDisable()
    {
        XogoLocale.Changed -= Show;
        RaySelection.Changed -= Show;
    }

    private void Show()
    {
        GetComponent<UIButton>()?.ShowRaySelectionLabel();
    }
}
