using UnityEngine;
using Unity.WebRTC;
using System.Collections;
using UnityEngine.UI;

public class WebRTCStreamer : MonoBehaviour
{
    [SerializeField] public Camera CaptureCamera;
    [SerializeField] private RawImage sourceImage;
    [SerializeField] public bool startOfferProcess = false;
    [SerializeField] private bool sendMessageViaDataChannel = false;
    public static WebRTCStreamer Instance;
    private RTCPeerConnection _peerConnection;
    private MediaStream videoStream;
    private VideoStreamTrack videoStreamTrack;
    private RTCDataChannel _dataChannel;
    private bool _offerStarted = false;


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
    void Start()
    {
        StartCoroutine(WebRTC.Update());
    }

    void Update()
    {
        if (startOfferProcess && !_offerStarted)
        {
            _offerStarted = true;
            if (CaptureCamera != null)
            {
                StartCoroutine(CreateOffer());
            }
            else
            {
                Debug.LogError("CaptureCamera is not assigned.");
            }
        }
        else if (!startOfferProcess && _offerStarted)
        {
            _offerStarted = false;
        }

        if (sendMessageViaDataChannel && _dataChannel != null && _dataChannel.ReadyState == RTCDataChannelState.Open)
        {
            _dataChannel.Send("Hello from Unity!");
            sendMessageViaDataChannel = false; // Reset the flag
        }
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

        // Create a video stream track from the camera and add it to the media stream
        videoStreamTrack = CaptureCamera.CaptureStreamTrack(1280, 720);
        videoStream = new MediaStream(); // Create a new media stream
        videoStream.AddTrack(videoStreamTrack); // Add the video track to the media stream

        // Add the media stream to the peer connection
        _peerConnection.AddTrack(videoStreamTrack, videoStream);
        Debug.Log("Created and added VideoStreamTrack from camera.");

        if (sourceImage != null)
        {
            sourceImage.texture = CaptureCamera.targetTexture;
        }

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
        StartCoroutine(ResetStartOfferTrigger());
    }

    private IEnumerator ResetStartOfferTrigger()
    {
        startOfferProcess = false;
        yield return new WaitForSeconds(1); // Wait for 3 seconds
        startOfferProcess = true;
        // Add any additional logic needed to start the offer process
    }

    void OnDestroy()
    {
        if (_peerConnection != null)
        {
            Debug.Log("Closing peer connection.");
            _peerConnection.Close();
        }
        if (videoStreamTrack != null)
        {
            videoStreamTrack.Dispose();
        }
        //WebRTC.Dispose();
    }
}
