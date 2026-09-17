#if !UNITY_WEBGL || UNITY_EDITOR
using UnityEngine;
using Unity.WebRTC;
using System.Collections;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

public class WebRTCStreamer : MonoBehaviour
{
    public static WebRTCStreamer Instance;
    [SerializeField] public Camera CaptureCamera;
  //  [SerializeField] private RawImage sourceImage;
    [SerializeField] public bool startOfferProcess = false;
    [SerializeField] private bool sendMessageViaDataChannel = false;

    private RTCPeerConnection _peerConnection;
    private MediaStream videoStream;
    private VideoStreamTrack videoStreamTrack;
    private RTCDataChannel _dataChannel;
    private bool _offerStarted = false;
    private bool _webrtcConnected = false; // Flag to track WebRTC connection status

    void Awake()
    {
        if (Instance != null)
        {
            Destroy(gameObject);
            return;

        }
        Instance = this;
        DontDestroyOnLoad(gameObject);
    }

    void OnEnable()
    {
        // Unsubscribe before subscribing to avoid multiple subscriptions
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
    }


    void OnDisable()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    void Start()
    {
        StartCoroutine(WebRTC.Update());
    }

    void Update()
    {
        if (startOfferProcess && !_offerStarted)
        {
            StartOffer();
        }

        if (sendMessageViaDataChannel && _dataChannel != null && _dataChannel.ReadyState == RTCDataChannelState.Open)
        {
            SendMessageViaDataChannel();
        }
    }

    private void StartOffer()
    {
        _offerStarted = true;
        if (CaptureCamera != null)
        {
            StartCoroutine(CreateOffer());
            _webrtcConnected = true;
        }
        else
        {
            Debug.LogError("CaptureCamera is not assigned.");
        }
    }

    private void SendMessageViaDataChannel()
    {
        _dataChannel.Send("Hello from Unity!");
        Debug.Log("Sent data channel message");
        sendMessageViaDataChannel = false;
    }


    private IEnumerator CreateOffer()
    {
        TCPServer tcpServer = FindObjectOfType<TCPServer>();
        RTCConfiguration config = new RTCConfiguration
        {
            iceServers = new[]
            {
                new RTCIceServer {urls = new[] {"stun:stun.l.google.com:19302"}}
            }
        };
        _peerConnection = new RTCPeerConnection(ref config);

        _peerConnection.OnIceCandidate = candidate =>
        {
            Debug.Log("ICE candidate generated: " + candidate.Candidate);
            var candidateInit = new RTCIceCandidateInit
            {
                candidate = candidate.Candidate,
                sdpMid = candidate.SdpMid,
                sdpMLineIndex = candidate.SdpMLineIndex
            };
            if (tcpServer != null)
            {
                tcpServer.SendCandidate(JsonUtility.ToJson(candidateInit));
                Debug.Log("Sent ICE candidate to peer.");
            }
            else
            {
                Debug.LogWarning("TCPServer instance not found!");
            }
        };

        _peerConnection.OnIceConnectionChange = state =>
        {
            Debug.Log("ICE Connection state changed: " + state);
        };

        SetVideoTrack();

        _dataChannel = _peerConnection.CreateDataChannel("data");
        _dataChannel.OnOpen = () => Debug.Log("Data Channel Opened");
        _dataChannel.OnClose = () => Debug.Log("Data Channel Closed");
        _dataChannel.OnMessage = e => Debug.Log($"Data Channel Message: {e}");

        var offer = _peerConnection.CreateOffer();
        yield return offer;

        var offerDesc = offer.Desc;
        var localDescOp = _peerConnection.SetLocalDescription(ref offerDesc);
        yield return localDescOp;

        var offerSessionDesc = new SessionDescription()
        {
            SessionType = offerDesc.type.ToString(),
            Sdp = offerDesc.sdp
        };

        Debug.Log("Created and set local description for offer.");

        if (tcpServer != null)
        {
            tcpServer.SendSDPOffer(JsonUtility.ToJson(offerSessionDesc));
            Debug.Log("Sent SDP offer to peer.");
        }
        else
        {
            Debug.LogWarning("TCPServer instance not found!");
        }
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        Debug.Log("Scene Loaded: " + scene.name);

        // Attempt to find the camera by name in the new scene
        GameObject cameraObject = GameObject.Find("Casting Camera");
        if (cameraObject != null)
        {
            CaptureCamera = cameraObject.GetComponent<Camera>();
            if (CaptureCamera == null)
            {
                Debug.LogError("GameObject named 'Capture Camera' does not have a Camera component.");
            }
            else
            {
                Debug.Log("CaptureCamera successfully assigned.");

                RecreateVideoTrack();
            }
        }
        else
        {
            Debug.LogError("Could not find a GameObject named 'Casting Camera' in the scene.");
        }
    }

    public void SetVideoTrack()
    {
        // Check if the CaptureCamera is assigned
        if (CaptureCamera == null)
        {
            Debug.LogError("CaptureCamera is not assigned. Cannot create and add track.");
            return;
        }

        // Clear existing tracks from the peer connection
        var senders = _peerConnection.GetSenders();
        foreach (var sender in senders)
        {
            _peerConnection.RemoveTrack(sender);
            Debug.Log("Removed existing track: " + (sender.Track != null ? sender.Track.Id : "null"));
        }

        // Dispose of the previous track if it exists
        if (videoStreamTrack != null)
        {
            videoStreamTrack.Dispose();
            videoStreamTrack = null;
            Debug.Log("Disposed of previous video stream track.");
        }

        // Create a new video stream track from the camera and add it to the media stream
        videoStreamTrack = CaptureCamera.CaptureStreamTrack(1280, 720);
        if (videoStreamTrack == null)
        {
            Debug.LogError("Failed to create videoStreamTrack.");
            return;
        }

        videoStream = new MediaStream(); // Create a new media stream
        videoStream.AddTrack(videoStreamTrack); // Add the video track to the media stream

        // Add the new track to the peer connection
        _peerConnection.AddTrack(videoStreamTrack, videoStream);
        Debug.Log("Created and added new VideoStreamTrack from camera at index 0.");
    }

    public void RecreateVideoTrack()
    {
        // Check if _peerConnection is initialized
        if (_peerConnection == null)
        {
            Debug.LogWarning("_peerConnection is null. Cannot replace video track in senders.");
            return;
        }

        // Dispose of the previous track if it exists
        if (videoStreamTrack != null)
        {
            videoStreamTrack.Dispose();
            videoStreamTrack = null;
            Debug.Log("Disposed of previous video stream track.");
        }

        // Create a new video stream track from the camera
        if (CaptureCamera == null)
        {
            Debug.LogError("CaptureCamera is not assigned. Cannot recreate video track.");
            return;
        }

        videoStreamTrack = CaptureCamera.CaptureStreamTrack(1280, 720);
        if (videoStreamTrack == null)
        {
            Debug.LogError("Failed to create videoStreamTrack.");
            return;
        }

        // Replace the existing video track in each sender
        var senders = _peerConnection.GetSenders();
        foreach (var sender in senders)
        {
            if (sender.Track is VideoStreamTrack)
            {
                sender.ReplaceTrack(videoStreamTrack);
                Debug.Log("Replaced existing track with new VideoStreamTrack.");
            }
        }
    }




    public void StopVideoStream()
    {
        // Clear existing tracks from the peer connection
        var senders = _peerConnection.GetSenders();
        foreach (var sender in senders)
        {
            //sender.ReplaceTrack();
            _peerConnection.RemoveTrack(sender);
            //Debug.Log("Removed existing track: " + (sender.Track != null ? sender.Track.Id : "null"));
        }

        // Dispose of the previous track if it exists
        if (videoStreamTrack != null)
        {
            videoStreamTrack.Dispose();
            videoStreamTrack = null;
            Debug.Log("Disposed of previous video stream track.");
        }

        if (videoStream != null)
        {
            videoStream.Dispose();
            videoStream = null;
            Debug.Log("Disposed of video stream.");
        }
    }

    public void CreateAndAddTrack()
    {
        // Check if the CaptureCamera is assigned
        if (CaptureCamera == null)
        {
            Debug.LogError("CaptureCamera is not assigned. Cannot create and add track.");
            return;
        }

        // Clear existing tracks from the peer connection
        var senders = _peerConnection.GetSenders();
        foreach (var sender in senders)
        {
            _peerConnection.RemoveTrack(sender);
            Debug.Log("Removed existing track: " + (sender.Track != null ? sender.Track.Id : "null"));
        }

        // Dispose of the previous track if it exists
        if (videoStreamTrack != null)
        {
            videoStreamTrack.Dispose();
            videoStreamTrack = null;
            Debug.Log("Disposed of previous video stream track.");
        }

        // Create a new video stream track from the camera and add it to the media stream
        videoStreamTrack = CaptureCamera.CaptureStreamTrack(1280, 720);
        if (videoStreamTrack == null)
        {
            Debug.LogError("Failed to create videoStreamTrack.");
            return;
        }

        videoStream = new MediaStream(); // Create a new media stream
        videoStream.AddTrack(videoStreamTrack); // Add the video track to the media stream

        // Add the new track to the peer connection
        _peerConnection.AddTrack(videoStreamTrack, videoStream);
        Debug.Log("Created and added new VideoStreamTrack from camera at index 0.");
    }

    public void SetRemoteDescription(string sdp, RTCSdpType type)
    {
        Debug.Log("Setting remote description with SDP: " + sdp);
        var desc = new RTCSessionDescription { sdp = sdp, type = type };
        var op = _peerConnection.SetRemoteDescription(ref desc);
        StartCoroutine(WaitForOperation(op));
    }

    public void AddIceCandidate(RTCIceCandidateInit candidate)
    {
        Debug.Log("Adding ICE candidate: " + JsonUtility.ToJson(candidate));
        var iceCandidate = new RTCIceCandidate(candidate);
        var op = _peerConnection.AddIceCandidate(iceCandidate);
    }

    private IEnumerator WaitForOperation(RTCSetSessionDescriptionAsyncOperation op)
    {
        yield return op;
        if (op.IsError)
        {
            Debug.LogError($"Error setting session description: {op.Error}");
        }
        else
        {
            Debug.Log("Successfully set session description.");
        }
    }

    public void StartOfferProcess()
    {
        // Clean up old peer connection if it exists
        if (_peerConnection != null)
        {
            Debug.Log("Closing existing peer connection.");
            _peerConnection.OnIceCandidate = null;
            _peerConnection.OnIceConnectionChange = null;
            _peerConnection.Close();
            _peerConnection = null;
        }

        // Dispose of video tracks if they exist
        if (videoStreamTrack != null)
        {
            videoStreamTrack.Dispose();
            videoStreamTrack = null;
        }

        // Reset state variables
        _offerStarted = false;
        startOfferProcess = false;

        // Start the offer process
        StartCoroutine(ResetStartOfferTrigger());
    }


    private IEnumerator ResetStartOfferTrigger()
    {
        yield return new WaitForSeconds(0.5f); // Wait for 0.5 seconds
        startOfferProcess = true;
    }


    void OnDestroy()
    {
        Debug.Log("OnDestroy called in WebRTCStreamer.");

        // Stop the video stream
        StopVideoStream();

        // Close the peer connection
        if (_peerConnection != null)
        {
            Debug.Log("Closing peer connection in OnDestroy.");
            _peerConnection.OnIceCandidate = null;
            _peerConnection.OnIceConnectionChange = null;
            _peerConnection.Close();
            _peerConnection = null;
        }

        // Dispose of the video stream track
        if (videoStreamTrack != null)
        {
            videoStreamTrack.Dispose();
            videoStreamTrack = null;
        }
    }

}
#endif
