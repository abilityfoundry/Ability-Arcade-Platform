#if !UNITY_WEBGL || UNITY_EDITOR
using UnityEngine;

/// <summary>Legacy scene component; a headset uses device credentials, not Firebase login.</summary>
public class FirebaseInitializer : MonoBehaviour { }
#endif
