using UnityEngine;

/// <summary>
/// A thing in the game world the player can focus and choose, linked to its
/// neighbours by <see cref="NextItem"/> and <see cref="LastItem"/>.
/// Focus moves through <see cref="Focus"/> only, whether the move comes from the
/// next/previous input, the mouse or the headset ray.
/// </summary>
public class GameItems : MonoBehaviour
{
    private const int LoopGuard = 64;

    // References to other game objects
    public GameObject LastItem; // The previous item in the list
    public GameObject Pointer; // Pointer to indicate the current item
    public GameObject NextItem; // The next item in the list

    // Item properties
    public string itemTag; // Tag to identify the item
    public Sprite itemSprite; // Sprite representing the item
    public Color itemColor; // Color associated with the item
    public bool isSelectable = true; // Indicates if the item is selectable

    /// <summary>The item the game's focus is on, or null.</summary>
    public static GameItems Current =>
        GameManager.currentItem != null ? GameManager.currentItem.GetComponent<GameItems>() : null;

    // Method to go to the next item
    public virtual void GoNext()
    {
        // Implementation for going to the next item
    }

    // Method to go to the last item
    public virtual void GoLast()
    {
        // Implementation for going to the last item
    }

    // Method to select the item
    public virtual void SelectItem()
    {
        // Implementation for selecting the item
    }

    // Method to update the visual representation of the selected item
    public virtual void UpdateSelectionVisual()
    {
        // Implementation for updating selection visual
    }

    // Method to reset the visual representation of the selection
    public virtual void ResetSelectionVisual()
    {
        // Implementation for resetting selection visual
    }

    /// <summary>What this item shows while it loses the focus, such as a door closing.</summary>
    protected virtual void FocusLeft()
    {
    }

    /// <summary>What this item shows when it gets the focus, such as a door opening.</summary>
    protected virtual void FocusArrived()
    {
    }

    /// <summary>
    /// Moves the focus from this item to the next one that can be chosen now,
    /// along <see cref="NextItem"/> (forward) or <see cref="LastItem"/>.
    /// </summary>
    protected void StepFocus(bool forward)
    {
        GameItems target = this;
        for (int guard = 0; guard < LoopGuard; guard++)
        {
            GameObject neighbour = forward ? target.NextItem : target.LastItem;
            target = neighbour != null ? neighbour.GetComponent<GameItems>() : null;
            if (target == null || target == this)
            {
                return;
            }
            if (target.isSelectable)
            {
                Focus(target);
                return;
            }
        }
    }

    /// <summary>
    /// Puts the game's focus on <paramref name="target"/>: the current item shows
    /// it is left, the info panel and narration follow, and the target shows it is current.
    /// </summary>
    public static void Focus(GameItems target)
    {
        if (target == null || !target.isSelectable)
        {
            return;
        }
        GameItems current = Current;
        if (current == target)
        {
            return;
        }
        if (current != null)
        {
            current.FocusLeft();
        }
        GameManager.currentItem = target.gameObject;
        InfoPanelUpdate panel = GameManager.currentButton != null
            ? GameManager.currentButton.GetComponent<InfoPanelUpdate>()
            : null;
        if (panel != null)
        {
            panel.UpdateTitle();
        }
        target.FocusArrived();
        Narration.SpeakCurrentButton();
    }

    /// <summary>
    /// The nearest item along <paramref name="ray"/> that the focus can move to:
    /// the current item or one its <see cref="NextItem"/> chain reaches, chosen now
    /// and drawn. Null when the ray misses them all.
    /// </summary>
    public static GameItems UnderRay(Ray ray, float maxDistance, out float distance)
    {
        distance = float.MaxValue;
        GameItems best = null;
        GameItems start = Current;
        GameItems item = start;
        for (int guard = 0; item != null && guard < LoopGuard; guard++)
        {
            if (item.isSelectable && item.isActiveAndEnabled && TryHit(item, ray, out float hit) &&
                hit <= maxDistance && hit < distance)
            {
                best = item;
                distance = hit;
            }
            item = item.NextItem != null ? item.NextItem.GetComponent<GameItems>() : null;
            if (item == start)
            {
                break;
            }
        }
        return best;
    }

    /// <summary>
    /// Where <paramref name="ray"/> first meets what the item draws. A sprite counts
    /// only where it has pixels, so the clear margin around one never covers a
    /// neighbour; a model counts by the box it fills.
    /// </summary>
    private static bool TryHit(GameItems item, Ray ray, out float distance)
    {
        distance = float.MaxValue;
        foreach (Renderer renderer in item.GetComponentsInChildren<Renderer>())
        {
            if (!renderer.enabled)
            {
                continue;
            }
            float hit;
            bool hits = renderer is SpriteRenderer sprite
                ? HitsSprite(sprite, ray, out hit)
                : HitsBox(renderer.bounds, ray, out hit);
            if (hits && hit < distance)
            {
                distance = hit;
            }
        }
        return distance < float.MaxValue;
    }

    private static bool HitsBox(Bounds bounds, Ray ray, out float distance)
    {
        // Some models are flat; a little depth lets a ray along their face still hit.
        bounds.Expand(0.02f);
        return bounds.IntersectRay(ray, out distance);
    }

    /// <summary>The ray against the sprite's own mesh, which Unity fits to its visible pixels.</summary>
    public static bool HitsSprite(SpriteRenderer renderer, Ray ray, out float distance)
    {
        distance = 0f;
        Sprite sprite = renderer.sprite;
        if (sprite == null)
        {
            return false;
        }
        Transform t = renderer.transform;
        var plane = new Plane(t.forward, t.position);
        if (!plane.Raycast(ray, out distance) && !new Plane(-t.forward, t.position).Raycast(ray, out distance))
        {
            return false;
        }
        Vector3 local = t.InverseTransformPoint(ray.GetPoint(distance));
        var point = new Vector2(renderer.flipX ? -local.x : local.x, renderer.flipY ? -local.y : local.y);
        Vector2[] vertices = sprite.vertices;
        ushort[] triangles = sprite.triangles;
        for (int i = 0; i + 2 < triangles.Length; i += 3)
        {
            if (InTriangle(point, vertices[triangles[i]], vertices[triangles[i + 1]], vertices[triangles[i + 2]]))
            {
                return true;
            }
        }
        return false;
    }

    private static bool InTriangle(Vector2 p, Vector2 a, Vector2 b, Vector2 c)
    {
        float d1 = Cross(p, a, b);
        float d2 = Cross(p, b, c);
        float d3 = Cross(p, c, a);
        bool negative = d1 < 0f || d2 < 0f || d3 < 0f;
        bool positive = d1 > 0f || d2 > 0f || d3 > 0f;
        return !(negative && positive);
    }

    private static float Cross(Vector2 p, Vector2 a, Vector2 b)
    {
        return (p.x - b.x) * (a.y - b.y) - (a.x - b.x) * (p.y - b.y);
    }
}
