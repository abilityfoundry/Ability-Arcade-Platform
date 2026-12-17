#if !UNITY_WEBGL || UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using TMPro;
using Unity.VisualScripting;
using Unity.WebRTC;
using UnityEngine;
//using static UnityEditor.ShaderGraph.Internal.KeywordDependentCollection;
using static InputProfile;
[Serializable]
public class Command
{
    public string command;
    public string text;
    public string game_id;
    public string profile_name;
    public string game;
    public string control;
    public string sdp;
    public string candidate;
    public string ticket;
    // Local pairing (LocalPairings): the app install, and its answer to a nonce.
    public string appId;
    public string pairingId;
    public string proof;
    // aac_ack: the AAC request the app has stored.
    public string taskId;

}

[Serializable]

public class TCPServer : MonoBehaviour
{
    public static TCPServer Instance;
    public GameObject webrtc_stream;
    private bool _needKeyboard = false;
    public bool needKeyboard = false;
    public TMP_InputField inputField; // for testing purpose 
    public int port = 8052;
    public List<string> Games = new List<string> { "Overwatch", "Valorant", "GTA5" };
    // The app's buttons for what is on screen, worked out on the main thread
    // each frame and sent when they change (see CurrentRemoteControls).
    private List<RemoteControl> currentControls = new List<RemoteControl>();
    private string currentControlsSignature = "";
    private bool canSwitchGame = true;
    private float nextControlsCheck;
    public string CurrentPlaying = "Valorant";
   // public List<string> Profiles;
    public string CurrentProfiles;
    private TcpListener tcpListener;
    private Thread tcpListenerThread;
    private TcpClient connectedTcpClient;

    // The connected app may send commands, and is sent anything, only after the
    // server has confirmed its ticket for the Player this headset plays as.
    private volatile bool clientVerified;

    // Commands that arrive while the ticket is being checked, run once it passes.
    private readonly List<string> heldUntilVerified = new List<string>();
    private NetworkStream networkStream;
    private SynchronizationContext mainThreadContext;
    public string userVal;

    private StringBuilder messageBuilder = new StringBuilder();

    // Local pairing: lets an app that came in once with a server ticket come
    // back in without the server.
    private LocalPairings pairings;
    private string connectedAppId = "";
    private string pendingPairingId = "";
    private string pendingNonce = "";

    // AAC requests sent to the app, waiting for its aac_ack.
    private readonly Dictionary<string, Action> aacAcks = new Dictionary<string, Action>();

    /// <summary>An app is connected and let in, so local messages reach it.</summary>
    public bool HasVerifiedApp => clientVerified && connectedTcpClient != null;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);
    }

    private void OnDestroy()
    {
        if (DeviceAuthClient.Instance != null)
        {
            DeviceAuthClient.Instance.PlayersChanged -= ForgetUnlinkedPairings;
        }
        if (Instance == this)
        {
            Instance = null;
        }
    }

    /// <summary>A pairing holds only while this headset may still play as its Player.</summary>
    private void ForgetUnlinkedPairings()
    {
        DeviceAuthClient auth = DeviceAuthClient.Instance;
        if (auth == null || pairings == null)
        {
            return;
        }
        var ids = new HashSet<string>();
        foreach (UserAccount player in auth.Players)
        {
            ids.Add(player.playerId);
        }
        pairings.KeepOnly(ids);
    }

    void Start()
    {
       
        mainThreadContext = SynchronizationContext.Current;
        pairings = new LocalPairings(Application.persistentDataPath);
        if (DeviceAuthClient.Instance != null)
        {
            DeviceAuthClient.Instance.PlayersChanged += ForgetUnlinkedPairings;
        }
        tcpListenerThread = new Thread(new ThreadStart(ListenForIncomingRequests));
        tcpListenerThread.IsBackground = true;
        tcpListenerThread.Start();
    }

    void Update()
    {
       

        if (_needKeyboard != needKeyboard)
        {
            _needKeyboard = needKeyboard;
            SendGameData();
        }

        RefreshRemoteControls();
    }

    // Sends the app its buttons again when what is on screen changes them.
    private void RefreshRemoteControls()
    {
        // A few times a second is quick enough for the app and keeps the
        // garbage down on the headset.
        if (Time.unscaledTime < nextControlsCheck)
        {
            return;
        }
        nextControlsCheck = Time.unscaledTime + 0.2f;
        List<RemoteControl> controlsNow = CurrentRemoteControls();
        bool canSwitchNow = CanSwitchGame();
        string signature = canSwitchNow + "|" + string.Join(",", controlsNow.ConvertAll(c => c.Key + "=" + c.Label));
        if (signature != currentControlsSignature)
        {
            currentControlsSignature = signature;
            currentControls = controlsNow;
            canSwitchGame = canSwitchNow;
            SendGameData();
        }
    }

    // Leaving calibration unfinished would leave the player with no controls.
    private static bool CanSwitchGame() =>
        InputProfile.IsCalibrated || BindingCalibrator.Instance == null;

    /// <summary>
    /// The buttons the app should show now. Calibration has none: the player
    /// binds their own button there. A game may name its own (see
    /// MiniGameSession.RemoteControls); otherwise one-tap play has Hit and
    /// everything else Last, Next, Select.
    /// </summary>
    private static List<RemoteControl> CurrentRemoteControls()
    {
        if (BindingCalibrator.Instance != null)
        {
            return new List<RemoteControl>();
        }

        List<RemoteControl> fromGame = MiniGameSession.Active != null ? MiniGameSession.Active.RemoteControls() : null;
        if (fromGame != null)
        {
            return fromGame;
        }

        if (currentGameInputMode == GameInputMode.OneTap)
        {
            return new List<RemoteControl> { new RemoteControl("Hit") };
        }

        return new List<RemoteControl>
        {
            new RemoteControl("Last"),
            new RemoteControl("Next"),
            new RemoteControl("Select"),
        };
    }

    private void ListenForIncomingRequests()
    {
        tcpListener = new TcpListener(IPAddress.Any, port);
        tcpListener.Start();
        Debug.Log("Server is listening on port " + port);

        while (true)
        {
            using (connectedTcpClient = tcpListener.AcceptTcpClient())
            {
                clientVerified = false;
                lock (heldUntilVerified)
                {
                    heldUntilVerified.Clear();
                }
                mainThreadContext.Post(_ => ResetConnectionState(), null);
                networkStream = connectedTcpClient.GetStream();
                Debug.Log("Client connected. Waiting for its remote ticket.");
                try
                {

                byte[] bytes = new byte[9024];
                int length;

                // Loop to handle incoming messages
                while (true)
                {
                    if (!connectedTcpClient.Connected)
                    {
                        Debug.Log("Client disconnected.");
                        break;
                    }

                    if ((length = networkStream.Read(bytes, 0, bytes.Length)) != 0)
                    {
                        var incomingData = new byte[length];
                        Array.Copy(bytes, 0, incomingData, 0, length);
                        string clientMessage = Encoding.ASCII.GetString(incomingData);
                        Debug.Log("Server Received message: " + clientMessage);

                        // Append incoming data to the message builder
                        messageBuilder.Append(clientMessage);

                        // Split messages by delimiter '\n'
                        string[] messages = messageBuilder.ToString().Split('\n');
                        messageBuilder.Clear(); // Clear the builder

                        for (int i = 0; i < messages.Length - 1; i++)
                        {
                            string completeMessage = messages[i].Trim();
                            if (!string.IsNullOrEmpty(completeMessage))
                            {
                                // Handle the complete message
                                HandleIncomingMessage(completeMessage);
                            }
                        }

                        // Keep the last (possibly incomplete) part in the builder
                        messageBuilder.Append(messages[messages.Length - 1]);
                    }
                    else
                    {
                        Debug.Log("No data received; client may have disconnected.");
                        break;
                    }
                }
                }
                catch (Exception ex) when (ex is System.IO.IOException || ex is ObjectDisposedException || ex is SocketException)
                {
                    // A dropped app, or one this headset turned away, must not stop the listener.
                    Debug.Log("Client connection ended: " + ex.Message);
                }
                clientVerified = false;
            }
        }
    }

#if UNITY_EDITOR
    private const string LocalRemoteTestTicket = "local-remote-test";
#endif

    private System.Collections.IEnumerator VerifyClient(string ticket)
    {
        bool accepted = false;
        DeviceAuthClient auth = DeviceAuthClient.Instance;
#if UNITY_EDITOR
        // The companion app's local test build, against the game in the editor
        // on the same Mac. Headset builds never accept it.
        if (ticket == LocalRemoteTestTicket)
        {
            accepted = true;
        }
        else
#endif
        if (auth != null && !string.IsNullOrEmpty(ticket))
        {
            yield return auth.VerifyRemoteTicket(ticket, ok => accepted = ok);
        }
        if (!accepted)
        {
            lock (heldUntilVerified)
            {
                heldUntilVerified.Clear();
            }
            Debug.LogWarning("Remote: the app's ticket was not accepted; closing its connection.");
            try { connectedTcpClient?.Close(); } catch (Exception) { }
            yield break;
        }
        AcceptClient();
        IssuePairing();
    }

    private void ResetConnectionState()
    {
        connectedAppId = "";
        pendingPairingId = "";
        pendingNonce = "";
        aacAcks.Clear();
    }

    /// <summary>
    /// Gives the app, let in with a server ticket, a pairing key for this
    /// Player, so it can come back in locally when the server is out of reach.
    /// </summary>
    private void IssuePairing()
    {
        string playerId = DeviceAuthClient.Instance != null ? DeviceAuthClient.Instance.SelectedPlayerId : "";
        if (pairings == null || string.IsNullOrEmpty(playerId) || string.IsNullOrEmpty(connectedAppId))
        {
            return;
        }
        (string pairingId, string key) = pairings.Issue(playerId, connectedAppId);
        SendMessage(new MessageData
        {
            MessageType = "Pairing",
            Value = JsonUtility.ToJson(new PairingMessage { pairingId = pairingId, key = key, playerId = playerId })
        });
    }

    /// <summary>An app with no server ticket names its pairing: send it a nonce to answer.</summary>
    private void ChallengePairing(string pairingId)
    {
        pendingPairingId = pairingId ?? "";
        pendingNonce = LocalPairings.NewNonce();
        SendChallenge(pendingNonce);
    }

    private void CheckPairingProof(string pairingId, string proof)
    {
        string playerId = DeviceAuthClient.Instance != null ? DeviceAuthClient.Instance.SelectedPlayerId : "";
        bool accepted = pairings != null && !string.IsNullOrEmpty(pendingNonce) && pairingId == pendingPairingId &&
                        pairings.Verify(pairingId, pendingNonce, proof, playerId);
        pendingNonce = "";
        pendingPairingId = "";
        if (!accepted)
        {
            lock (heldUntilVerified)
            {
                heldUntilVerified.Clear();
            }
            Debug.LogWarning("Remote: the app's local pairing was not accepted; closing its connection.");
            try { connectedTcpClient?.Close(); } catch (Exception) { }
            return;
        }
        Debug.Log("Remote: app let in by its local pairing.");
        AcceptClient();
    }

    private void AcceptClient()
    {
        clientVerified = true;
        Debug.Log("Remote: app verified. Sending game data.");
        SendGameData();
        string[] held;
        lock (heldUntilVerified)
        {
            held = heldUntilVerified.ToArray();
            heldUntilVerified.Clear();
        }
        foreach (string message in held)
        {
            HandleIncomingMessage(message);
        }
    }

    private void HandleIncomingMessage(string message)
    {
        try
        {
            Command command = JsonUtility.FromJson<Command>(message);

            if (!clientVerified)
            {
                lock (heldUntilVerified)
                {
                    if (command.command == "hello" && !string.IsNullOrEmpty(command.ticket))
                    {
                        heldUntilVerified.Clear();
                        string appId = command.appId ?? "";
                        mainThreadContext.Post(_ =>
                        {
                            connectedAppId = appId;
                            StartCoroutine(VerifyClient(command.ticket));
                        }, null);
                    }
                    else if (command.command == "hello" && !string.IsNullOrEmpty(command.pairingId))
                    {
                        heldUntilVerified.Clear();
                        mainThreadContext.Post(_ => ChallengePairing(command.pairingId), null);
                    }
                    else if (command.command == "pair_proof")
                    {
                        mainThreadContext.Post(_ => CheckPairingProof(command.pairingId, command.proof), null);
                    }
                    else if (heldUntilVerified.Count < 32)
                    {
                        heldUntilVerified.Add(message);
                    }
                }
                return;
            }

            switch (command.command)
            {
                case "start_rtc":
                    mainThreadContext.Post(_ =>
                    {
                        Debug.Log("start rtc offer");
                        webrtc_stream.GetComponent<WebRTCStreamer>().StartOfferProcess();
                    }, null);
                    break;
                case "answer":
                    Debug.Log("recevied answer:" + command.sdp);
                    mainThreadContext.Post(_ => HandleSDPAnswer(command.sdp), null);
                    break;
                case "candidate":
                    Debug.Log("recevied candidate, handle candidat:" + command.candidate);
                    mainThreadContext.Post(_ => HandleIceCandidate(command.candidate), null);
                    break;
                case "keyboard_input":
                    UnityMainThreadDispatcher.ExecuteOnMainThread(() => HandleKeyboardInput(command.text)); break;
                    
                case "switch_game":
                    UnityMainThreadDispatcher.ExecuteOnMainThread(() => HandleGameSwitch(command.game_id)); break;


                case "switch_profile":
                    HandleProfileSwitch(command.profile_name);
                    break;
                case "override_profile":
                    HandleOverrideProfile();
                    break;
                case "recalibrate":
                    HandleRecalibrate();
                    break;
                case "create_profile":
                    //HandleProfileCreate(command.profile_name);
                    break;
                case "pause_game":
                    UnityMainThreadDispatcher.ExecuteOnMainThread(HandlePause);
                    break;
                case "recenter_game":
                    UnityMainThreadDispatcher.ExecuteOnMainThread(HandleRecenter);
                    break;
                case "exit_game":
                    UnityMainThreadDispatcher.ExecuteOnMainThread(HandleExit);
                    break;
                case "submit_email":
                    UnityMainThreadDispatcher.ExecuteOnMainThread(() => LoginRequestHandler.Instance.OnXogoKeyboardSendEmail()) ; break;// handle submit 
                    
                case "control_action":
                    UnityMainThreadDispatcher.ExecuteOnMainThread(() => HandleControlAction(command.game, command.control)); break;
                case "aac_ack":
                    mainThreadContext.Post(_ => HandleAacAck(command.taskId), null);
                    break;
                default:
                    Debug.LogWarning("Unknown command: " + command.command);
                    break;
            }
        }
        catch (Exception ex)
        {
            Debug.Log("Error handling incoming message: " + ex.Message);
        }
    }

    private void HandleSDPAnswer(string sdp)
    {
        WebRTCStreamer streamer = FindObjectOfType<WebRTCStreamer>();
        if (streamer != null)
        {
            Debug.Log("handle HandleSDPAnswer" + sdp);
            streamer.SetRemoteDescription(sdp, RTCSdpType.Answer);
        }
        else
        {
            Debug.LogWarning("WebRTCStreamer instance not found!");
        }
    }

    private void HandleIceCandidate(string candidateJson)
    {
        RTCIceCandidateInit candidate = JsonUtility.FromJson<RTCIceCandidateInit>(candidateJson);
        WebRTCStreamer streamer = FindObjectOfType<WebRTCStreamer>();
        if (streamer != null)
        {
            streamer.AddIceCandidate(candidate);
        }
        else
        {
            Debug.LogWarning("WebRTCStreamer instance not found!");
        }
    }

    private void HandleKeyboardInput(string text)
    {
        Debug.Log("Keyboard Input: " + text);
        userVal = text;
        inputField.text = userVal;

        // Force TextMeshPro InputField to refresh
        inputField.ForceLabelUpdate();
        inputField.onValueChanged.Invoke(inputField.text); // This will simulate a user change event
    }


    private void HandleGameSwitch(string gameId)
    {
        Debug.Log("Switching to game: " + gameId);
        if (!CanSwitchGame())
        {
            Debug.Log("Remote: not switching before the player has calibrated.");
            SendGameData();
            return;
        }

        SceneTransationManager.Instance.LoadSceneByName(gameId);
        CurrentPlaying = gameId;
        SendGameData();
    }

    private void HandleProfileSwitch(string playerIdOrName)
    {
        if (AccountManager.instance == null) return;
        AccountManager.instance.SwitchAccountByEmail(playerIdOrName, success =>
        {
            if (!success) return;
            UserAccount selected = AccountManager.instance.GetCurrentAccount();
            CurrentProfiles = selected.displayName;
            GameManager.isGuestMode = false;
            GameManager.UpdateCurrentUser(selected.playerId, selected.displayName, null);
            SendGameData();
        });
    }

    private void HandleOverrideProfile()
    {
        Debug.Log("Overriding current profile.");
        // Implement the handling logic for overriding the profile
    }

    private void HandleRecalibrate()
    {
        Debug.Log("Recalibrating.");
        // Implement the handling logic for recalibrating
    }

 /*   private void HandleProfileCreate(string profileName)
    {
        Debug.Log("Creating profile: " + profileName);
        // Implement the handling logic for creating a new profile
        if (!Profiles.Contains(profileName))
        {
            Profiles.Add(profileName);
        }
        SendGameData();
    }
 */
    // Opens or closes the loaded game's own pause menu; outside a game, or in a
    // game without one, nothing happens.
    private void HandlePause()
    {
        if (MiniGameSession.Active != null)
        {
            MiniGameSession.Active.TogglePauseMenu();
        }
    }

    // The same recenter as the in-game Recenter button.
    private void HandleRecenter()
    {
        UIButton.RecenterOrigin(FindAnyObjectByType<Unity.XR.CoreUtils.XROrigin>());
    }

    // The loaded game's own Quit; outside a game there is nothing to leave.
    private void HandleExit()
    {
        if (MiniGameSession.Active != null)
        {
            MiniGameSession.Active.QuitToMainMenu();
        }
    }

    private void HandleControlAction(string game, string control)
    {

        // Implement the handling logic for control actions
        switch (control)
        {
            case "Last":
                Debug.Log("Remote: previous");
                if (GameplayInput.Instance != null)
                {
                    GameplayInput.Instance.InjectMovePrevious();
                }
                break;
            case "Next":
                Debug.Log("Remote: next");
                if (GameplayInput.Instance != null)
                {
                    GameplayInput.Instance.InjectMoveNext();
                }
                break;
            case "Select":
                Debug.Log("Remote: confirm");
                if (currentGameInputMode==GameInputMode.OneTap)
                {
                    return;
                }
                if (GameplayInput.Instance != null)
                {
                    GameplayInput.Instance.InjectConfirm();
                }
                break;
            case "Hit":
                if (currentGameInputMode == GameInputMode.OneTap)
                {
                    GameManager.currentButton.GetComponent<MusicButton>().AnimateButtonDown();
                    if (GameplayInput.Instance != null)
                    {
                        GameplayInput.Instance.InjectPrimaryPress();
                    }
                    GameManager.currentButton.GetComponent<MusicButton>().AnimateButtonUp();
                }
                break;
            default:
                Debug.LogWarning("Unknown control: " + control);
                break;
        }
        Debug.Log("Control action in game " + game + ": " + control);
    }

    public void SendSDPOffer(string sdp)
    {
        if (connectedTcpClient != null && networkStream != null && networkStream.CanWrite)
        {
            var offerMessage = new MessageData
            {
                MessageType = "Offer",
                Value = sdp
            };

            SendMessage(offerMessage);
        }
        else
        {
            Debug.LogWarning("No client connected or network stream is not writable.");
        }
    }
    public void SendCandidate(string candidate)
    {
        if (connectedTcpClient != null && networkStream != null && networkStream.CanWrite)
        {
            var candidateMessage = new MessageData
            {
                MessageType = "Candidate",
                Value = candidate
            };

            SendMessage(candidateMessage);
        }
        else
        {
            Debug.LogWarning("No client connected or network stream is not writable.");
        }
    }

    public void SendGameData()
    {
        try
        {
            int currentTimerInSeconds = Mathf.FloorToInt(SceneTimer.Instance.timer);
            GameData gameData = new GameData
            {
                Games = Games,
                CurrentControls = currentControls,
                CanSwitchGame = canSwitchGame,
                CurrentPlaying = CurrentPlaying,
                Profiles = AccountManager.instance.AccountsToString(AccountManager.instance.savedAccounts),
                CurrentProfiles = AccountManager.instance.GetCurrentAccount().displayName,
                NeedKeyboard = _needKeyboard,
                Timer = currentTimerInSeconds,
            };
            MessageData messageData = new MessageData
            {
                MessageType = "GameData",
                GameData = gameData,
            };
            SendMessage(messageData);
        }
        catch (Exception ex)
        {
            Debug.Log("Error sending game data: " + ex.Message);
        }

    }

    /// <summary>
    /// Sends an AAC request to the connected app. <paramref name="acked"/> runs
    /// on the main thread once the app says it has stored it.
    /// </summary>
    public bool SendAacRequest(LocalAacRequest request, Action acked)
    {
        if (!HasVerifiedApp || request == null || string.IsNullOrEmpty(request.taskId))
        {
            return false;
        }
        aacAcks[request.taskId] = acked;
        try
        {
            SendMessage(new MessageData { MessageType = "AacRequest", Value = JsonUtility.ToJson(request) });
            return true;
        }
        catch (Exception e)
        {
            aacAcks.Remove(request.taskId);
            Debug.LogWarning("Remote: could not send the AAC request locally: " + e.Message);
            return false;
        }
    }

    /// <summary>Stops waiting for an AAC request's ack.</summary>
    public void ForgetAacRequest(string taskId)
    {
        if (!string.IsNullOrEmpty(taskId))
        {
            aacAcks.Remove(taskId);
        }
    }

    private void HandleAacAck(string taskId)
    {
        if (string.IsNullOrEmpty(taskId) || !aacAcks.TryGetValue(taskId, out Action acked))
        {
            return;
        }
        aacAcks.Remove(taskId);
        acked?.Invoke();
    }

    /// <summary>The nonce goes before the app is let in, so it can't wait for SendMessage's check.</summary>
    private void SendChallenge(string nonce)
    {
        if (connectedTcpClient == null || networkStream == null || !networkStream.CanWrite)
        {
            return;
        }
        WriteFrame(JsonUtility.ToJson(new MessageData { MessageType = "PairingChallenge", Value = nonce }));
    }

    private void WriteFrame(string jsonData)
    {
        byte[] messageBytes = Encoding.UTF8.GetBytes(jsonData);
        byte[] lengthBytes = BitConverter.GetBytes(IPAddress.HostToNetworkOrder(messageBytes.Length));
        networkStream.Write(lengthBytes, 0, lengthBytes.Length);
        networkStream.Write(messageBytes, 0, messageBytes.Length);
    }

    public void SendMessage(MessageData messageData)
    {
        if (clientVerified && connectedTcpClient != null && networkStream != null && networkStream.CanWrite)
        {
            string jsonData = JsonUtility.ToJson(messageData);
            // 4-byte big-endian length, then the message.
            WriteFrame(jsonData);

            Debug.Log("Sent message to client: " + jsonData);
        }
    }



    public void SendResponse(string message)
    {
        if (clientVerified && networkStream != null && networkStream.CanWrite)
        {
            byte[] serverMessageAsByteArray = Encoding.ASCII.GetBytes(message);
            networkStream.Write(serverMessageAsByteArray, 0, serverMessageAsByteArray.Length);
            Debug.Log("Server sent message to client: " + message);
        }
    }

    void OnApplicationQuit()
    {
        if (tcpListener != null)
        {
            tcpListener.Stop();
        }
        if (tcpListenerThread != null)
        {
            tcpListenerThread.Abort();
        }
        if (networkStream != null)
        {
            networkStream.Close();
        }
        if (connectedTcpClient != null)
        {
            connectedTcpClient.Close();
        }
    }
}
#endif
