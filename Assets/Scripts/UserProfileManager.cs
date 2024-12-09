using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;

public class UserProfileManager : MonoBehaviour
{
    public static UserProfileManager instance; 

    private List<UserProfileUI> registeredUIElements = new List<UserProfileUI>(); 

    private void Awake()
    {
        if (instance == null)
        {
            instance = this;
            DontDestroyOnLoad(this);
        }
        else
        {
            Destroy(gameObject);
        }
    }

   
    public void RegisterUIElement(UserProfileUI element)
    {
        if (!registeredUIElements.Contains(element))
        {
            registeredUIElements.Add(element);
        }
    }

  
    public void UnregisterUIElement(UserProfileUI element)
    {
        if (registeredUIElements.Contains(element))
        {
            registeredUIElements.Remove(element);
        }
    }

    
    public void UpdateAllUIElements()
    {
        foreach (var element in registeredUIElements)
        {
            element.UpdateUI(GameManager.currentClientId, GameManager.currentClientName, GameManager.currentClientSprite);
        }
    }
}
