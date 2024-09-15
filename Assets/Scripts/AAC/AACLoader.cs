using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using UnityEngine.EventSystems;
using System.Collections;
using UnityEngine.Networking;

public class AACLoader : MonoBehaviour
{
    public string jsonFileName = "aacData.json";
    public AACData aacData;
    public AACLookAtCheck alc;
    public GameObject leftPanel;
    public GameObject rightPanel;
    public GameObject categoryButtonPrefab;
    public GameObject optionButtonPrefab;
    public GameObject addOnButtonPrefab;
    public GameObject categoryPanelPrefab;
    public GameObject optionPanelPrefab;
    public GameObject rightPanelBackButton;
    public AACTextManager aacTextManager;
    public int maxItemsPerPage;
    public GameObject nextPanelButton; // 引用Next Panel按钮
    public GameObject lastPanelButton; // 引用Last Panel按钮
    public AACPanelManager APM;

    private void Start()
    {
        StartCoroutine(LoadJsonData());
    }

    private IEnumerator LoadJsonData()
    {
        string filePath = System.IO.Path.Combine(Application.streamingAssetsPath, jsonFileName);
        Debug.Log($"Loading JSON file from: {filePath}");

        if (Application.platform == RuntimePlatform.Android)
        {
            UnityWebRequest request = UnityWebRequest.Get(filePath);
            yield return request.SendWebRequest();

            if (request.result != UnityWebRequest.Result.Success)
            {
                Debug.LogError($"Failed to load JSON file from {filePath}: {request.error}");
            }
            else
            {
                string jsonContent = request.downloadHandler.text;
                Debug.Log($"JSON content loaded: {jsonContent}");
                aacData = JsonUtility.FromJson<AACData>(jsonContent);
                InitializeUI();
            }
        }
        else
        {
            if (System.IO.File.Exists(filePath))
            {
                string jsonContent = System.IO.File.ReadAllText(filePath);
                Debug.Log($"JSON content loaded: {jsonContent}");
                aacData = JsonUtility.FromJson<AACData>(jsonContent);
                InitializeUI();
            }
            else
            {
                Debug.LogError($"JSON file not found at path: {filePath}");
            }
        }
    }

    private void InitializeUI()
    {
        ClearExistingUI();
        GenerateCategoryButtons();
        leftPanel.GetComponent<SetupButtons>().SetUpButtons();
        APM.SwitchToPanel(GetFirstActiveChild(leftPanel).gameObject.GetComponent<AACSideBarButton>().TargetPanel.GetComponent<UIContainer>());
    }

    private void ClearExistingUI()
    {
        foreach (Transform child in leftPanel.transform)
        {
            if (child.tag != "Persistent")
            {
                Debug.Log("Destroying: " + child.name);
                Destroy(child.gameObject);
            }
        }

        foreach (Transform child in rightPanel.transform)
        {
            if (child.tag != "Persistent")
            {
                Debug.Log("Destroying: " + child.name);
                Destroy(child.gameObject);
            }
        }
    }

    private void GenerateCategoryButtons()
    {
     //   Debug.Log("生成新按键");
        foreach (var category in aacData.categories)
        {
            GameObject categoryButton = Instantiate(categoryButtonPrefab, leftPanel.transform);
            categoryButton.GetComponentInChildren<TextMeshProUGUI>().text = category.name;
            categoryButton.name = category.name + " button";
            categoryButton.GetComponent<BaseButton>().tag = category.name;
//            Debug.Log("生成" + categoryButton.name);
            // Create a panel for each category's options in the right panel using the prefab
            GameObject categoryPanel = Instantiate(categoryPanelPrefab, rightPanel.transform);
            categoryPanel.name = category.name + "Panel";
            categoryPanel.SetActive(false);
            categoryPanel.GetComponent<SetupButtons>().SuffixButtons[0] = lastPanelButton.transform;
            categoryPanel.GetComponent<SetupButtons>().SuffixButtons[1] = nextPanelButton.transform;
            categoryPanel.GetComponent<SetupButtons>().SuffixButtons[2] = rightPanelBackButton.transform;

            // Assign the targetPanel to the category button's AACSideBarButton component
            AACSideBarButton sidebarButton = categoryButton.GetComponent<AACSideBarButton>();
            if (sidebarButton != null)
            {
                sidebarButton.TargetPanel = categoryPanel;
                sidebarButton.TargetPanelBackground = rightPanel;
            }

            // Add listener for the category button
            if (alc.firstSelectButton == null)
            {
                alc.firstSelectButton = categoryButton.GetComponent<BaseButton>();
                rightPanel.GetComponent<AACPanelManager>().currentContainer = categoryButton.GetComponent<AACSideBarButton>().TargetPanel.GetComponent<UIContainer>();
                alc.firstSelectContainer = categoryButton.GetComponent<AACSideBarButton>().TargetPanel.GetComponent<UIContainer>();
                categoryButton.GetComponent<AACSideBarButton>().TargetPanel.SetActive(true);
            }

            GenerateOptionButtons(category.options, categoryPanel);
        }
    }

    private void GenerateOptionButtons(List<Option> options, GameObject parentPanel)
    {
        int itemCount = 0;
        GameObject currentPanel = parentPanel;

        GridLayoutGroup gridLayoutGroup = currentPanel.GetComponent<GridLayoutGroup>();
        AdjustGridCellSize(gridLayoutGroup, maxItemsPerPage);

        foreach (var option in options)
        {
            if (itemCount >= maxItemsPerPage)
            {
                // 创建新页面
                GameObject newPanel = Instantiate(optionPanelPrefab, rightPanel.transform);
                newPanel.name = parentPanel.name + "_Page" + (itemCount / maxItemsPerPage + 1);
                newPanel.SetActive(false);

                GridLayoutGroup newGridLayoutGroup = newPanel.GetComponent<GridLayoutGroup>();
                AdjustGridCellSize(newGridLayoutGroup, maxItemsPerPage);

                newPanel.GetComponent<SetupButtons>().SuffixButtons[0] = lastPanelButton.transform;
                newPanel.GetComponent<SetupButtons>().SuffixButtons[1] = nextPanelButton.transform;
                newPanel.GetComponent<SetupButtons>().SuffixButtons[2] = rightPanelBackButton.transform;

                // 设置 PanelInfo
                if (currentPanel != null)
                {
                    currentPanel.GetComponent<PanelInfo>().nextPanel = newPanel;
                }
                newPanel.GetComponent<PanelInfo>().lastPanel = currentPanel;

                currentPanel = newPanel;
                itemCount = 0; // 重置 itemCount 以开始填充新页面
            }

            GameObject optionButton = Instantiate(optionButtonPrefab, currentPanel.transform);
            optionButton.GetComponentInChildren<TextMeshProUGUI>().text = option.name;
            optionButton.name = option.name + "Button";
            optionButton.GetComponent<AACItemButton>().tag = option.name;
            optionButton.GetComponent<AACItemButton>().apm = rightPanel.GetComponent<AACPanelManager>();

            // Check if the option has sub-options
            if (option.subOptions != null && option.subOptions.Count > 0)
            {
                // Create a panel for the sub-options using the prefab
                GameObject subOptionPanel = Instantiate(optionPanelPrefab, rightPanel.transform);
                subOptionPanel.name = option.name + "Panel";
                subOptionPanel.SetActive(false);

                GridLayoutGroup subGridLayoutGroup = subOptionPanel.GetComponent<GridLayoutGroup>();
                AdjustGridCellSize(subGridLayoutGroup, maxItemsPerPage);

                subOptionPanel.GetComponent<SetupButtons>().SuffixButtons[0] = lastPanelButton.transform;
                subOptionPanel.GetComponent<SetupButtons>().SuffixButtons[1] = nextPanelButton.transform;
                subOptionPanel.GetComponent<SetupButtons>().SuffixButtons[2] = rightPanelBackButton.transform;
                optionButton.GetComponent<Button>().onClick.AddListener(() =>
                {
                    optionButton.GetComponent<AACItemButton>().GoChildPanel();
                    aacTextManager.AddToSelection(option.name); // 添加选项到AACTextManager
                });

                optionButton.GetComponent<AACItemButton>().childrenPanel = subOptionPanel;

                // Generate sub-option buttons recursively
                GenerateOptionButtons(option.subOptions, subOptionPanel);
            }
            else
            {
                optionButton.GetComponent<Button>().onClick.AddListener(() =>
                {
                    optionButton.GetComponent<AACItemButton>().GoSideOption();
                    aacTextManager.AddToSelection(option.name); // 添加选项到AACTextManager
                });

                // This is a leaf option, generate Add-On buttons
                GameObject addOnPanel = optionButton.transform.Find("SidePanelBackground/SidePanel").gameObject;
                GenerateAddOnButtons(option.addOns, addOnPanel, optionButton);
            }

            itemCount++;
        }

        // 设置最后一个面板的nextPanel为null
        if (currentPanel != null)
        {
            currentPanel.GetComponent<PanelInfo>().nextPanel = null;
        }
    }

    private void GenerateAddOnButtons(List<AddOn> addOns, GameObject parentPanel, GameObject optionButton)
    {
        foreach (var addOn in addOns)
        {
            GameObject addOnButton = Instantiate(addOnButtonPrefab, parentPanel.transform);
            addOnButton.GetComponentInChildren<TextMeshProUGUI>().text = addOn.name;
            addOnButton.GetComponent<BaseButton>().tag = addOn.name;
            addOnButton.GetComponent<AACSideOptionButton>().parentButton = optionButton;
            addOnButton.GetComponent<Button>().onClick.AddListener(() =>
            {
                aacTextManager.AddToSelection(addOn.name); // 添加Add-On到AACTextManager
            });
        }
        parentPanel.GetComponent<SetupButtons>().SetUpButtons();
        SetHeight(parentPanel.transform.parent.GetComponent<RectTransform>(), 0.8f + 0.39f * addOns.Count);
    }

    public void SetHeight(RectTransform rectTransform, float height)
    {
        // 获取当前的大小
        Vector2 size = rectTransform.sizeDelta;
        // 修改高度
        size.y = height;
        // 应用新的大小
        rectTransform.sizeDelta = size;
    }

    public void ReloadUI()
    {
        Debug.Log("开始重新加载");
        GameManager.currentButton.GetComponent<BaseButton>().DeHighlighted();
        APM.leftHighlightedButton.GetComponent<BaseButton>().DeHighlighted();
        APM.currentContainer.gameObject.SetActive(false);
        ClearExistingUI();
        StartCoroutine(ReloadUICoroutine());
    }

    private IEnumerator ReloadUICoroutine()
    {
        // 等待一帧，确保所有对象都已被销毁
        yield return null;

        GenerateCategoryButtons();
        leftPanel.GetComponent<SetupButtons>().SetUpButtons();

        GameManager.currentButton = GetFirstActiveChild(leftPanel).gameObject;
        Debug.Log("获得左面板第一个子物体: " + GameManager.currentButton.name);
        EventSystem.current.SetSelectedGameObject(GameManager.currentButton);
        GameManager.currentButton.GetComponent<AACSideBarButton>().Highlighted();
        Debug.Log("重设结束后的当前按钮: " + GameManager.currentButton.name);
        foreach (Transform child in rightPanel.transform)
        {
            if (child.tag != "Persistent")
            {
                GridLayoutGroup gridLayoutGroup = child.GetComponent<GridLayoutGroup>();
                if (gridLayoutGroup != null)
                {
                    AdjustGridCellSize(gridLayoutGroup, maxItemsPerPage);
                }
            }
        }
    }

    public Transform GetFirstActiveChild(GameObject parent)
    {
        foreach (Transform child in parent.transform)
        {
            if (child.gameObject.activeSelf)
            {
                // 检查当前子物体是否拥有BaseButton组件
                if (child.GetComponent<BaseButton>() != null)
                {
                    return child;
                }
                // 递归检查子物体的子物体
                Transform result = GetFirstActiveChild(child.gameObject);
                if (result != null)
                {
                    return result;
                }
            }
        }
        return null;
    }

    private void AdjustGridCellSize(GridLayoutGroup gridLayoutGroup, int maxItemsPerPage)
    {
        Vector2 cellSize;

        switch (maxItemsPerPage)
        {
            case 2:
                cellSize = new Vector2(3.3f, 3f);
                break;
            case 4:
                cellSize = new Vector2(3.3f, 1.8f);
                break;
            case 6:
                cellSize = new Vector2(2.2f, 1.8f);
                break;
            case 9:
            default:
                cellSize = new Vector2(2.2f, 1.2f);
                break;
        }

        gridLayoutGroup.cellSize = cellSize;
    }
}