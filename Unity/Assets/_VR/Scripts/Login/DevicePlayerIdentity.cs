#if !UNITY_WEBGL || UNITY_EDITOR
/// <summary>Headset gameplay identity. Only a hydrated, server-authorized Player may write data.</summary>
public sealed class DevicePlayerIdentity : IPlayerIdentity
{
    public string PlayerId => DeviceAuthClient.Instance != null ? DeviceAuthClient.Instance.SelectedPlayerId : "";
    public bool IsAuthenticated => DeviceAuthClient.Instance != null && DeviceAuthClient.Instance.IsPlayerReady;
}
#endif
