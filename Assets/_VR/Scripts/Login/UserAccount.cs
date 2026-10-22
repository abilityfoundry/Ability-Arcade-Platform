using System.Collections.Generic;

[System.Serializable]
public class UserAccountListWrapper
{
    public List<UserAccount> accounts;
}

[System.Serializable]
public class UserAccount
{
    public string playerId;
    public string displayName;
    public PlayerAvatar avatar;
}

[System.Serializable]
public class PlayerAvatar
{
    public string kind;
    public int preset;
    public string url;
}
