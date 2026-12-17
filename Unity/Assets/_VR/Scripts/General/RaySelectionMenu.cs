using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Adds the ray row to the settings card, in the same way as the Language row:
/// inside the card, and in the Next/Last ring beside its neighbour.
/// Scenes without that card get one empty slot inside the existing button grid.
/// </summary>
public static class RaySelectionMenu
{
    private static float nextScan;

    public static void Tick()
    {
        if (XogoShell.IsFlat || Time.unscaledTime < nextScan)
        {
            return;
        }
        nextScan = Time.unscaledTime + 0.5f;

        RectTransform card = LocaleBootstrap.SettingsCard();
        if (card != null)
        {
            if (card.GetComponentInChildren<RaySelectionToggle>(true) == null)
            {
                InsertIntoCard(card);
            }
            return;
        }

        InsertIntoLooseClusters();
    }

    private static void InsertIntoCard(RectTransform card)
    {
        UIButton anchor = LastToggle(card.transform) ?? LastDirectButton(card.transform);
        if (anchor == null)
        {
            return;
        }

        UIButton inserted = CreateClone(anchor);
        inserted.transform.SetSiblingIndex(anchor.transform.GetSiblingIndex() + 1);
        RepairSelfLast(anchor);
        LinkAfter(anchor, inserted);
        LocaleBootstrap.RefitSettingsCard(card);
    }

    private static void InsertIntoLooseClusters()
    {
        UIButton[] buttons = Object.FindObjectsByType<UIButton>(FindObjectsSortMode.None);
        var seen = new HashSet<Transform>();
        for (int i = 0; i < buttons.Length; i++)
        {
            UIButton button = buttons[i];
            if (button == null || !IsSettingsToggle(button))
            {
                continue;
            }
            Transform parent = button.transform.parent;
            if (parent == null || !seen.Add(parent) ||
                parent.GetComponentInChildren<RaySelectionToggle>(true) != null)
            {
                continue;
            }
            UIButton anchor = LastToggle(parent) ?? button;
            UIButton inserted = CreateClone(anchor);
            PlaceInside(parent, anchor, inserted);
            RepairSelfLast(anchor);
            LinkAfter(anchor, inserted);
        }
    }

    private static UIButton CreateClone(UIButton signal)
    {
        var cloneGo = Object.Instantiate(signal.gameObject, signal.transform.parent);
        cloneGo.name = "Ray";
        StripCopiedRefreshers(cloneGo);
        var inserted = cloneGo.GetComponent<UIButton>();
        Button ui = cloneGo.GetComponent<Button>();
        if (ui != null)
        {
            ui.onClick = new Button.ButtonClickedEvent();
            ui.onClick.AddListener(inserted.RaySelectionButton);
        }
        cloneGo.AddComponent<RaySelectionToggle>();
        return inserted;
    }

    private static void StripCopiedRefreshers(GameObject clone)
    {
        foreach (var leftover in clone.GetComponentsInChildren<UpdateFocusText>(true))
        {
            leftover.enabled = false;
            Object.Destroy(leftover);
        }
        foreach (var leftover in clone.GetComponentsInChildren<UpdateContrastText>(true))
        {
            leftover.enabled = false;
            Object.Destroy(leftover);
        }
        foreach (var leftover in clone.GetComponentsInChildren<UpdateSwitchText>(true))
        {
            leftover.enabled = false;
            Object.Destroy(leftover);
        }
    }

    private static UIButton LastToggle(Transform parent)
    {
        var toggles = new List<UIButton>();
        UIButton[] buttons = parent.GetComponentsInChildren<UIButton>(true);
        for (int i = 0; i < buttons.Length; i++)
        {
            if (IsSettingsToggle(buttons[i]))
            {
                toggles.Add(buttons[i]);
            }
        }
        if (toggles.Count == 0)
        {
            return null;
        }

        var set = new HashSet<UIButton>(toggles);
        for (int i = 0; i < toggles.Count; i++)
        {
            UIButton next = toggles[i].NextButton != null
                ? toggles[i].NextButton.GetComponent<UIButton>()
                : null;
            if (next == null || !set.Contains(next))
            {
                return toggles[i];
            }
        }
        return toggles[toggles.Count - 1];
    }

    private static UIButton LastDirectButton(Transform parent)
    {
        for (int i = parent.childCount - 1; i >= 0; i--)
        {
            UIButton button = parent.GetChild(i).GetComponent<UIButton>();
            if (button != null)
            {
                return button;
            }
        }
        return null;
    }

    private static bool IsSettingsToggle(UIButton button)
    {
        Button ui = button.GetComponent<Button>();
        if (ui == null)
        {
            return false;
        }
        int count = ui.onClick.GetPersistentEventCount();
        for (int i = 0; i < count; i++)
        {
            string name = ui.onClick.GetPersistentMethodName(i);
            if (name == nameof(UIButton.NarratorButton) ||
                name == nameof(UIButton.DesaturateButton) ||
                name == nameof(UIButton.HighContrastButton))
            {
                return true;
            }
        }
        return false;
    }

    /// <summary>
    /// Puts <paramref name="inserted"/> inside the cluster.
    /// An empty grid cell is used when there is one. Otherwise the row is
    /// squeezed so the outer edges stay where they were.
    /// </summary>
    public static void PlaceInside(Transform parent, BaseButton anchor, BaseButton inserted)
    {
        var rects = new List<RectTransform>();
        var positions = new List<Vector2>();
        for (int i = 0; i < parent.childCount; i++)
        {
            var rect = parent.GetChild(i) as RectTransform;
            if (rect == null || rect == inserted.transform || rect.GetComponent<BaseButton>() == null)
            {
                continue;
            }
            rects.Add(rect);
            positions.Add(rect.anchoredPosition);
        }

        var insertedRect = inserted.transform as RectTransform;
        if (insertedRect == null || positions.Count == 0)
        {
            return;
        }

        Vector2 near = anchor.transform is RectTransform anchorRect
            ? anchorRect.anchoredPosition
            : positions[0];
        if (!TryEmptySlot(positions, near, out Vector2 slot))
        {
            slot = Squeeze(rects, insertedRect, near);
        }
        insertedRect.anchoredPosition = slot;
    }

    /// <summary>An unoccupied row/column crossing inside the current cluster, nearest to <paramref name="near"/>.</summary>
    public static bool TryEmptySlot(IReadOnlyList<Vector2> positions, Vector2 near, out Vector2 slot)
    {
        slot = default;
        if (positions == null || positions.Count == 0)
        {
            return false;
        }

        var xs = new List<float>(positions.Count);
        var ys = new List<float>(positions.Count);
        for (int i = 0; i < positions.Count; i++)
        {
            xs.Add(positions[i].x);
            ys.Add(positions[i].y);
        }
        float xTol = AxisTolerance(xs);
        float yTol = AxisTolerance(ys);
        List<float> columns = Cluster(xs, xTol);
        List<float> rows = Cluster(ys, yTol);

        bool found = false;
        float best = float.MaxValue;
        for (int c = 0; c < columns.Count; c++)
        {
            for (int r = 0; r < rows.Count; r++)
            {
                var candidate = new Vector2(columns[c], rows[r]);
                if (Occupied(positions, candidate, xTol, yTol))
                {
                    continue;
                }
                float distance = (candidate - near).sqrMagnitude;
                if (distance < best)
                {
                    best = distance;
                    slot = candidate;
                    found = true;
                }
            }
        }
        return found;
    }

    private static Vector2 Squeeze(List<RectTransform> rects, RectTransform inserted, Vector2 near)
    {
        bool horizontal = Spread(rects, true) >= Spread(rects, false);
        float min = float.MaxValue;
        float max = float.MinValue;
        for (int i = 0; i < rects.Count; i++)
        {
            float value = horizontal ? rects[i].anchoredPosition.x : rects[i].anchoredPosition.y;
            min = Mathf.Min(min, value);
            max = Mathf.Max(max, value);
        }

        int count = rects.Count + 1;
        float step = count == 1 ? 0f : (max - min) / (count - 1);
        var ordered = new List<RectTransform>(rects);
        ordered.Sort((a, b) => horizontal
            ? a.anchoredPosition.x.CompareTo(b.anchoredPosition.x)
            : a.anchoredPosition.y.CompareTo(b.anchoredPosition.y));

        int insertAt = ordered.Count;
        for (int i = 0; i < ordered.Count; i++)
        {
            float value = horizontal ? ordered[i].anchoredPosition.x : ordered[i].anchoredPosition.y;
            float nearValue = horizontal ? near.x : near.y;
            if (value > nearValue + 0.01f)
            {
                insertAt = i;
                break;
            }
        }

        for (int i = 0; i < ordered.Count; i++)
        {
            int slot = i >= insertAt ? i + 1 : i;
            float value = min + step * slot;
            Vector2 position = ordered[i].anchoredPosition;
            if (horizontal)
            {
                position.x = value;
            }
            else
            {
                position.y = value;
            }
            ordered[i].anchoredPosition = position;
        }

        float insertedValue = min + step * insertAt;
        return horizontal ? new Vector2(insertedValue, near.y) : new Vector2(near.x, insertedValue);
    }

    private static float Spread(List<RectTransform> rects, bool horizontal)
    {
        float min = float.MaxValue;
        float max = float.MinValue;
        for (int i = 0; i < rects.Count; i++)
        {
            float value = horizontal ? rects[i].anchoredPosition.x : rects[i].anchoredPosition.y;
            min = Mathf.Min(min, value);
            max = Mathf.Max(max, value);
        }
        return max - min;
    }

    private static bool Occupied(IReadOnlyList<Vector2> positions, Vector2 candidate, float xTol, float yTol)
    {
        for (int i = 0; i < positions.Count; i++)
        {
            if (Mathf.Abs(positions[i].x - candidate.x) <= xTol &&
                Mathf.Abs(positions[i].y - candidate.y) <= yTol)
            {
                return true;
            }
        }
        return false;
    }

    private static float AxisTolerance(List<float> values)
    {
        var sorted = new List<float>(values);
        sorted.Sort();
        var gaps = new List<float>();
        for (int i = 1; i < sorted.Count; i++)
        {
            float gap = sorted[i] - sorted[i - 1];
            if (gap > 0.05f)
            {
                gaps.Add(gap);
            }
        }
        if (gaps.Count == 0)
        {
            return 0.5f;
        }
        gaps.Sort();
        return Mathf.Max(0.4f, gaps[gaps.Count / 2] * 0.45f);
    }

    private static List<float> Cluster(List<float> values, float tolerance)
    {
        var sorted = new List<float>(values);
        sorted.Sort();
        var centers = new List<float>();
        int start = 0;
        for (int i = 1; i <= sorted.Count; i++)
        {
            if (i < sorted.Count && sorted[i] - sorted[i - 1] <= tolerance)
            {
                continue;
            }
            float sum = 0f;
            for (int j = start; j < i; j++)
            {
                sum += sorted[j];
            }
            centers.Add(sum / (i - start));
            start = i;
        }
        return centers;
    }

    private static void RepairSelfLast(BaseButton anchor)
    {
        if (anchor.LastButton != anchor.gameObject)
        {
            return;
        }
        BaseButton[] buttons = Object.FindObjectsByType<BaseButton>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        for (int i = 0; i < buttons.Length; i++)
        {
            if (buttons[i] != null && buttons[i].NextButton == anchor.gameObject)
            {
                anchor.LastButton = buttons[i].gameObject;
                return;
            }
        }
    }

    public static void LinkAfter(BaseButton anchor, BaseButton inserted)
    {
        GameObject next = anchor.NextButton;
        inserted.LastButton = anchor.gameObject;
        inserted.NextButton = next;
        anchor.NextButton = inserted.gameObject;
        if (next == null)
        {
            return;
        }
        BaseButton nextButton = next.GetComponent<BaseButton>();
        if (nextButton == null)
        {
            return;
        }
        // A next that already points back, or a broken self-link, joins the new row.
        // A next that points at someone else is left alone.
        if (nextButton.LastButton == anchor.gameObject ||
            nextButton.LastButton == next ||
            nextButton.LastButton == null)
        {
            nextButton.LastButton = inserted.gameObject;
        }
    }
}
