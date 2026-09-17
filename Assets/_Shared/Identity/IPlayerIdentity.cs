/// <summary>
/// Opaque player identity for save and analytics. Implementations may wrap
/// Firebase, but gameplay and persistence code must not reference Firebase.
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
/// Website Worker session identity. playerId comes from GET /v1/me/save, never
/// from a UID the WebGL client chooses or a Firebase token inside Unity.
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
