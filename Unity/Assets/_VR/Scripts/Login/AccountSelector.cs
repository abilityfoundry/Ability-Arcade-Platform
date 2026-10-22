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

    // Choose mode: pick which of a Caretaker's Players to add to this headset.
    private const string AddAllLabel = "Add all";
    private List<UserAccount> _choices;
    private System.Action<string> _onChosen;
    /// <summary>True while the panel lists Players to add rather than Players to play as.</summary>
    public bool IsChoosing => _choices != null;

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

        if (IsChoosing)
        {
            for (int i = 0; i < _choices.Count; i++)
                buttonList.Add(CreateSlot(_choices[i].playerId, i, null));
            if (_choices.Count > 1)
                buttonList.Add(CreateSlot("", -1, AddAllLabel));
        }
        else
        {
            // The Player who played last comes first, so the panel opens on them.
            var order = new List<int>();
            string lastPlayerId = AccountManager.LastPlayerId;
            for (int i = 0; i < accountList.Count; i++)
            {
                if (accountList[i].playerId == lastPlayerId) order.Insert(0, i);
                else order.Add(i);
            }

            foreach (int i in order)
                buttonList.Add(CreateSlot(accountList[i].playerId, i, null));

            GameObject addIcon = Instantiate(addButtonPrefab, parentContainer);
            buttonList.Add(addIcon);
            addIcon.GetComponent<AddAccountButton>().accountSelector = this;
            addIcon.GetComponent<AddAccountButton>().ButtonParent = ButtonParent;
            addIcon.GetComponent<AddAccountButton>().childrenPanel = LoginPanel;
        }

        if (buttonList.Count == 0)
        {
            RebuildLayout();
            return;
        }

        SetupNavigation();
        if (BackgroundPanel != null)
        {
            BackgroundPanel.GetComponent<BackgroundPanelController>()?.UpdatePanelWidth(
                buttonList.Count);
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
    /// <summary>One account slot. <paramref name="label"/> replaces the Player's name.</summary>
    private GameObject CreateSlot(string playerId, int index, string label)
    {
        GameObject slot = Instantiate(accountPrefab, parentContainer);
        BaseButton button = slot.GetComponent<BaseButton>();
        button.ButtonParent = ButtonParent;
        button.childrenPanel = childrenPanel;
        ProfileButton profile = slot.GetComponent<ProfileButton>();
        profile.accountSelector = this;
        profile.clientId = playerId;
        profile.index = index;
        if (ClientAvatarDisplay.instance != null)
        {
            ClientAvatarDisplay.instance.LoadClientAvatar(playerId, button.img);
            if (label == null) ClientAvatarDisplay.instance.LoadClientName(playerId, button.txt);
        }
        if (label != null && button.txt != null) button.txt.text = label;
        return slot;
    }

    /// <summary>
    /// Shows a Caretaker's Players so someone picks which one to add to this
    /// headset, or "Add all". <paramref name="chosen"/> gets the Player ID, or null
    /// for "Add all". The panel then lists Players to play as again.
    /// </summary>
    public void ShowPlayerChoice(List<UserAccount> players, System.Action<string> chosen)
    {
        _choices = new List<UserAccount>(players);
        _onChosen = chosen;
        if (guestModeButton != null) guestModeButton.SetActive(false);
        ShowFromLoginPanel();
    }

    /// <summary>Called by a slot while choosing: index into the choices, or -1 for "Add all".</summary>
    public void Choose(int index)
    {
        if (!IsChoosing) return;
        string playerId = index >= 0 && index < _choices.Count ? _choices[index].playerId : null;
        System.Action<string> chosen = _onChosen;
        _choices = null;
        _onChosen = null;
        if (guestModeButton != null) guestModeButton.SetActive(true);
        chosen?.Invoke(playerId);
        SetupUI();
        FocusPlayer(playerId);
    }

    /// <summary>Focus a Player's slot, or the first slot.</summary>
    public void FocusPlayer(string playerId)
    {
        GameObject target = buttonList.Find(b => b != null && b.GetComponent<ProfileButton>() != null &&
                                                 b.GetComponent<ProfileButton>().clientId == playerId);
        Focus(target != null ? target : (buttonList.Count > 0 ? buttonList[0] : null));
    }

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

    private void Focus(GameObject target)
    {
        if (target == null) return;
        if (GameManager.currentButton != null)
            GameManager.currentButton.GetComponent<BaseButton>()?.DeHighlighted();
        GameManager.currentButton = target;
        if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(target);
        target.GetComponent<BaseButton>()?.Highlighted();
        if (!InputProfile.isTutorialMove) Narration.SpeakCurrentButton();
    }

    /// <summary>Return here from the login panel and focus the first Player.</summary>
    public void ShowFromLoginPanel()
    {
        UIContainer from = LoginPanel != null ? LoginPanel.GetComponent<UIContainer>() : null;
        UIContainer to = ButtonParent != null ? ButtonParent.GetComponent<UIContainer>() : null;
        if (from == null || to == null) return;
        from.GoInvisibleAndShowNext(to);
        SetupUI();
        if (buttonList.Count == 0) return;
        // Going to the login panel counted a step; coming back undoes it.
        TutorialManager tutorial = BackgroundPanel != null ? BackgroundPanel.GetComponent<TutorialManager>() : null;
        if (tutorial != null && tutorial.progressBar != null)
            tutorial.SetCurrentStep(tutorial.progressBar.currentStep - 1);
        Focus(buttonList[0]);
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

      
        if (guestModeButton != null && guestModeButton.activeSelf)
        {
            BaseButton guestBaseButton = guestModeButton.GetComponent<BaseButton>();

        
            guestBaseButton.NextButton = buttonList[0];

        
            buttonList[0].GetComponent<BaseButton>().LastButton = guestModeButton;

           
            buttonList[buttonCount - 1].GetComponent<BaseButton>().NextButton = guestModeButton;

         
            guestBaseButton.LastButton = buttonList[buttonCount - 1];
        }
    }

    
}
