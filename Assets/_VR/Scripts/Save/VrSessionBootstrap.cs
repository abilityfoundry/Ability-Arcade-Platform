#if !UNITY_WEBGL || UNITY_EDITOR
using UnityEngine;

/// <summary>
/// VR/Editor platform bootstrap. Chooses the headset's device identity, then hands off to
/// <see cref="PersistenceBootstrap"/>. Does not run in the WebGL player.
/// </summary>
public static class VrSessionBootstrap
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Boot()
    {
        if (PersistenceBootstrap.IsConfigured)
        {
            return;
        }

        var host = new GameObject("AbilityArcadeVrSession");
        Object.DontDestroyOnLoad(host);
        host.AddComponent<DeviceAuthClient>();
        host.AddComponent<AccountManager>();
        host.AddComponent<FirestoreService>();
        PersistenceBootstrap.Configure(new DevicePlayerIdentity(), host);
    }
}
#endif
