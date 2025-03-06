using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using static DynamicInputManager;

public class InfoPanelUpdate : MonoBehaviour
{
    public BaseButton uIButton;
    public TextMeshProUGUI Title,PotTalk;
    public Image itemImage, backgroud;
    public Sprite empty, pot;
    public GameObject restartArrow;
    void Start()
    {
        uIButton = this.GetComponent<BaseButton>();
        UpdateTitle();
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

                backgroud.color = new Color(Color.gray.r, Color.gray.g, Color.gray.b, backgroud.color.a);
            }
            else {
                uIButton.tag = GameManager.currentItem.GetComponent<GameItems>().itemTag;
                Title.text = GameManager.currentItem.GetComponent<GameItems>().itemTag;
                itemImage.sprite = GameManager.currentItem.GetComponent<GameItems>().itemSprite;
                backgroud.color = new Color(GameManager.currentItem.GetComponent<GameItems>().itemColor.r, GameManager.currentItem.GetComponent<GameItems>().itemColor.g, GameManager.currentItem.GetComponent<GameItems>().itemColor.b, backgroud.color.a);
            }
        
        }
        
    }

    public void ItemInPot() {
        
            if (PotGameManager.isSecondInPot)
            {
                Title.text = "Now Mix!";
                PotTalk.text= "Press confirm to mix a potion in the Cauldron!";
                uIButton.tag = "Press confirm to mix a potion in the Cauldron!";
                itemImage.sprite = pot;
                backgroud.color = new Color(Color.gray.r, Color.gray.g, Color.gray.b, backgroud.color.a);
            }
            else {

                Title.text = "";
                PotTalk.text= "Choose and press confirm again to select another ingredient!";
                uIButton.tag = "Choose and press confirm again to select another ingredient!";
                itemImage.sprite = empty;
                backgroud.color = new Color(Color.gray.r, Color.gray.g, Color.gray.b, backgroud.color.a);
            }
        
    }

    public void PotionReady() {

        Title.text = "Use it!";
        PotTalk.text = "Press confirm to transform the monster with your potion!";
        uIButton.tag = "Press confirm to transform the monster with your potion!";
        itemImage.sprite = PotGameManager.instance.currentPotion.currentSprite;
        backgroud.color = new Color(PotGameManager.instance.currentPotion.currentColor.r, PotGameManager.instance.currentPotion.currentColor.g, PotGameManager.instance.currentPotion.currentColor.b, backgroud.color.a);

    }

    public void PotionUsed() {
        restartArrow.SetActive(true);
        Title.text = "Start Over!";
        PotTalk.text = "Press confirm to start the game again!";
        uIButton.tag = "Press confirm to start the game again!";
        itemImage.sprite = PotGameManager.instance.book.itemSprite;

    }

    public void GameReset() {
        restartArrow.SetActive(false);
        UpdateTitle();
        PotTalk.text = "Choose an Ingredient and press confirm!";
        uIButton.tag = "Choose an Ingredient and press confirm!";

    }
    
}
