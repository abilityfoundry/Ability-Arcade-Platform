using System.Collections.Generic;
using UnityEngine;

public class SetupButtons : MonoBehaviour
{
    public List<Transform> SuffixButtons = new List<Transform>();
    public List<Transform> PrefixButtons = new List<Transform>();

    void Start()
    {
        SetUpButtons();
    }

    public void SetUpButtons()
    {
       
        // 获取ContentPanel下的直接子对象
        List<Transform> children = new List<Transform>();
        foreach (Transform child in transform)
        {
            children.Add(child);
        }

        // 创建一个列表来存储所有Transform组件
        List<Transform> allButtons = new List<Transform>();

        // 添加PrefixButtons, children, SuffixButtons到allButtons列表中
        allButtons.AddRange(PrefixButtons);
        allButtons.AddRange(children);
        allButtons.AddRange(SuffixButtons);

        // 创建一个列表来存储所有BaseButton组件
        List<BaseButton> buttons = new List<BaseButton>();

        foreach (Transform child in allButtons)
        {
            // 检查子对象是否有BaseButton组件
            BaseButton button = child.GetComponent<BaseButton>();
            if (button != null)
            {
                buttons.Add(button);
            }
        }

        // 设置NextButton和LastButton
        int count = buttons.Count;
        if (count > 1)
        {
            for (int i = 0; i < count; i++)
            {
                BaseButton currentButton = buttons[i];
                BaseButton nextButton = buttons[(i + 1) % count]; // 下一个按钮（循环到第一个）
                BaseButton lastButton = buttons[(i - 1 + count) % count]; // 上一个按钮（循环到最后一个）

                currentButton.NextButton = nextButton.gameObject;
                currentButton.LastButton = lastButton.gameObject;

                // 调试输出当前按钮的NextButton和LastButton
                //                Debug.Log($"Button {currentButton.gameObject.name}: NextButton is {nextButton.gameObject.name}, LastButton is {lastButton.gameObject.name}");
            }
        }
    }


}