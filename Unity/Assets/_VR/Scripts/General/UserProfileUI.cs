using UnityEngine;
using UnityEngine.UI;
using TMPro;
public class UserProfileUI : MonoBehaviour
{
    public Image icon; // User icon
    public TextMeshProUGUI nicknameText; // Nickname text

    private void OnEnable()
    {
     
        if (UserProfileManager.instance != null)
        {
            UserProfileManager.instance.RegisterUIElement(this);
        }

    
        UpdateUI(GameManager.currentClientId, GameManager.currentClientName, GameManager.currentClientSprite);
    }

    private void OnDisable()
    {
      
        if (UserProfileManager.instance != null)
        {
            UserProfileManager.instance.UnregisterUIElement(this);
        }
    }

   
    public void UpdateUI(string clientId, string clientName, Sprite clientSprite)
    {
        if (GameManager.isGuestMode) {
            nicknameText.text = XogoCopy.Get(XogoCopy.Key.Guest);
            if (icon != null) icon.enabled = false;
            return;

        }
        if (icon != null)
        {
            icon.sprite = clientSprite;
            icon.enabled = clientSprite != null;
        }

        if (nicknameText != null)
        {
            nicknameText.text = clientName;
        }
    }
}
