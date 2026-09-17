#if !UNITY_WEBGL || UNITY_EDITOR
using UnityEngine;

/// <summary>
/// Thin Firebase wrapper. Save and gameplay code talk to <see cref="IPlayerIdentity"/> only.
/// </summary>
public sealed class FirebasePlayerIdentity : IPlayerIdentity
{
    public bool IsAuthenticated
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

    public string PlayerId
    {
        get
        {
            if (!IsAuthenticated)
            {
                return "";
            }

            return Firebase.Auth.FirebaseAuth.DefaultInstance.CurrentUser.UserId;
        }
    }
}
#endif
