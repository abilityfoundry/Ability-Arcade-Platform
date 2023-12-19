using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
public class InfoPanelUpdate : MonoBehaviour
{
    public UIButton uIButton;
    public TextMeshProUGUI Title,PotTalk;
    public Image itemImage, backgroud;
    public Sprite empty,pot;
    void Start()
    {
        uIButton = this.GetComponent<UIButton>();

    }
    
    // Update is called once per frame
    public void UpdateTitle()
    {

        if (DynamicInputManager.isGameMode)
        {
            if (GameManager.currentItem.GetComponent<GameItems>().isInPot)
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
                PotTalk.text= "Choose and press confirm again to select another ingrediant!";
                uIButton.tag = "Choose and press confirm again to select another ingrediant!";
                itemImage.sprite = empty;
                backgroud.color = new Color(Color.gray.r, Color.gray.g, Color.gray.b, backgroud.color.a);
            }
        
    }
    
}
