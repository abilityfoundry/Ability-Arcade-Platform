using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class AccountSelector : MonoBehaviour
{
    public RectTransform parentContainer; // 指向 AccountSelectorContainer
    public GameObject accountPrefab; // Profile 按钮的预制体
    public GameObject addButtonPrefab; // 加号按钮的预制体
    public GameObject guestModeButton; // 场景中 Guest Mode 按钮

    private List<UserAccount> accountList = new List<UserAccount>(); // 模拟账户列表
    private List<GameObject> buttonList = new List<GameObject>(); // 动态生成的按钮列表

    public GameObject ButtonParent;
    public GameObject childrenPanel;
    public GameObject LoginPanel;

 

    public void SetupUI()
    {
        // 从 AccountManager 中获取账户列表
        accountList = AccountManager.instance.savedAccounts;

        // 清空旧的按钮列表
        buttonList.Clear();

        // 为每个账户生成按钮
        for (int i = 0; i < accountList.Count; i++)
        {
            GameObject accountIcon = Instantiate(accountPrefab, parentContainer);
            accountIcon.GetComponent<BaseButton>().txt.text = accountList[i].email;
            accountIcon.GetComponent<BaseButton>().ButtonParent = ButtonParent;
            accountIcon.GetComponent<BaseButton>().childrenPanel = childrenPanel;
            accountIcon.GetComponent<ProfileButton>().accountSelector = this;
            accountIcon.GetComponent<ProfileButton>().clientId = accountList[i].userId;
            accountIcon.GetComponent<ProfileButton>().index = i;

            // 加载头像
            ClientAvatarDisplay.instance.LoadClientAvatar(accountList[i].userId, accountIcon.GetComponent<BaseButton>().img);

            buttonList.Add(accountIcon);
        }

        // 始终在最后添加加号按钮
        GameObject addIcon = Instantiate(addButtonPrefab, parentContainer);
        buttonList.Add(addIcon);
        addIcon.GetComponent<AddAccountButton>().accountSelector = this;
        addIcon.GetComponent<AddAccountButton>().ButtonParent = ButtonParent;
        addIcon.GetComponent<AddAccountButton>().childrenPanel = LoginPanel;

        // 设置按钮的 Navigation 关系
        SetupNavigation();
    }

    void SetupNavigation()
    {
        int buttonCount = buttonList.Count;

        // 配置按钮的导航
        for (int i = 0; i < buttonCount; i++)
        {
            GameObject currentButton = buttonList[i];
            BaseButton baseButton = currentButton.GetComponent<BaseButton>();

            GameObject nextButton = buttonList[(i + 1) % buttonCount]; // 下一个按钮
            GameObject lastButton = buttonList[(i - 1 + buttonCount) % buttonCount]; // 上一个按钮

            baseButton.NextButton = nextButton;
            baseButton.LastButton = lastButton;
        }

        // 配置 Guest Mode 的导航
        if (guestModeButton != null)
        {
            BaseButton guestBaseButton = guestModeButton.GetComponent<BaseButton>();

            // Guest Mode 的 NextButton 是第一个账户按钮
            guestBaseButton.NextButton = buttonList[0];

            // 第一个账户按钮的 LastButton 是 Guest Mode
            buttonList[0].GetComponent<BaseButton>().LastButton = guestModeButton;

            // 最后一个按钮的 NextButton 是 Guest Mode
            buttonList[buttonCount - 1].GetComponent<BaseButton>().NextButton = guestModeButton;

            // Guest Mode 的 LastButton 是最后一个按钮
            guestBaseButton.LastButton = buttonList[buttonCount - 1];
        }
    }
}
