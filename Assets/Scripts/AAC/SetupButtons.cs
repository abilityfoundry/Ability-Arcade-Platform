using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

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

        // 检查布局类型并根据类型动态设置导航
        LayoutGroup layout = GetComponent<LayoutGroup>();
        int numColumns = GetColumnCount(layout, buttons.Count);

        if (numColumns <= 0)
        {
            Debug.LogError("Failed to determine the number of columns. Layout might be incompatible.");
            return;
        }

        // 设置导航
        int count = buttons.Count;
        for (int i = 0; i < count; i++)
        {
            BaseButton currentButton = buttons[i];
            Navigation nav = new Navigation();
            nav.mode = Navigation.Mode.Explicit;

            // 左边按钮
            if (i % numColumns != 0)
            {
                nav.selectOnLeft = buttons[i - 1].GetComponent<Button>();
            }

            // 右边按钮
            if (i % numColumns != numColumns - 1 && i + 1 < count)
            {
                nav.selectOnRight = buttons[i + 1].GetComponent<Button>();
            }

            // 上方按钮
            if (i - numColumns >= 0)
            {
                nav.selectOnUp = buttons[i - numColumns].GetComponent<Button>();
            }

            // 下方按钮
            if (i + numColumns < count)
            {
                nav.selectOnDown = buttons[i + numColumns].GetComponent<Button>();
            }

            // 应用导航设置
            currentButton.GetComponent<Button>().navigation = nav;
        }
    }

    // 动态获取列数，适配不同的LayoutGroup
    private int GetColumnCount(LayoutGroup layout, int buttonCount)
    {
        if (layout is GridLayoutGroup gridLayout)
        {
            if (gridLayout.constraint == GridLayoutGroup.Constraint.FixedColumnCount)
            {
                return gridLayout.constraintCount;
            }
            else
            {
                // 根据子元素数量和按钮宽度来估计列数
                float totalWidth = gridLayout.GetComponent<RectTransform>().rect.width;
                float cellWidth = gridLayout.cellSize.x + gridLayout.spacing.x;
                return Mathf.Max(1, Mathf.FloorToInt(totalWidth / cellWidth));
            }
        }
        else if (layout is VerticalLayoutGroup)
        {
            // 对于垂直布局，列数为1
            return 1;
        }
        else if (layout is HorizontalLayoutGroup)
        {
            // 对于水平布局，列数为按钮总数（单行）
            return buttonCount;
        }
        else
        {
            // 如果没有匹配的布局类型，返回-1作为错误标志
            return -1;
        }
    }
}
