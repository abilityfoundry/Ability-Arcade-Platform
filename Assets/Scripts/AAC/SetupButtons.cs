using System.Collections.Generic;
using UnityEngine;

public class SetupButtons : MonoBehaviour
{
    public List<Transform> SuffixButtons = new List<Transform>();
    public List<Transform> PrefixButtons = new List<Transform>();
    public bool isGameItems = false;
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
        List<GameItems> gameItems = new List<GameItems>();
        foreach (Transform child in allButtons)
        {
            // 检查子对象是否有BaseButton组件
            if (isGameItems)
            {
                GameItems gameItem = child.GetComponent<GameItems>();
                if (gameItem != null&&gameItem.isActiveAndEnabled)
                {
                    gameItems.Add(gameItem);
                    Debug.Log("Added to list: "+gameItem.name);
                }
            }
            else {
                BaseButton button = child.GetComponent<BaseButton>();
                if (button != null)
                {
                    buttons.Add(button);
                }
            }
            
        }

        if (isGameItems)
        {
            int count = gameItems.Count;
            if (count > 1)
            {
                for (int i = 0; i < count; i++)
                {
                    GameItems currentItem = gameItems[i];
                    GameItems nextItem = gameItems[(i + 1) % count]; // 下一个按钮（循环到第一个）
                    GameItems lastItem = gameItems[(i - 1 + count) % count]; // 上一个按钮（循环到最后一个）

                    currentItem.NextItem = nextItem.gameObject;
                    currentItem.LastItem = lastItem.gameObject;

                }
            }

        }
        else {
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
                }
            }

        }
       
    }


}