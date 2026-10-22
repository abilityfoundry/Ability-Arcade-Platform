using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;

public class HoldIndicatorResetTests
{
    private GameObject first;
    private GameObject second;
    private Texture2D texture;
    private Sprite ring;
    private Sprite checkmark;

    [SetUp]
    public void SetUp()
    {
        texture = new Texture2D(4, 4);
        ring = Sprite.Create(texture, new Rect(0, 0, 2, 2), Vector2.one * 0.5f);
        checkmark = Sprite.Create(texture, new Rect(2, 0, 2, 2), Vector2.one * 0.5f);
    }

    [TearDown]
    public void TearDown()
    {
        GameManager.currentButton = null;
        Object.DestroyImmediate(first);
        Object.DestroyImmediate(second);
        Object.DestroyImmediate(ring);
        Object.DestroyImmediate(checkmark);
        Object.DestroyImmediate(texture);
    }

    [Test]
    public void ChangingFocusClearsOldChargeAndNextChargeStartsAtItsOwnProgress()
    {
        BaseButton oldButton = CreateButton("Old", out Image oldRing);
        BaseButton nextButton = CreateButton("Next", out Image nextRing);

        GameManager.currentButton = oldButton.gameObject;
        oldButton.SetChargeProgress(0.8f);
        GameManager.currentButton = nextButton.gameObject;

        Assert.IsFalse(oldRing.gameObject.activeSelf);
        Assert.AreEqual(0f, oldRing.fillAmount);
        nextButton.SetChargeProgress(0.15f);
        Assert.AreEqual(0.15f, nextRing.fillAmount, 0.001f);
    }

    [Test]
    public void CancelAfterCheckmarkRestoresOriginalRing()
    {
        BaseButton button = CreateButton("Old", out Image indicator);
        button.SetChargeProgress(0.9f);
        button.PlayHoldFinish();
        indicator.sprite = checkmark;
        indicator.type = Image.Type.Simple;
        indicator.color = Color.green;

        button.CancelCharge();

        Assert.IsFalse(indicator.gameObject.activeSelf);
        Assert.AreEqual(0f, indicator.fillAmount);
        Assert.AreSame(ring, indicator.sprite);
        Assert.AreEqual(Image.Type.Filled, indicator.type);
        Assert.AreEqual(Color.white, indicator.color);
    }

    private BaseButton CreateButton(string name, out Image indicator)
    {
        GameObject root = new GameObject(name, typeof(RectTransform));
        root.SetActive(false);
        GameObject child = new GameObject("HoldIndicator", typeof(RectTransform), typeof(Image));
        child.transform.SetParent(root.transform);
        indicator = child.GetComponent<Image>();
        indicator.sprite = ring;
        indicator.color = Color.white;
        BaseButton button = root.AddComponent<BaseButton>();
        root.SetActive(true);
        if (first == null) first = root;
        else second = root;
        return button;
    }
}
