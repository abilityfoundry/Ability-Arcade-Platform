#if !UNITY_WEBGL || UNITY_EDITOR
using UnityEngine;

/// <summary>
/// VR/Editor platform bootstrap. Chooses Firebase identity, then hands off to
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

        var host = new GameObject("XogoVrSession");
        Object.DontDestroyOnLoad(host);
        PersistenceBootstrap.Configure(new FirebasePlayerIdentity(), host);
    }
}
#endif
