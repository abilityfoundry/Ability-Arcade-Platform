using TMPro;
using UnityEngine;

/// <summary>
/// Shrinks TMP copy to fit its rect so longer translations are not clipped.
/// Max size stays the inspector size; only shrinks, never grows.
/// </summary>
public static class XogoTextFit
{
    public static void Apply(TMP_Text tmp)
    {
        if (tmp == null)
        {
            return;
        }

        if (!tmp.enableAutoSizing)
        {
            float max = tmp.fontSize;
            if (max <= 0f)
            {
                return;
            }
            tmp.fontSizeMax = max;
            tmp.fontSizeMin = max > 8f
                ? Mathf.Max(10f, max * 0.45f)
                : Mathf.Max(0.12f, max * 0.4f);
            tmp.enableAutoSizing = true;
        }

        tmp.enableWordWrapping = true;
        tmp.overflowMode = TextOverflowModes.Overflow;
    }
}
