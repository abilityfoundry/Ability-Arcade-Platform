using System;
using UnityEngine;

/// <summary>
/// Headset option. When on, a controller ray moves <c>currentButton</c>.
/// The button bound at calibration still confirms, moves, and plays.
/// </summary>
public static class RaySelection
{
    public static bool Enabled
    {
        get => enabled;
        set
        {
            if (enabled == value)
            {
                return;
            }
            enabled = value;
            Changed?.Invoke();
        }
    }

    public static event Action Changed;

    private static bool enabled;

    public static void Toggle()
    {
        Enabled = !Enabled;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        enabled = false;
        Changed = null;
    }
}

/// <summary>
/// Remembers the button the ray is on, and asks for a focus change only when
/// that button changes. A ray that stays on A must not pull the highlight back
/// after the switch moves it onward.
/// </summary>
public sealed class RayFocusTracker
{
    private GameObject latched;

    public GameObject Latched => latched;

    public void Clear()
    {
        latched = null;
    }

    /// <summary>True when <paramref name="hit"/> is a new button and is not already the focus.</summary>
    public bool Consume(GameObject hit, GameObject current)
    {
        if (hit == latched)
        {
            return false;
        }
        latched = hit;
        return hit != null && hit != current;
    }
}

/// <summary>World-ray against a UI rectangle. Both faces count, so canvas facing does not matter.</summary>
public static class ControllerRayMath
{
    public static bool Hits(Ray ray, RectTransform rect, float maxDistance, out float distance)
    {
        distance = 0f;
        if (rect == null)
        {
            return false;
        }

        if (!TryPlane(ray, rect.forward, rect.position, maxDistance, out Vector3 point, out distance) &&
            !TryPlane(ray, -rect.forward, rect.position, maxDistance, out point, out distance))
        {
            return false;
        }

        Vector3 local = rect.InverseTransformPoint(point);
        return rect.rect.Contains(new Vector2(local.x, local.y));
    }

    private static bool TryPlane(Ray ray, Vector3 normal, Vector3 point, float maxDistance,
        out Vector3 hit, out float distance)
    {
        hit = default;
        distance = 0f;
        var plane = new Plane(normal, point);
        if (!plane.Raycast(ray, out distance) || distance < 0f || distance > maxDistance)
        {
            return false;
        }
        hit = ray.GetPoint(distance);
        return true;
    }
}
