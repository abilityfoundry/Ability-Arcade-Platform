/// <summary>
/// Opaque internal player identity for save and analytics.
/// Firebase UID is authentication-only and must not be used as PlayerId.
/// </summary>
public interface IPlayerIdentity
{
    bool IsAuthenticated { get; }
    string PlayerId { get; }
}

/// <summary>Guest / signed-out identity. Never writes cloud or local player data.</summary>
public sealed class UnauthenticatedIdentity : IPlayerIdentity
{
    public bool IsAuthenticated => false;
    public string PlayerId => "";
}

/// <summary>
/// Website Worker session identity. playerId is the internal Ability Arcade id
/// from GET /v1/me/save — never a client-chosen UID or raw Firebase UID.
/// </summary>
public sealed class WebsiteSessionIdentity : IPlayerIdentity
{
    public bool IsAuthenticated => !string.IsNullOrEmpty(PlayerId);
    public string PlayerId { get; private set; } = "";

    public void SetFromWorker(string playerId)
    {
        PlayerId = playerId ?? "";
    }

    public void Clear()
    {
        PlayerId = "";
    }
}
