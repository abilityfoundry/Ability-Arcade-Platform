using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Item focus has one path: next/previous, the mouse and the headset ray all end in
/// <see cref="GameItems.Focus"/>, so they show the same thing.
/// </summary>
public class GameItemFocusTests
{
    private sealed class Probe : GameItems
    {
        public readonly List<string> Log = new List<string>();
        public void Next() => StepFocus(true);
        public void Last() => StepFocus(false);
        protected override void FocusLeft() => Log.Add("left " + name);
        protected override void FocusArrived() => Log.Add("arrived " + name);
    }

    private readonly List<GameObject> made = new List<GameObject>();
    private GameObject savedItem;
    private GameObject savedButton;

    [SetUp]
    public void SetUp()
    {
        savedItem = GameManager.currentItem;
        savedButton = GameManager.currentButton;
        GameManager.currentButton = null;
    }

    [TearDown]
    public void TearDown()
    {
        GameManager.currentItem = savedItem;
        GameManager.currentButton = savedButton;
        foreach (GameObject go in made)
        {
            Object.DestroyImmediate(go);
        }
        made.Clear();
    }

    /// <summary>A ring of quads in a row at z = 2, one metre apart, linked both ways.</summary>
    private Probe[] Ring(int count)
    {
        var items = new Probe[count];
        for (int i = 0; i < count; i++)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Quad);
            go.name = "item" + i;
            go.transform.position = new Vector3(i, 0f, 2f);
            made.Add(go);
            items[i] = go.AddComponent<Probe>();
        }
        for (int i = 0; i < count; i++)
        {
            items[i].NextItem = items[(i + 1) % count].gameObject;
            items[i].LastItem = items[(i + count - 1) % count].gameObject;
        }
        return items;
    }

    private static Ray At(float x) => new Ray(new Vector3(x, 0f, 0f), Vector3.forward);

    [Test]
    public void NextSkipsAnItemThatCannotBeChosen_AndOnlyTheRealEndsReact()
    {
        Probe[] items = Ring(4);
        items[1].isSelectable = false;
        GameManager.currentItem = items[0].gameObject;

        items[0].Next();

        Assert.AreEqual(items[2].gameObject, GameManager.currentItem);
        CollectionAssert.AreEqual(new[] { "left item0" }, items[0].Log);
        CollectionAssert.IsEmpty(items[1].Log);
        CollectionAssert.AreEqual(new[] { "arrived item2" }, items[2].Log);
    }

    [Test]
    public void PreviousWrapsAroundTheRing()
    {
        Probe[] items = Ring(3);
        GameManager.currentItem = items[0].gameObject;

        items[0].Last();

        Assert.AreEqual(items[2].gameObject, GameManager.currentItem);
    }

    [Test]
    public void PointingAtAnItemFocusesIt_TheSameWayAStepWould()
    {
        Probe[] items = Ring(4);
        GameManager.currentItem = items[0].gameObject;

        GameItems hit = GameItems.UnderRay(At(3f), 10f, out float distance);
        GameItems.Focus(hit);

        Assert.AreEqual(items[3], hit);
        Assert.AreEqual(2f, distance, 0.05f);
        Assert.AreEqual(items[3].gameObject, GameManager.currentItem);
        CollectionAssert.AreEqual(new[] { "left item0" }, items[0].Log);
        CollectionAssert.AreEqual(new[] { "arrived item3" }, items[3].Log);
        CollectionAssert.IsEmpty(items[1].Log, "items in between are not stepped through");
    }

    [Test]
    public void FocusingTheCurrentItemAgainDoesNothing()
    {
        Probe[] items = Ring(2);
        GameManager.currentItem = items[0].gameObject;

        GameItems.Focus(items[0]);

        CollectionAssert.IsEmpty(items[0].Log);
    }

    [Test]
    public void TheRayIgnoresUsedUpItems_ItemsOffTheRing_AndFarOnes()
    {
        Probe[] items = Ring(3);
        Probe[] other = Ring(1);
        other[0].transform.position = new Vector3(5f, 0f, 2f);
        items[1].isSelectable = false;
        GameManager.currentItem = items[0].gameObject;

        Assert.IsNull(GameItems.UnderRay(At(1f), 10f, out _), "used up");
        Assert.IsNull(GameItems.UnderRay(At(5f), 10f, out _), "not on the current ring");
        Assert.IsNull(GameItems.UnderRay(At(2f), 1f, out _), "beyond reach");
        Assert.AreEqual(items[2], GameItems.UnderRay(At(2f), 10f, out _));
    }

    [Test]
    public void AHiddenItemCannotBePointedAt()
    {
        Probe[] items = Ring(2);
        items[1].GetComponent<Renderer>().enabled = false;
        GameManager.currentItem = items[0].gameObject;

        Assert.IsNull(GameItems.UnderRay(At(1f), 10f, out _));
    }

    /// <summary>
    /// A sprite with a clear margin, like the Monster Mash jelly, sits in front of a
    /// smaller item. Pointing through the margin reaches the item behind.
    /// </summary>
    [Test]
    public void TheClearMarginOfASpriteDoesNotHideTheItemBehindIt()
    {
        Probe[] items = Ring(2);
        items[0].gameObject.SetActive(false);
        var texture = new Texture2D(64, 64, TextureFormat.RGBA32, false);
        var pixels = new Color32[64 * 64];
        for (int y = 24; y < 40; y++)
        {
            for (int x = 24; x < 40; x++)
            {
                pixels[y * 64 + x] = new Color32(255, 255, 255, 255);
            }
        }
        texture.SetPixels32(pixels);
        texture.Apply();
        Sprite sprite = Sprite.Create(texture, new Rect(0, 0, 64, 64), new Vector2(0.5f, 0.5f), 32f, 0, SpriteMeshType.Tight);

        // Front: a 2 m sprite, drawn only in its middle half metre.
        var front = new GameObject("front");
        made.Add(front);
        front.transform.position = new Vector3(0f, 0f, 2f);
        front.AddComponent<SpriteRenderer>().sprite = sprite;
        Probe jelly = front.AddComponent<Probe>();
        // Behind it, near its top corner where the sprite is clear.
        Probe slot = items[1];
        slot.transform.position = new Vector3(0.8f, 0.8f, 3f);
        jelly.NextItem = slot.gameObject;
        slot.NextItem = front;
        GameManager.currentItem = front;

        Ray throughMargin = new Ray(new Vector3(0.8f, 0.8f, 0f), Vector3.forward);
        Ray throughMiddle = new Ray(new Vector3(0f, 0f, 0f), Vector3.forward);
        Assert.AreEqual(slot, GameItems.UnderRay(throughMargin, 10f, out _));
        Assert.AreEqual(jelly, GameItems.UnderRay(throughMiddle, 10f, out _));

        Object.DestroyImmediate(sprite);
        Object.DestroyImmediate(texture);
    }

    /// <summary>Every item on the Monster Mash ring must be drawn, or the mouse and ray cannot reach it.</summary>
    [TestCase("Assets/_VR/Scenes/Monster Mash.unity")]
    [TestCase("Assets/_Flat/Scenes/Monster Mash Flat.unity")]
    public void EveryMonsterMashItemHasSomethingToPointAt(string scene)
    {
        EditorSceneManager.OpenScene(scene);
        GameItems[] items = Object.FindObjectsByType<GameItems>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        Assert.IsNotEmpty(items);
        foreach (GameItems item in items)
        {
            Assert.IsNotNull(item.GetComponentInChildren<Renderer>(true), item.name + " has no renderer");
        }
    }
}
