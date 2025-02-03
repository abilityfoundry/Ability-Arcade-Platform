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
    private void Awake()
    {
        if (this.transform.Find("HoldIndicator"))
        {
            HoldIndicator = this.transform.Find("HoldIndicator").gameObject;
        }

        if (HoldIndicator)
        {
            progressCircle = HoldIndicator.GetComponent<Image>();
        }

        // Assign parent and initial positions
        if (ButtonParent == null)
        {
            ButtonParent = this.transform.parent.gameObject;
        }

        originalScale = transform.localScale;
        initialPosition = GetComponent<RectTransform>().anchoredPosition;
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
            GameManager.instance.UpdateCurrency(-itemPrice);
            GameManager.instance.UnlockItem(itemId);
            UpdateLockStatus();

        }
        else {

            //ShowMessage
        }

    }
}



