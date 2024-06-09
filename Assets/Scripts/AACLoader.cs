using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using UnityEngine.EventSystems;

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

    private void Start()
    {
        LoadJsonData();
        ClearExistingUI();
        GenerateCategoryButtons();
        leftPanel.GetComponent<SetupButtons>().SetUpButtons();
    }

    private void LoadJsonData()
    {
        string filePath = System.IO.Path.Combine(Application.streamingAssetsPath, jsonFileName);
        if (System.IO.File.Exists(filePath))
        {
            string jsonContent = System.IO.File.ReadAllText(filePath);
            aacData = JsonUtility.FromJson<AACData>(jsonContent);
        }
        else
        {
            Debug.LogError($"JSON file not found at path: {filePath}");
        }
    }

    private void ClearExistingUI()
    {
        foreach (Transform child in leftPanel.transform)
        {
            if (child.tag != "Persistent")
            {
                Destroy(child.gameObject);
            }
        }

        foreach (Transform child in rightPanel.transform)
        {
            if (child.tag != "Persistent")
            {
                Destroy(child.gameObject);
            }
        }
    }

    private void GenerateCategoryButtons()
    {
        foreach (var category in aacData.categories)
        {
            GameObject categoryButton = Instantiate(categoryButtonPrefab, leftPanel.transform);
            categoryButton.GetComponentInChildren<TextMeshProUGUI>().text = category.name;
            categoryButton.name = category.name + " button";
            
            // Create a panel for each category's options in the right panel using the prefab
            GameObject categoryPanel = Instantiate(categoryPanelPrefab, rightPanel.transform);
            categoryPanel.name = category.name + "Panel";
            categoryPanel.SetActive(false);
            categoryPanel.GetComponent<SetupButtons>().SuffixButtons[0] = rightPanelBackButton.transform;
            // Assign the targetPanel to the category button's AACSideBarButton component
            AACSideBarButton sidebarButton = categoryButton.GetComponent<AACSideBarButton>();
            if (sidebarButton != null)
            {
                sidebarButton.TargetPanel = categoryPanel;
                sidebarButton.TargetPanelBackground = rightPanel;
                
            }

            // Add listener for the category button
            //  categoryButton.GetComponent<Button>().onClick.AddListener(() => OnCategoryButtonClick(category));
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
        foreach (var option in options)
        {
            GameObject optionButton = Instantiate(optionButtonPrefab, parentPanel.transform);
            optionButton.GetComponentInChildren<TextMeshProUGUI>().text = option.name;
            optionButton.name = option.name+"Button";
            optionButton.GetComponent<AACItemButton>().apm = rightPanel.GetComponent<AACPanelManager>();
            // Check if the option has sub-options
            if (option.subOptions != null && option.subOptions.Count > 0)
            {
                // Create a panel for the sub-options using the prefab
                GameObject subOptionPanel = Instantiate(optionPanelPrefab, rightPanel.transform);
                subOptionPanel.name = option.name + "Panel";
//                subOptionPanel.GetComponent<AACItemButton>().fatherPanel = parentPanel;
                subOptionPanel.SetActive(false);
               subOptionPanel.GetComponent<SetupButtons>().SuffixButtons[0] = rightPanelBackButton.transform;
                optionButton.GetComponent<Button>().onClick.AddListener(() => {
                   optionButton.GetComponent<AACItemButton>().GoChildPanel();
                });
                optionButton.GetComponent<AACItemButton>().childrenPanel = subOptionPanel;
                // Generate sub-option buttons recursively
                GenerateOptionButtons(option.subOptions, subOptionPanel);
            }
            else
            {
               
                optionButton.GetComponent<Button>().onClick.AddListener(() => {
                    optionButton.GetComponent<AACItemButton>().GoSideOption();
                });
                // This is a leaf option, generate Add-On buttons
                GameObject addOnPanel = optionButton.transform.Find("SidePanelBackground/SidePanel").gameObject;
                GenerateAddOnButtons(option.addOns, addOnPanel);

               
            }
        }
    }

    private void GenerateAddOnButtons(List<AddOn> addOns, GameObject parentPanel)
    {
        foreach (var addOn in addOns)
        {
            GameObject addOnButton = Instantiate(addOnButtonPrefab, parentPanel.transform);
            addOnButton.GetComponentInChildren<TextMeshProUGUI>().text = addOn.name;
        }
    }

    private void OnCategoryButtonClick(Category category)
    {
        // Hide all category panels
        foreach (Transform child in rightPanel.transform)
        {
            child.gameObject.SetActive(false);
        }

        // Show the selected category panel
        Transform categoryPanel = rightPanel.transform.Find(category.name + "Panel");
        if (categoryPanel != null)
        {
            categoryPanel.gameObject.SetActive(true);
        }
    }
}
