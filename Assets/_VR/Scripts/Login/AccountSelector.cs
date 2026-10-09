using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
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

    private bool _guestHooked;

    private void Awake()
    {
       
    }
    private void OnEnable()
    {
        if (buttonList.Count == 0)
        {
            SetupUI();
        }
        RebuildLayout();
        if (BackgroundPanel != null)
        {
            BackgroundPanel.GetComponent<BackgroundPanelController>()?.UpdatePanelWidth(
                buttonList.Count + 1);
        }
    }

    private void Start()
    {
#if !UNITY_WEBGL || UNITY_EDITOR
        if (ClientAvatarDisplay.instance != null)
        {
            ClientAvatarDisplay.instance.accountSelector = this;
        }
        HookGuestButton();
#endif
        if (buttonList.Count == 0)
        {
            SetupUI();
        }
        RebuildLayout();
    }

    private void OnDisable()
    {
        if (BackgroundPanel != null)
        {
            BackgroundPanel.GetComponent<BackgroundPanelController>()?.ResetPanelWidth();
        }
    }
    public void SetupUI()
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        return;
#else
        if (AccountManager.instance == null)
        {
            return;
        }

        accountList = AccountManager.instance.savedAccounts;

        for (int i = 0; i < buttonList.Count; i++)
        {
            if (buttonList[i] != null)
            {
                Destroy(buttonList[i]);
            }
        }
        buttonList.Clear();

      
        // The Player who played last comes first, so the panel opens on them.
        var order = new List<int>();
        string lastPlayerId = AccountManager.LastPlayerId;
        for (int i = 0; i < accountList.Count; i++)
        {
            if (accountList[i].playerId == lastPlayerId) order.Insert(0, i);
            else order.Add(i);
        }

        foreach (int i in order)
        {
            GameObject accountIcon = Instantiate(accountPrefab, parentContainer);
           
            accountIcon.GetComponent<BaseButton>().ButtonParent = ButtonParent;
            accountIcon.GetComponent<BaseButton>().childrenPanel = childrenPanel;
            accountIcon.GetComponent<ProfileButton>().accountSelector = this;
            accountIcon.GetComponent<ProfileButton>().clientId = accountList[i].playerId;
            accountIcon.GetComponent<ProfileButton>().index = i;

          
            if (ClientAvatarDisplay.instance != null)
            {
                ClientAvatarDisplay.instance.LoadClientAvatar(
                    accountList[i].playerId, accountIcon.GetComponent<BaseButton>().img);
                ClientAvatarDisplay.instance.LoadClientName(
                    accountList[i].playerId, accountIcon.GetComponent<BaseButton>().txt);
            }

            buttonList.Add(accountIcon);
        }

     
        GameObject addIcon = Instantiate(addButtonPrefab, parentContainer);
        buttonList.Add(addIcon);
        Debug.Log("Add Icon for add account");
        addIcon.GetComponent<AddAccountButton>().accountSelector = this;
        addIcon.GetComponent<AddAccountButton>().ButtonParent = ButtonParent;
        addIcon.GetComponent<AddAccountButton>().childrenPanel = LoginPanel;

     
        SetupNavigation();
        if (BackgroundPanel != null)
        {
            BackgroundPanel.GetComponent<BackgroundPanelController>()?.UpdatePanelWidth(
                accountList.Count + 1);
        }

        UIContainer container = GetComponentInParent<UIContainer>(true);
        if (container != null && container.gameObject.activeInHierarchy)
        {
            container.RegisterNewChildGraphics();
        }
        RebuildLayout();
#endif
    }

#if !UNITY_WEBGL || UNITY_EDITOR
    private void HookGuestButton()
    {
        if (_guestHooked || guestModeButton == null) return;
        Button button = guestModeButton.GetComponent<Button>();
        if (button == null) return;
        // Runs after the scene's ChangePanel listener: leave the selected Player.
        button.onClick.AddListener(() => AccountManager.instance?.ChooseGuest());
        _guestHooked = true;
    }
#endif

    /// <summary>Return here from the login panel and focus the first Player.</summary>
    public void ShowFromLoginPanel()
    {
        UIContainer from = LoginPanel != null ? LoginPanel.GetComponent<UIContainer>() : null;
        UIContainer to = ButtonParent != null ? ButtonParent.GetComponent<UIContainer>() : null;
        if (from == null || to == null) return;
        from.GoInvisibleAndShowNext(to);
        SetupUI();
        if (buttonList.Count == 0) return;
        if (GameManager.currentButton != null)
            GameManager.currentButton.GetComponent<BaseButton>()?.DeHighlighted();
        GameManager.currentButton = buttonList[0];
        if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(buttonList[0]);
        buttonList[0].GetComponent<BaseButton>()?.Highlighted();
        // Going to the login panel counted a step; coming back undoes it.
        TutorialManager tutorial = BackgroundPanel != null ? BackgroundPanel.GetComponent<TutorialManager>() : null;
        if (tutorial != null && tutorial.progressBar != null)
            tutorial.SetCurrentStep(tutorial.progressBar.currentStep - 1);
        if (!InputProfile.isTutorialMove) Narration.SpeakCurrentButton();
    }

    private void RebuildLayout()
    {
        if (parentContainer == null)
        {
            return;
        }
        Canvas.ForceUpdateCanvases();
        LayoutRebuilder.ForceRebuildLayoutImmediate(parentContainer);
        RectTransform scroll = parentContainer.parent as RectTransform;
        if (scroll != null)
        {
            LayoutRebuilder.ForceRebuildLayoutImmediate(scroll);
        }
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
