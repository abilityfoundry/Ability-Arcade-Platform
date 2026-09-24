#if !UNITY_WEBGL || UNITY_EDITOR
using UnityEngine;

/// <summary>
/// Thin Firebase wrapper. Save and gameplay code talk to <see cref="IPlayerIdentity"/> only.
/// Firebase UID authenticates; <see cref="PlayerId"/> is the Worker-resolved internal id.
/// </summary>
public sealed class FirebasePlayerIdentity : IPlayerIdentity
{
    private string _resolvedPlayerId = "";

    public bool IsFirebaseSignedIn
    {
        get
        {
            if (GameManager.isGuestMode)
            {
                return false;
            }

            try
            {
                return Firebase.Auth.FirebaseAuth.DefaultInstance != null &&
                       Firebase.Auth.FirebaseAuth.DefaultInstance.CurrentUser != null &&
                       !string.IsNullOrEmpty(Firebase.Auth.FirebaseAuth.DefaultInstance.CurrentUser.UserId);
            }
            catch (System.Exception)
            {
                return false;
            }
        }
    }

    public bool IsAuthenticated => IsFirebaseSignedIn && !string.IsNullOrEmpty(_resolvedPlayerId);

    /// <summary>Internal Ability Arcade player id from Worker. Empty until resolved.</summary>
    public string PlayerId => _resolvedPlayerId ?? "";

    /// <summary>Firebase Auth UID for Bearer tokens only. Never use as PlayerSave.playerId.</summary>
    public string FirebaseUid
    {
        get
        {
            if (!IsFirebaseSignedIn)
            {
                return "";
            }

            return Firebase.Auth.FirebaseAuth.DefaultInstance.CurrentUser.UserId;
        }
    }

    public void SetResolvedPlayerId(string playerId)
    {
        _resolvedPlayerId = playerId ?? "";
    }

    public void ClearResolvedPlayerId()
    {
        _resolvedPlayerId = "";
    }
}
#endif
