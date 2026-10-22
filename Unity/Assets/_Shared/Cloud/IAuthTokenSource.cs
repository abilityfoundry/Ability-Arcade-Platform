using System;

/// <summary>
/// Supplies a Firebase ID token for Worker Bearer auth. Implementations may wrap
/// Firebase; Shared cloud code must not reference Firebase types.
/// </summary>
public interface IAuthTokenSource
{
    bool TryGetIdToken(out string token);
}

public sealed class StaticAuthTokenSource : IAuthTokenSource
{
    private readonly string _token;

    public StaticAuthTokenSource(string token)
    {
        _token = token;
    }

    public bool TryGetIdToken(out string token)
    {
        token = _token;
        return !string.IsNullOrEmpty(_token);
    }
}
