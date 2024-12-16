using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class AccountSelector : MonoBehaviour
{
    public GameObject BackgroundPanel;
    public RectTransform parentContainer; 
    public GameObject accountPrefab;
    public GameObject addButtonPrefab;
    public GameObject guestModeButton; 

    private List<UserAccount> accountList = new List<UserAccount>();
    private List<GameObject> buttonList = new List<GameObject>();

    public GameObject ButtonParent;
    public GameObject childrenPanel;
    public GameObject LoginPanel;

    private void Awake()
    {
       
    }
    private void OnEnable()
    {
        BackgroundPanel.GetComponent<BackgroundPanelController>().UpdatePanelWidth(accountList.Count + 1);
    }

    private void OnDisable()
    {
        BackgroundPanel.GetComponent<BackgroundPanelController>().ResetPanelWidth();
    }
    public void SetupUI()
    {
      
        accountList = AccountManager.instance.savedAccounts;

    
        buttonList.Clear();

      
        for (int i = 0; i < accountList.Count; i++)
        {
            GameObject accountIcon = Instantiate(accountPrefab, parentContainer);
           
            accountIcon.GetComponent<BaseButton>().ButtonParent = ButtonParent;
            accountIcon.GetComponent<BaseButton>().childrenPanel = childrenPanel;
            accountIcon.GetComponent<ProfileButton>().accountSelector = this;
            accountIcon.GetComponent<ProfileButton>().clientId = accountList[i].userId;
            accountIcon.GetComponent<ProfileButton>().index = i;

          
            ClientAvatarDisplay.instance.LoadClientAvatar(accountList[i].userId, accountIcon.GetComponent<BaseButton>().img);
            ClientAvatarDisplay.instance.LoadClientName(accountList[i].userId, accountIcon.GetComponent<BaseButton>().txt);

            buttonList.Add(accountIcon);
        }

     
        GameObject addIcon = Instantiate(addButtonPrefab, parentContainer);
        buttonList.Add(addIcon);
        Debug.Log("Add Icon for add account");
        addIcon.GetComponent<AddAccountButton>().accountSelector = this;
        addIcon.GetComponent<AddAccountButton>().ButtonParent = ButtonParent;
        addIcon.GetComponent<AddAccountButton>().childrenPanel = LoginPanel;

     
        SetupNavigation();
    }

    void SetupNavigation()
    {
        int buttonCount = buttonList.Count;
        Debug.Log("Setup navigation");
       
        for (int i = 0; i < buttonCount; i++)
        {
            GameObject currentButton = buttonList[i];
            BaseButton baseButton = currentButton.GetComponent<BaseButton>();

            GameObject nextButton = buttonList[(i + 1) % buttonCount];
            GameObject lastButton = buttonList[(i - 1 + buttonCount) % buttonCount];

            baseButton.NextButton = nextButton;
            baseButton.LastButton = lastButton;
        }

      
        if (guestModeButton != null)
        {
            BaseButton guestBaseButton = guestModeButton.GetComponent<BaseButton>();

        
            guestBaseButton.NextButton = buttonList[0];

        
            buttonList[0].GetComponent<BaseButton>().LastButton = guestModeButton;

           
            buttonList[buttonCount - 1].GetComponent<BaseButton>().NextButton = guestModeButton;

         
            guestBaseButton.LastButton = buttonList[buttonCount - 1];
        }
    }

    
}
