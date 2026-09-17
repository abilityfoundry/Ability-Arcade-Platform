using System.Collections.Generic;

[System.Serializable]
public class UserAccountListWrapper
{
    public List<UserAccount> accounts;
}

[System.Serializable]
public class UserAccount
{
    public string userId;
    public string email;
}
