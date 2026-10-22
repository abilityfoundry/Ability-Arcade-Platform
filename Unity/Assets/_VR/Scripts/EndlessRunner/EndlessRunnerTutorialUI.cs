using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// Endless Runner Tutorial UI Configuration
/// Provides tutorial UI prefab setup and style configuration
/// </summary>
public class EndlessRunnerTutorialUI : MonoBehaviour
{
    [Header("UI Prefab Settings")]
    public GameObject tutorialPanelPrefab;
    public GameObject tutorialStepPrefab;
    
    [Header("UI Style Configuration")]
    public Color primaryColor = new Color(0.2f, 0.6f, 1f, 1f);
    public Color secondaryColor = new Color(1f, 0.8f, 0.2f, 1f);
    public Color backgroundColor = new Color(0f, 0f, 0f, 0.8f);
    public Color textColor = Color.white;
    
    [Header("Font Settings")]
    public TMP_FontAsset titleFont;
    public TMP_FontAsset descriptionFont;
    public TMP_FontAsset instructionFont;
    
    [Header("Animation Settings")]
    public float fadeInDuration = 0.5f;
    public float fadeOutDuration = 0.3f;
    public float scaleAnimationDuration = 0.5f;
    
    /// <summary>
    /// Create tutorial UI prefab
    /// </summary>
    [ContextMenu("Create Tutorial UI Prefab")]
    public void CreateTutorialUIPrefab()
    {
        // Create main panel
        GameObject tutorialPanel = new GameObject("TutorialPanel");
        tutorialPanel.transform.SetParent(transform);
        
        // Add Canvas component
        Canvas canvas = tutorialPanel.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 1000; // Ensure it's on top
        
        // Add CanvasScaler
        CanvasScaler scaler = tutorialPanel.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        
        // Add GraphicRaycaster
        tutorialPanel.AddComponent<GraphicRaycaster>();
        
        // Create background
        GameObject background = CreateBackground(tutorialPanel);
        
        // Create content container
        GameObject contentContainer = CreateContentContainer(tutorialPanel);
        
        // Create title
        GameObject title = CreateTitle(contentContainer);
        
        // Create description
        GameObject description = CreateDescription(contentContainer);
        
        // Create instruction
        GameObject instruction = CreateInstruction(contentContainer);
        
        // Create button container
        GameObject buttonContainer = CreateButtonContainer(contentContainer);
        
        // Create continue button
        GameObject continueButton = CreateContinueButton(buttonContainer);
        
        // Create skip button
        GameObject skipButton = CreateSkipButton(buttonContainer);
        
        // Set EndlessRunnerTutorial component references
        EndlessRunnerTutorial tutorial = GetComponent<EndlessRunnerTutorial>();
        if (tutorial != null)
        {
            tutorial.tutorialPanel = tutorialPanel;
            tutorial.tutorialTitle = title.GetComponent<TextMeshProUGUI>();
            tutorial.tutorialDescription = description.GetComponent<TextMeshProUGUI>();
            tutorial.tutorialInstruction = instruction.GetComponent<TextMeshProUGUI>();
         
        }
        
        Debug.Log("Tutorial UI prefab created successfully!");
    }
    
    /// <summary>
    /// Create background
    /// </summary>
    private GameObject CreateBackground(GameObject parent)
    {
        GameObject background = new GameObject("Background");
        background.transform.SetParent(parent.transform, false);
        
        Image bgImage = background.AddComponent<Image>();
        bgImage.color = backgroundColor;
        
        RectTransform rect = background.GetComponent<RectTransform>();
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
        
        return background;
    }
    
    /// <summary>
    /// Create content container
    /// </summary>
    private GameObject CreateContentContainer(GameObject parent)
    {
        GameObject container = new GameObject("ContentContainer");
        container.transform.SetParent(parent.transform, false);
        
        RectTransform rect = container.AddComponent<RectTransform>();
        rect.anchorMin = new Vector2(0.1f, 0.1f);
        rect.anchorMax = new Vector2(0.9f, 0.9f);
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
        
        // Add vertical layout component
        VerticalLayoutGroup layout = container.AddComponent<VerticalLayoutGroup>();
        layout.spacing = 20f;
        layout.padding = new RectOffset(30, 30, 30, 30);
        layout.childAlignment = TextAnchor.MiddleCenter;
        layout.childControlHeight = true;
        layout.childControlWidth = true;
        layout.childForceExpandHeight = false;
        layout.childForceExpandWidth = false;
        
        return container;
    }
    
    /// <summary>
    /// Create title
    /// </summary>
    private GameObject CreateTitle(GameObject parent)
    {
        GameObject title = new GameObject("Title");
        title.transform.SetParent(parent.transform, false);
        
        TextMeshProUGUI titleText = title.AddComponent<TextMeshProUGUI>();
        titleText.text = "Tutorial Title";
        titleText.fontSize = 48f;
        titleText.fontStyle = FontStyles.Bold;
        titleText.color = primaryColor;
        titleText.alignment = TextAlignmentOptions.Center;
        
        if (titleFont != null)
            titleText.font = titleFont;
        
        RectTransform rect = title.GetComponent<RectTransform>();
        rect.sizeDelta = new Vector2(0, 80);
        
        return title;
    }
    
    /// <summary>
    /// Create description
    /// </summary>
    private GameObject CreateDescription(GameObject parent)
    {
        GameObject description = new GameObject("Description");
        description.transform.SetParent(parent.transform, false);
        
        TextMeshProUGUI descText = description.AddComponent<TextMeshProUGUI>();
        descText.text = "Tutorial description content";
        descText.fontSize = 24f;
        descText.color = textColor;
        descText.alignment = TextAlignmentOptions.Center;
        descText.enableWordWrapping = true;
        
        if (descriptionFont != null)
            descText.font = descriptionFont;
        
        RectTransform rect = description.GetComponent<RectTransform>();
        rect.sizeDelta = new Vector2(0, 120);
        
        return description;
    }
    
    /// <summary>
    /// Create instruction
    /// </summary>
    private GameObject CreateInstruction(GameObject parent)
    {
        GameObject instruction = new GameObject("Instruction");
        instruction.transform.SetParent(parent.transform, false);
        
        TextMeshProUGUI instText = instruction.AddComponent<TextMeshProUGUI>();
        instText.text = "Operation Instructions";
        instText.fontSize = 32f;
        instText.fontStyle = FontStyles.Bold;
        instText.color = secondaryColor;
        instText.alignment = TextAlignmentOptions.Center;
        
        if (instructionFont != null)
            instText.font = instructionFont;
        
        RectTransform rect = instruction.GetComponent<RectTransform>();
        rect.sizeDelta = new Vector2(0, 60);
        
        return instruction;
    }
    
    /// <summary>
    /// Create button container
    /// </summary>
    private GameObject CreateButtonContainer(GameObject parent)
    {
        GameObject container = new GameObject("ButtonContainer");
        container.transform.SetParent(parent.transform, false);
        
        RectTransform rect = container.AddComponent<RectTransform>();
        rect.sizeDelta = new Vector2(0, 80);
        
        // Add horizontal layout component
        HorizontalLayoutGroup layout = container.AddComponent<HorizontalLayoutGroup>();
        layout.spacing = 20f;
        layout.childAlignment = TextAnchor.MiddleCenter;
        layout.childControlHeight = true;
        layout.childControlWidth = true;
        layout.childForceExpandHeight = false;
        layout.childForceExpandWidth = false;
        
        return container;
    }
    
    /// <summary>
    /// Create continue button
    /// </summary>
    private GameObject CreateContinueButton(GameObject parent)
    {
        GameObject button = new GameObject("ContinueButton");
        button.transform.SetParent(parent.transform, false);
        
        Image buttonImage = button.AddComponent<Image>();
        buttonImage.color = primaryColor;
        
        Button buttonComponent = button.AddComponent<Button>();
        
        // Create button text
        GameObject textObj = new GameObject("Text");
        textObj.transform.SetParent(button.transform, false);
        
        TextMeshProUGUI buttonText = textObj.AddComponent<TextMeshProUGUI>();
        buttonText.text = XogoCopy.Get("common.continue");
        buttonText.fontSize = 24f;
        buttonText.color = Color.white;
        buttonText.alignment = TextAlignmentOptions.Center;
        
        RectTransform textRect = textObj.GetComponent<RectTransform>();
        textRect.anchorMin = Vector2.zero;
        textRect.anchorMax = Vector2.one;
        textRect.offsetMin = Vector2.zero;
        textRect.offsetMax = Vector2.zero;
        
        RectTransform buttonRect = button.GetComponent<RectTransform>();
        buttonRect.sizeDelta = new Vector2(200, 60);
        
        return button;
    }
    
    /// <summary>
    /// Create skip button
    /// </summary>
    private GameObject CreateSkipButton(GameObject parent)
    {
        GameObject button = new GameObject("SkipButton");
        button.transform.SetParent(parent.transform, false);
        
        Image buttonImage = button.AddComponent<Image>();
        buttonImage.color = new Color(0.5f, 0.5f, 0.5f, 1f);
        
        Button buttonComponent = button.AddComponent<Button>();
        
        // Create button text
        GameObject textObj = new GameObject("Text");
        textObj.transform.SetParent(button.transform, false);
        
        TextMeshProUGUI buttonText = textObj.AddComponent<TextMeshProUGUI>();
        buttonText.text = XogoCopy.Get(XogoCopy.Key.Skip);
        buttonText.fontSize = 24f;
        buttonText.color = Color.white;
        buttonText.alignment = TextAlignmentOptions.Center;
        
        RectTransform textRect = textObj.GetComponent<RectTransform>();
        textRect.anchorMin = Vector2.zero;
        textRect.anchorMax = Vector2.one;
        textRect.offsetMin = Vector2.zero;
        textRect.offsetMax = Vector2.zero;
        
        RectTransform buttonRect = button.GetComponent<RectTransform>();
        buttonRect.sizeDelta = new Vector2(200, 60);
        
        return button;
    }
    
    /// <summary>
    /// Apply UI style
    /// </summary>
    [ContextMenu("Apply UI Style")]
    public void ApplyUIStyle()
    {
        EndlessRunnerTutorial tutorial = GetComponent<EndlessRunnerTutorial>();
        if (tutorial == null) return;
        
        // Apply background color
        if (tutorial.tutorialPanel != null)
        {
            Image bgImage = tutorial.tutorialPanel.GetComponentInChildren<Image>();
            if (bgImage != null)
            {
                bgImage.color = backgroundColor;
            }
        }
        
        // Apply text colors
        if (tutorial.tutorialTitle != null)
        {
            tutorial.tutorialTitle.color = primaryColor;
            if (titleFont != null)
                tutorial.tutorialTitle.font = titleFont;
        }
        
        if (tutorial.tutorialDescription != null)
        {
            tutorial.tutorialDescription.color = textColor;
            if (descriptionFont != null)
                tutorial.tutorialDescription.font = descriptionFont;
        }
        
        if (tutorial.tutorialInstruction != null)
        {
            tutorial.tutorialInstruction.color = secondaryColor;
            if (instructionFont != null)
                tutorial.tutorialInstruction.font = instructionFont;
        }
        
        Debug.Log("UI style applied successfully!");
    }
} 