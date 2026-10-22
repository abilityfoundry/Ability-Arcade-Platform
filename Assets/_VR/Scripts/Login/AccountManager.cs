#if !UNITY_WEBGL || UNITY_EDITOR
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>Shows only Players returned by this headset's device credential.</summary>
public class AccountManager : MonoBehaviour
{
    public static AccountManager instance;
    public UserAccount currentAccount;
    public List<UserAccount> savedAccounts = new List<UserAccount>();
    private bool _guestChosen;
    private const string LastPlayerKey = "AbilityArcade.LastPlayerId";

    /// <summary>The Player who last played on this headset; their icon is focused first.</summary>
    public static string LastPlayerId
    {
        get { return PlayerPrefs.GetString(LastPlayerKey, ""); }
        private set
        {
            PlayerPrefs.SetString(LastPlayerKey, value ?? "");
            PlayerPrefs.Save();
        }
    }
    private DeviceAuthClient _subscribedClient;

    private void Awake()
    {
        if (instance != null && instance != this) { Destroy(this); return; }
        instance = this;
        DontDestroyOnLoad(gameObject);
    }

    private void OnEnable()
    {
        SceneManager.sceneLoaded += OnSceneLoaded;
        SubscribeToDevice();
    }

    private void Start()
    {
        // DeviceAuthClient may wake after this object; without the list events a
        // Player-paired headset would never select its Player on launch.
        SubscribeToDevice();
        RefreshPlayers();
    }

    private void SubscribeToDevice()
    {
        DeviceAuthClient client = DeviceAuthClient.Instance;
        if (client == null || client == _subscribedClient) return;
        UnsubscribeFromDevice();
        client.PlayersChanged += RefreshPlayers;
        _subscribedClient = client;
    }

    private void UnsubscribeFromDevice()
    {
        if (_subscribedClient != null) _subscribedClient.PlayersChanged -= RefreshPlayers;
        _subscribedClient = null;
    }

    private void OnDisable()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        UnsubscribeFromDevice();
    }

    private void OnDestroy()
    {
        if (instance == this) instance = null;
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        SubscribeToDevice();
        TrySetupAccountSelector();
    }

    public void RefreshPlayers()
    {
        savedAccounts.Clear();
        if (DeviceAuthClient.Instance != null)
            savedAccounts.AddRange(DeviceAuthClient.Instance.Players);
        currentAccount = GetCurrentAccount();
        TrySetupAccountSelector();
        AutoSelectOwner(null);
    }

    /// <summary>
    /// A Player-paired headset can only ever act as that Player (the API refuses
    /// any other), so it never asks who is playing. Guest stays available.
    /// </summary>
    public void AutoSelectOwner(Action<bool> completed)
    {
        DeviceAuthClient client = DeviceAuthClient.Instance;
        if (client == null || !client.IsPlayerOwned || savedAccounts.Count != 1 || _guestChosen)
        {
            completed?.Invoke(false);
            return;
        }
        SelectAndShow(0, completed, false);
    }

    /// <summary>The Player who just approved a new link on the website is the one playing.</summary>
    public void SelectLinkedPlayer(string playerId, Action<bool> completed)
    {
        SelectAndShow(savedAccounts.FindIndex(a => a.playerId == playerId), completed, true);
    }

    private void SelectAndShow(int index, Action<bool> completed, bool chosenByPerson)
    {
        if (index < 0 || index >= savedAccounts.Count)
        {
            completed?.Invoke(false);
            return;
        }
        UserAccount account = savedAccounts[index];
        SwitchAccount(index, success =>
        {
            if (success) ShowAsCurrentPlayer(account);
            completed?.Invoke(success);
        }, chosenByPerson);
    }

    /// <summary>Guest play must never save to a Player selected earlier.</summary>
    public void ChooseGuest()
    {
        _guestChosen = true;
        DeviceAuthClient.Instance?.ClearPlayer();
        currentAccount = new UserAccount();
        GameManager.isGuestMode = true;
        UserProfileManager.instance?.UpdateAllUIElements();
    }

    private void ShowAsCurrentPlayer(UserAccount account)
    {
        GameManager.isGuestMode = false;
        GameManager.currentClientName = !string.IsNullOrEmpty(account.displayName)
            ? account.displayName
            : XogoCopy.Get(XogoCopy.Key.User);
        GameManager.currentClientSprite = null;
        UserProfileManager.instance?.UpdateAllUIElements();
        ClientAvatarDisplay.instance?.LoadClientAvatarSprite(account.playerId, sprite =>
        {
            if (GameManager.isGuestMode || DeviceAuthClient.Instance == null ||
                DeviceAuthClient.Instance.SelectedPlayerId != account.playerId) return;
            GameManager.currentClientSprite = sprite;
            UserProfileManager.instance?.UpdateAllUIElements();
        });
    }

    private static void TrySetupAccountSelector()
    {
        AccountSelector[] found = FindObjectsOfType<AccountSelector>(true);
        foreach (AccountSelector selector in found)
        {
            if (selector == null || !selector.gameObject.scene.IsValid() || !selector.gameObject.scene.isLoaded)
                continue;
            if (ClientAvatarDisplay.instance != null) ClientAvatarDisplay.instance.accountSelector = selector;
            selector.SetupUI();
            break;
        }
    }

    public UserAccount GetCurrentAccount()
    {
        string playerId = DeviceAuthClient.Instance != null ? DeviceAuthClient.Instance.SelectedPlayerId : "";
        return savedAccounts.Find(account => account.playerId == playerId) ?? new UserAccount();
    }

    public void SwitchAccount(int index) { SwitchAccount(index, null); }

    public void SwitchAccount(int index, Action<bool> completed)
    {
        SwitchAccount(index, completed, true);
    }

    private void SwitchAccount(int index, Action<bool> completed, bool chosenByPerson)
    {
        if (chosenByPerson) _guestChosen = false;
        if (index < 0 || index >= savedAccounts.Count || DeviceAuthClient.Instance == null)
        {
            completed?.Invoke(false);
            return;
        }
        UserAccount account = savedAccounts[index];
        DeviceAuthClient.Instance.SelectPlayer(account.playerId, success =>
        {
            if (success)
            {
                currentAccount = account;
                LastPlayerId = account.playerId;
            }
            completed?.Invoke(success);
        });
    }

    // Older local-controller messages used an email. The headset now receives
    // only server-authorized player IDs and display names; no email lookup or
    // account switching by Firebase UID is possible here.
    public void SwitchAccountByEmail(string value, Action<bool> completed = null)
    {
        int index = savedAccounts.FindIndex(a => a.playerId == value);
        if (index < 0)
        {
            // The legacy LAN UI sends a display name. Accept it only if it
            // identifies exactly one server-authorized Player on this headset.
            index = savedAccounts.FindIndex(a => a.displayName == value);
            if (index < 0 || savedAccounts.FindLastIndex(a => a.displayName == value) != index)
            {
                completed?.Invoke(false);
                return;
            }
        }
        SwitchAccount(index, completed);
    }

    public List<string> AccountsToString(List<UserAccount> accounts)
    {
        var names = new List<string>();
        if (accounts != null)
            foreach (UserAccount account in accounts)
                names.Add(!string.IsNullOrEmpty(account.displayName) ? account.displayName : account.playerId);
        return names;
    }
}
#endif
