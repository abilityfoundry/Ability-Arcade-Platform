using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using UnityEngine.EventSystems;
using System.Collections;
using UnityEngine.Networking;
using UnityEngine.Playables;
using System;

public class AACLoader : MonoBehaviour
{
    public string jsonFileName = "aacData.json";
    string defaultFilePath = System.IO.Path.Combine(Application.streamingAssetsPath, "defaultAacData.json");

    public static AACLoader Instance;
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
    public GameObject nextPanelButton; // Reference to the Next Panel button
    public GameObject lastPanelButton; // Reference to the Last Panel button
    public AACPanelManager APM;
    private void Awake()
    {
        if (Instance == null) {
            Instance = this;
            DontDestroyOnLoad(this.gameObject);
        }
    }
    private void Start()
    {
        StartCoroutine(LoadJsonData());
    }

    private IEnumerator LoadJsonData()
    {
        if (GameManager.instance.aacData != null)
        {
            if (GameManager.isGuestMode) {

                if (System.IO.File.Exists(defaultFilePath))
                {
                    string defaultJson = System.IO.File.ReadAllText(defaultFilePath);
                    AACData defaultAACData = JsonUtility.FromJson<AACData>(defaultJson);
                    defaultAACData.SaveTime = DateTime.UtcNow.ToString("o"); // Update save time
                   
                    Debug.Log("Guest mode,Default AACData loaded from StreamingAssets");
                    GameManager.instance.aacData = defaultAACData;
                }
            }
            aacData = GameManager.instance.aacData;
            InitializeUI();
            yield break;
        }
        else {

            Debug.Log("aacData in GameManager is null");
        }
      /*
       
        string filePath = System.IO.Path.Combine(Application.streamingAssetsPath, jsonFileName);
        Debug.Log($"No data in cloud, Loading JSON file from: {filePath}");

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
      */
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
     //   Debug.Log("Creating a new button");
        foreach (var category in aacData.categories)
        {
            GameObject categoryButton = Instantiate(categoryButtonPrefab, leftPanel.transform);
            categoryButton.GetComponentInChildren<TextMeshProUGUI>().text = category.name;
            categoryButton.name = category.name + " button";
            categoryButton.GetComponent<BaseButton>().tag = category.name;
//            Debug.Log("Creating: " + categoryButton.name);
            // Create a panel for each category's options in the right panel using the prefab
            GameObject categoryPanel = Instantiate(categoryPanelPrefab, rightPanel.transform);
            categoryPanel.name = category.name + "Panel";
            TextMeshProUGUI iconText = categoryButton.transform.Find("IconText")?.GetComponent<TextMeshProUGUI>();
            if (iconText != null)
            {
                if (!string.IsNullOrEmpty(category.unicode))
                {
                    string fullUnicode = category.unicode.Length == 4 ? "0000" + category.unicode : category.unicode;
                    int unicodeValue = int.Parse(fullUnicode, System.Globalization.NumberStyles.HexNumber);
                    iconText.text = char.ConvertFromUtf32(unicodeValue);
                }
                else
                {
                    iconText.text = "\U0000f5fd";
                }
            }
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
                
                GameObject newPanel = Instantiate(optionPanelPrefab, rightPanel.transform);
                newPanel.name = parentPanel.name + "_Page" + (itemCount / maxItemsPerPage + 1);
                newPanel.SetActive(false);

                GridLayoutGroup newGridLayoutGroup = newPanel.GetComponent<GridLayoutGroup>();
                AdjustGridCellSize(newGridLayoutGroup, maxItemsPerPage);

                newPanel.GetComponent<SetupButtons>().SuffixButtons[0] = lastPanelButton.transform;
                newPanel.GetComponent<SetupButtons>().SuffixButtons[1] = nextPanelButton.transform;
                newPanel.GetComponent<SetupButtons>().SuffixButtons[2] = rightPanelBackButton.transform;

                // Set PanelInfo
                if (currentPanel != null)
                {
                    currentPanel.GetComponent<PanelInfo>().nextPanel = newPanel;
                }
                newPanel.GetComponent<PanelInfo>().lastPanel = currentPanel;

                currentPanel = newPanel;
                itemCount = 0; // Reset itemCount to start filling a new page
            }
            
            GameObject optionButton = Instantiate(optionButtonPrefab, currentPanel.transform);
            optionButton.GetComponentInChildren<TextMeshProUGUI>().text = option.name;
            optionButton.name = option.name + "Button";
            optionButton.GetComponent<AACItemButton>().tag = option.name;
            optionButton.GetComponent<AACItemButton>().apm = rightPanel.GetComponent<AACPanelManager>();

            if (!string.IsNullOrEmpty(option.unicode))
            {

                string fullUnicode = option.unicode.Length == 4 ? "0000" + option.unicode : option.unicode;
                int unicodeValue = int.Parse(fullUnicode, System.Globalization.NumberStyles.HexNumber);
                optionButton.GetComponent<AACItemButton>().Unicode.text = char.ConvertFromUtf32(unicodeValue);


            }
            else
            {
                // default icon
                optionButton.GetComponent<AACItemButton>().Unicode.text = "\U0000e4c6";
            }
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
                    aacTextManager.AddToSelection(option.name); // Add the option to AACTextManager
                    aacTextManager.UpdateOption(option.name);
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
                    aacTextManager.AddToSelection(option.name);
                    aacTextManager.UpdateOption(option.name);// Add the option to AACTextManager
                });

                // This is a leaf option, generate Add-On buttons
                GameObject addOnPanel = optionButton.transform.Find("SidePanelBackground/SidePanel").gameObject;
                GenerateAddOnButtons(option.addOns, addOnPanel, optionButton);
            }

            itemCount++;
        }

        // Set nextPanel to null on the last panel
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
                aacTextManager.AddToSelection(addOn.name);
                aacTextManager.UpdateAddon(addOn.name);// Add the add-on to AACTextManager
            });
        }
        parentPanel.GetComponent<SetupButtons>().SetUpButtons();
        SetHeight(parentPanel.transform.parent.GetComponent<RectTransform>(), 0.8f + 0.39f * addOns.Count);
    }

    public void SetHeight(RectTransform rectTransform, float height)
    {
        // Get the current size
        Vector2 size = rectTransform.sizeDelta;
        // Change the height
        size.y = height;
        // Apply the new size
        rectTransform.sizeDelta = size;
    }

    public void ReloadUI()
    {
        Debug.Log("Starting reload");
        GameManager.currentButton.GetComponent<BaseButton>().DeHighlighted();
        APM.leftHighlightedButton.GetComponent<BaseButton>().DeHighlighted();
        APM.currentContainer.gameObject.SetActive(false);
        ClearExistingUI();
        StartCoroutine(ReloadUICoroutine());
    }

    private IEnumerator ReloadUICoroutine()
    {
       
        yield return null;

        GenerateCategoryButtons();
        leftPanel.GetComponent<SetupButtons>().SetUpButtons();

        GameManager.currentButton = GetFirstActiveChild(leftPanel).gameObject;
       
        EventSystem.current.SetSelectedGameObject(GameManager.currentButton);
        GameManager.currentButton.GetComponent<AACSideBarButton>().Highlighted();
       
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
              
                if (child.GetComponent<BaseButton>() != null)
                {
                    return child;
                }
               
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