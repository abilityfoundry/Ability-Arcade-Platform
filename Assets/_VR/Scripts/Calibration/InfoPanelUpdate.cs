using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using static InputProfile;

public class InfoPanelUpdate : MonoBehaviour
{
    public BaseButton uIButton;
    public TextMeshProUGUI Title,PotTalk;
    public Image itemImage;
    public Sprite empty, pot;
    public GameObject restartArrow;
    void Start()
    {
        uIButton = this.GetComponent<BaseButton>();
        StartCoroutine(ApplyWhenReady());
    }

    private IEnumerator ApplyWhenReady()
    {
        yield return XogoCopy.WhenReady();
        UpdateTitle();
        if (PotTalk != null)
        {
            PotTalk.text = XogoCopy.Get(XogoCopy.Key.MashChooseIngredient);
        }
    }
    
    // Update is called once per frame
    public void UpdateTitle()
    {

        if (currentGameInputMode == GameInputMode.Regular)
        {
            if (!GameManager.currentItem.GetComponent<GameItems>().isSelectable)
            {
                uIButton.tag = " ";
                Title.text = " ";
                itemImage.sprite = empty;

            
            }
            else {
                string item = XogoCopy.Item(GameManager.currentItem.GetComponent<GameItems>().itemTag);
                uIButton.tag = item;
                Title.text = item;
                itemImage.sprite = XogoLocalizedSprite.Resolve(
                    GameManager.currentItem.GetComponent<GameItems>().itemSprite);
              
            }
        
        }
        
    }

    public void ItemInPot() {
        
            if (PotGameManager.isSecondInPot)
            {
                Title.text = XogoCopy.Get(XogoCopy.Key.MashNowMix);
                PotTalk.text= XogoCopy.Get(XogoCopy.Key.MashMixConfirm);
                uIButton.tag = XogoCopy.Get(XogoCopy.Key.MashMixConfirm);
                itemImage.sprite = pot;
               
            }
            else {

                Title.text = "";
                PotTalk.text= XogoCopy.Get(XogoCopy.Key.MashChooseAnother);
                uIButton.tag = XogoCopy.Get(XogoCopy.Key.MashChooseAnother);
                itemImage.sprite = empty;
              
            }
        
    }

    public void PotionReady() {

        Title.text = XogoCopy.Get(XogoCopy.Key.MashUseIt);
        PotTalk.text = XogoCopy.Get(XogoCopy.Key.MashUsePotion);
        uIButton.tag = XogoCopy.Get(XogoCopy.Key.MashUsePotion);
        itemImage.sprite = PotGameManager.Instance.currentPotion.currentSprite;
       

    }

    public void PotionUsed() {
        restartArrow.SetActive(true);
        Title.text = XogoCopy.Get(XogoCopy.Key.MashStartOver);
        PotTalk.text = XogoCopy.Get(XogoCopy.Key.MashStartOverHint);
        uIButton.tag = XogoCopy.Get(XogoCopy.Key.MashStartOverHint);
        itemImage.sprite = XogoLocalizedSprite.Resolve(PotGameManager.Instance.book.itemSprite);

    }

    public void GameReset() {
        restartArrow.SetActive(false);
        UpdateTitle();
        PotTalk.text = XogoCopy.Get(XogoCopy.Key.MashChooseIngredient);
        uIButton.tag = XogoCopy.Get(XogoCopy.Key.MashChooseIngredient);

    }
    
}
