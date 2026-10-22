#if !UNITY_WEBGL || UNITY_EDITOR
using UnityEngine;

/// <summary>Only the Android Keystore-backed plug-in persists a headset credential.</summary>
internal static class DeviceCredentialStore
{
    public static string Load()
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        try
        {
            using (var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
            using (var activity = player.GetStatic<AndroidJavaObject>("currentActivity"))
            using (var store = new AndroidJavaClass("com.abilityarcade.DeviceCredentialStore"))
            {
                return store.CallStatic<string>("load", activity) ?? "";
            }
        }
        catch (System.Exception e)
        {
            Debug.LogWarning("[DeviceAuth] Could not read encrypted headset credential: " + e.Message);
        }
#endif
        return "";
    }

    public static bool Save(string credential)
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        try
        {
            using (var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
            using (var activity = player.GetStatic<AndroidJavaObject>("currentActivity"))
            using (var store = new AndroidJavaClass("com.abilityarcade.DeviceCredentialStore"))
            {
                store.CallStatic("save", activity, credential);
                return true;
            }
        }
        catch (System.Exception e)
        {
            Debug.LogError("[DeviceAuth] Could not encrypt headset credential: " + e.Message);
            return false;
        }
#else
        // Editor sessions are intentionally ephemeral. Never write this secret to PlayerPrefs.
        return true;
#endif
    }

    public static void Clear()
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        try
        {
            using (var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
            using (var activity = player.GetStatic<AndroidJavaObject>("currentActivity"))
            using (var store = new AndroidJavaClass("com.abilityarcade.DeviceCredentialStore"))
            {
                store.CallStatic("clear", activity);
            }
        }
        catch (System.Exception e)
        {
            Debug.LogWarning("[DeviceAuth] Could not clear headset credential: " + e.Message);
        }
#endif
    }
}
#endif
