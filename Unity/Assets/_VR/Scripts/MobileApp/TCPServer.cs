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

}

[Serializable]

public class TCPServer : MonoBehaviour
{
    public static TCPServer Instance;
    public GameObject webrtc_stream;
    private bool _needKeyboard = false;
    public bool needKeyboard = false;
    private bool _isEditingAAC = false;
    public bool isEditingAAC = false;
    public TMP_InputField inputField; // for testing purpose 
    public int port = 8052;
    public List<string> Games = new List<string> { "Overwatch", "Valorant", "GTA5" };
    public List<GameControls> controls = new List<GameControls>
    {
        new GameControls { Keys = new List<string> { "OW_Jump", "OW_Sprint" } },
        new GameControls { Keys = new List<string> { "Val_Jump", "Val_Fire", "Val_Aim" } },
        new GameControls { Keys = new List<string> { "GTA_Rob" } }
    };
    public string CurrentPlaying = "Valorant";
   // public List<string> Profiles;
    public string CurrentProfiles;
    public List<string> TodoList = new List<string> { "I want to Eat Burger", "I need to use restroom", "Hows your day?" };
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
    public int timer;

    private StringBuilder messageBuilder = new StringBuilder();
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
        if (Instance == this)
        {
            Instance = null;
        }
    }

    void Start()
    {
       
        mainThreadContext = SynchronizationContext.Current;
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

        if (_isEditingAAC != isEditingAAC)
        {
            if (!_isEditingAAC)
            {
                SendEditingTodoListTask("Editing to do list...");
            }
            _isEditingAAC = isEditingAAC;
        }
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
                    if (command.command == "hello")
                    {
                        heldUntilVerified.Clear();
                        mainThreadContext.Post(_ => StartCoroutine(VerifyClient(command.ticket)), null);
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
                    HandlePause();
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
    private void HandlePause()
    {
        Debug.Log("Pausing game.");
        // Implement the handling logic for pausing the game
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
            // Cloudy Garden's names for confirm and next: the cloud's SelectItem
            // makes rain and its GoNext starts or stops it.
            case "Rain":
                if (GameplayInput.Instance != null)
                {
                    GameplayInput.Instance.InjectConfirm();
                }
                break;
            case "Start/Pause Cloud":
                if (GameplayInput.Instance != null)
                {
                    GameplayInput.Instance.InjectMoveNext();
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
                Controls = controls,
                CurrentPlaying = CurrentPlaying,
                Profiles = AccountManager.instance.AccountsToString(AccountManager.instance.savedAccounts),
                CurrentProfiles = AccountManager.instance.GetCurrentAccount().displayName,
                NeedKeyboard = _needKeyboard,
                Timer = timer,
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

    public void SendTodoListTask(string s)
    {
        try
        {
            MessageData messageData = new MessageData
            {
                MessageType = "AddTodoListTask",
                Value = s,
            };
            SendMessage(messageData);
        }
        catch (Exception ex)
        {
            Debug.Log("Error sending SendTodoListTask: " + ex.Message);
        }

    }

    public void SendEditingTodoListTask(string s)
    {
        try
        {
            MessageData messageData = new MessageData
            {
                MessageType = "EditingTodoListTask",
                Value = s,
            };
            SendMessage(messageData);
        }
        catch (Exception ex)
        {
            Debug.Log("Error sending SendEditingTodoListTask: " + ex.Message);
        }

    }


    public void SendMessage(MessageData messageData)
    {
        if (clientVerified && connectedTcpClient != null && networkStream != null && networkStream.CanWrite)
        {
            string jsonData = JsonUtility.ToJson(messageData);
            byte[] messageBytes = Encoding.UTF8.GetBytes(jsonData);
            int messageLength = messageBytes.Length;

            // Convert the length to a 4-byte array in big-endian order
            byte[] lengthBytes = BitConverter.GetBytes(IPAddress.HostToNetworkOrder(messageLength));

            // Send the length and the message
            networkStream.Write(lengthBytes, 0, lengthBytes.Length);
            networkStream.Write(messageBytes, 0, messageBytes.Length);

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
