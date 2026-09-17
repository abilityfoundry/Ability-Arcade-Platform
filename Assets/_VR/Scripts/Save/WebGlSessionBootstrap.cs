using UnityEngine;

/// <summary>
/// WebGL platform bootstrap. Chooses website Worker-session identity, then
/// hands off to <see cref="PersistenceBootstrap"/>. Calibration has no
/// GameManager, so this runs at first-scene AfterSceneLoad.
/// </summary>
public static class WebGlSessionBootstrap
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void OnAfterSceneLoad()
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        if (PersistenceBootstrap.IsConfigured)
        {
            return;
        }

        var host = new GameObject("XogoWebGlSession");
        Object.DontDestroyOnLoad(host);
        PersistenceBootstrap.Configure(new WebsiteSessionIdentity(), host);
#endif
    }
}
