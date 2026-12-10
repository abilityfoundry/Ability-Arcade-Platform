using System;
using NUnit.Framework;
using UnityEngine;

public class ControllerRayTests
{
    [Test]
    public void RayHitsTheRectangleInFrontAndMissesTheOneBesideIt()
    {
        var go = new GameObject("button");
        try
        {
            var rect = go.AddComponent<RectTransform>();
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = new Vector2(2f, 2f);
            rect.position = new Vector3(0f, 0f, 2f);

            Assert.IsTrue(ControllerRayMath.Hits(
                new Ray(Vector3.zero, Vector3.forward), rect, 6f, out _));
            Assert.IsFalse(ControllerRayMath.Hits(
                new Ray(new Vector3(3f, 0f, 0f), Vector3.forward), rect, 6f, out _));

            rect.rotation = Quaternion.Euler(0f, 180f, 0f);
            Assert.IsTrue(ControllerRayMath.Hits(
                new Ray(Vector3.zero, Vector3.forward), rect, 6f, out _));
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(go);
        }
    }

    [Test]
    public void StayingOnTheSameButtonDoesNotPullFocusBack()
    {
        var tracker = new RayFocusTracker();
        var aimed = new GameObject("aimed");
        var moved = new GameObject("moved");
        try
        {
            Assert.IsTrue(tracker.Consume(aimed, null));
            Assert.IsFalse(tracker.Consume(aimed, moved));
            Assert.IsFalse(tracker.Consume(null, moved));
            Assert.IsTrue(tracker.Consume(aimed, moved));
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(aimed);
            UnityEngine.Object.DestroyImmediate(moved);
        }
    }

    [Test]
    public void NewRowLinksBothWaysAndRepairsASelfLink()
    {
        var parent = new GameObject("row");
        var outer = Button(parent.transform, new Vector3(-2f, 0f, 0f), "outer");
        var middle = Button(parent.transform, Vector3.zero, "middle");
        var added = Button(parent.transform, Vector3.zero, "ray");
        try
        {
            outer.NextButton = middle.gameObject;
            middle.LastButton = middle.gameObject;

            RaySelectionMenu.LinkAfter(outer, added);
            Assert.AreEqual(added.gameObject, outer.NextButton);
            Assert.AreEqual(outer.gameObject, added.LastButton);
            Assert.AreEqual(middle.gameObject, added.NextButton);
            Assert.AreEqual(added.gameObject, middle.LastButton);
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(parent);
        }
    }

    [Test]
    public void EmptySlotStaysInsideTheExistingGrid()
    {
        Vector2[] positions =
        {
            new Vector2(-5.50f, 1.41f),
            new Vector2(-0.06f, 1.41f),
            new Vector2(-5.60f, -1.05f),
            new Vector2(-0.16f, -1.05f),
            new Vector2(5.39f, 1.32f),
            new Vector2(5.45f, -0.96f),
            new Vector2(-0.07f, -3.61f),
            new Vector2(-0.07f, -6.03f)
        };

        Assert.IsTrue(RaySelectionMenu.TryEmptySlot(positions, positions[5], out Vector2 slot));

        float minX = positions[0].x, maxX = positions[0].x, minY = positions[0].y, maxY = positions[0].y;
        for (int i = 0; i < positions.Length; i++)
        {
            minX = Mathf.Min(minX, positions[i].x);
            maxX = Mathf.Max(maxX, positions[i].x);
            minY = Mathf.Min(minY, positions[i].y);
            maxY = Mathf.Max(maxY, positions[i].y);
            Assert.Greater(Vector2.Distance(slot, positions[i]), 1f);
        }
        Assert.GreaterOrEqual(slot.x, minX - 0.01f);
        Assert.LessOrEqual(slot.x, maxX + 0.01f);
        Assert.GreaterOrEqual(slot.y, minY - 0.01f);
        Assert.LessOrEqual(slot.y, maxY + 0.01f);
    }

    [Test]
    public void RayChoiceSurvivesSaveAndDefaultsOff()
    {
        PlayerSave save = PlayerSave.CreateNew("player", "quest", DateTime.UtcNow);
        Assert.IsFalse(save.settings.raySelection);

        save.settings.raySelection = true;
        PlayerSave copy = JsonUtility.FromJson<PlayerSave>(JsonUtility.ToJson(save));
        Assert.IsTrue(copy.settings.raySelection);

        PlayerSave older = JsonUtility.FromJson<PlayerSave>("{\"playerId\":\"old\"}");
        Assert.IsFalse(older.settings.raySelection);
    }

    private static BaseButton Button(Transform parent, Vector3 position, string name)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.position = position;
        return go.AddComponent<BaseButton>();
    }
}
