using TMPro;
using UnityEngine;

/// <summary>
/// Applies a Unity String Table entry to a TextMeshPro label, and refreshes when
/// the player changes language.
/// </summary>
[RequireComponent(typeof(TMP_Text))]
public class LocalizedLabel : MonoBehaviour
{
    [SerializeField] private string key;

    private TMP_Text label;

    private void Awake()
    {
        label = GetComponent<TMP_Text>();
    }

    private void OnEnable()
    {
        XogoLocale.Changed += OnLocaleChanged;
        StartCoroutine(ApplyWhenReady());
    }

    private System.Collections.IEnumerator ApplyWhenReady()
    {
        yield return XogoCopy.WhenReady();
        Refresh();
    }

    private void OnDisable()
    {
        XogoLocale.Changed -= OnLocaleChanged;
    }

    private void OnLocaleChanged()
    {
        Refresh();
    }

    public void Refresh()
    {
        if (label == null)
        {
            label = GetComponent<TMP_Text>();
        }
        if (label != null && !string.IsNullOrEmpty(key))
        {
            label.text = XogoCopy.Get(key);
        }
    }
}
