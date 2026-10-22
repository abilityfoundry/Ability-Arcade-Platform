#if !UNITY_WEBGL || UNITY_EDITOR
using UnityEngine;

/// <summary>
/// Kept only so existing Calibration scene references remain valid. Headset
/// sign-in is now handled by DeviceAuthClient and LoginRequestHandler.
/// </summary>
public class FirebaseAuthHandler : MonoBehaviour
{
    public static FirebaseAuthHandler Instance;
    public SaveGameManager SaveGameManager;
    public LoginManager loginManager;
    public LoginRequestHandler loginRequestHandler;

    private void Awake() { Instance = this; }
    private void OnDestroy() { if (Instance == this) Instance = null; }
}
#endif
