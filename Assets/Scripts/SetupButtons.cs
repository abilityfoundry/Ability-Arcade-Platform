using System.Collections.Generic;
using UnityEngine;

public class SetupButtons : MonoBehaviour
{
    void Start()
    {
        // 获取所有ContentPanel下的子对象
        Transform[] children = GetComponentsInChildren<Transform>();

        // 创建一个列表来存储所有UIButton组件
        List<BaseButton> buttons = new List<BaseButton>();

        foreach (Transform child in children)
        {
            // 检查子对象是否有UIButton组件
            BaseButton button = child.GetComponent<BaseButton>();
            if (button != null)
            {
                buttons.Add(button);
            }
        }

        // 设置NextButton和LastButton
        int count = buttons.Count;
        for (int i = 0; i < count; i++)
        {
            BaseButton currentButton = buttons[i];
            BaseButton nextButton = buttons[(i + 1) % count]; // 下一个按钮（循环到第一个）
            BaseButton lastButton = buttons[(i - 1 + count) % count]; // 上一个按钮（循环到最后一个）

            currentButton.NextButton = nextButton.gameObject;
            currentButton.LastButton = lastButton.gameObject;
        }
    }
}