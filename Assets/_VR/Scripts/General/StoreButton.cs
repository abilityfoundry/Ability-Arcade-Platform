using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
public class StoreButton : UIButton
{
    public Sprite Lock, Unlock;
    public bool isLocked = true;
    public GameObject BlockPanel;
    public int itemPrice;
    public TextMeshProUGUI Price;
    public string itemId;
    protected override void Awake()
    {
        base.Awake();

        UpdateLockStatus();
        tag = gameObject.name;
        Price.text = itemPrice.ToString();
    }

    private void UpdateLockStatus() {

        if (itemId != "0")
        {
            isLocked = !GameManager.instance.IsItemUnlocked(itemId);
        }
        else {
            isLocked = false;

        }
        BlockPanel.SetActive(isLocked);

    }


    public override void Highlighted()
    {
        ScaleUp();
        if (isLocked)
        {
            BonusElement.GetComponent<Image>().sprite = Unlock;
        }
    }

    public override void DeHighlighted()
    {
        ScaleDown();
        if (isLocked)
        {
            BonusElement.GetComponent<Image>().sprite = Lock;
        }

    }

    public void OnButtonClicked()
    {


        if (isLocked)
        {
            UnlockItem();

        }

        else {

            //Change to scene
        }
    }

    public void UnlockItem() {
        if (GameManager.instance.CurrentUserXogold >= itemPrice)
        {
            GameManager.instance.UpdateCurrency(-itemPrice, XogoldChangeReason.StoreUnlock);
            GameManager.instance.UnlockItem(itemId, itemPrice);
            UpdateLockStatus();

        }
        else {

            //ShowMessage
        }

    }
}



