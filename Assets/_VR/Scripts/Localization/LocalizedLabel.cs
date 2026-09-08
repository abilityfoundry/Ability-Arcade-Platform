using TMPro;
using UnityEngine;

/// <summary>
/// Applies a catalog key to a TMP label and refreshes when the language changes.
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
        XogoLocale.Changed += Refresh;
        StartCoroutine(ApplyWhenReady());
    }

    private System.Collections.IEnumerator ApplyWhenReady()
    {
        yield return XogoCopy.WhenReady();
        Refresh();
    }

    private void OnDisable()
    {
        XogoLocale.Changed -= Refresh;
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
            XogoTextFit.Apply(label);
        }
    }
}
