using UnityEngine;
using UnityEditor;
using System.IO;

/// <summary>
/// Setup wizard for Google Street View API integration.
/// Helps configure API keys and provides setup instructions.
/// </summary>
public class GoogleAPISetupWizard : EditorWindow
{
    private string apiKey = "";
    private bool showInstructions = true;
    
    [MenuItem("Tools/Panorama/Google API Setup Wizard")]
    public static void ShowWindow()
    {
        GoogleAPISetupWizard window = GetWindow<GoogleAPISetupWizard>("Google API Setup");
        window.minSize = new Vector2(500, 600);
        window.Show();
    }

    private void OnGUI()
    {
        GUILayout.Label("Google Street View API Setup", EditorStyles.boldLabel);
        GUILayout.Space(10);

        if (showInstructions)
        {
            DrawInstructions();
        }

        GUILayout.Space(10);
        DrawAPIKeySection();
        
        GUILayout.Space(10);
        DrawTestSection();
        
        GUILayout.Space(10);
        DrawQuickSetupSection();
    }

    private void DrawInstructions()
    {
        EditorGUILayout.BeginVertical("box");
        GUILayout.Label("📋 Setup Instructions", EditorStyles.boldLabel);
        
        GUILayout.Label("1. Get Google API Key:", EditorStyles.boldLabel);
        GUILayout.Label("   • Go to: https://console.cloud.google.com/");
        GUILayout.Label("   • Create a new project or select existing one");
        GUILayout.Label("   • Enable 'Street View Static API'");
        GUILayout.Label("   • Create credentials (API Key)");
        GUILayout.Label("   • Copy the API key");
        
        GUILayout.Space(5);
        GUILayout.Label("2. Free Tier Limits:", EditorStyles.boldLabel);
        GUILayout.Label("   • $200 free credit per month");
        GUILayout.Label("   • ~28,000 Street View requests");
        GUILayout.Label("   • Perfect for testing and small projects");
        
        GUILayout.Space(5);
        GUILayout.Label("3. Usage Tips:", EditorStyles.boldLabel);
        GUILayout.Label("   • Cache images to reduce API calls");
        GUILayout.Label("   • Use smaller image sizes (640x640) for testing");
        GUILayout.Label("   • Enable billing account (required even for free tier)");
        
        GUILayout.Space(5);
        if (GUILayout.Button("Open Google Cloud Console"))
        {
            Application.OpenURL("https://console.cloud.google.com/");
        }
        
        showInstructions = !GUILayout.Toggle(!showInstructions, "Hide Instructions");
        EditorGUILayout.EndVertical();
    }

    private void DrawAPIKeySection()
    {
        EditorGUILayout.BeginVertical("box");
        GUILayout.Label("🔑 API Key Configuration", EditorStyles.boldLabel);
        
        GUILayout.Label("Enter your Google Maps Platform API Key:");
        apiKey = EditorGUILayout.TextField("API Key:", apiKey);
        
        if (string.IsNullOrEmpty(apiKey))
        {
            EditorGUILayout.HelpBox("API Key is required for Google Street View integration.", MessageType.Warning);
        }
        else
        {
            EditorGUILayout.HelpBox("✓ API Key entered. Remember to keep it secure!", MessageType.Info);
        }
        
        GUILayout.Space(5);
        
        if (GUILayout.Button("Save API Key to GoogleStreetViewReal360"))
        {
            SaveAPIKeyToComponents();
        }
        
        if (GUILayout.Button("Create API Key Storage ScriptableObject"))
        {
            CreateAPIKeyStorage();
        }
        
        EditorGUILayout.EndVertical();
    }

    private void DrawTestSection()
    {
        EditorGUILayout.BeginVertical("box");
        GUILayout.Label("🧪 Test API Connection", EditorStyles.boldLabel);
        
        GUILayout.Label("Test URL (Times Square, NYC):");
        string testUrl = $"https://maps.googleapis.com/maps/api/streetview?size=400x400&location=40.7580,-73.9855&key={apiKey}";
        
        EditorGUILayout.SelectableLabel(testUrl, EditorStyles.textField, GUILayout.Height(40));
        
        if (GUILayout.Button("Open Test URL in Browser"))
        {
            if (string.IsNullOrEmpty(apiKey))
            {
                EditorUtility.DisplayDialog("Error", "Please enter your API key first.", "OK");
            }
            else
            {
                Application.OpenURL(testUrl);
            }
        }
        
        EditorGUILayout.HelpBox("If the test URL shows a street view image, your API key is working correctly!", MessageType.Info);
        EditorGUILayout.EndVertical();
    }

    private void DrawQuickSetupSection()
    {
        EditorGUILayout.BeginVertical("box");
        GUILayout.Label("⚡ Quick Setup", EditorStyles.boldLabel);
        
        if (GUILayout.Button("Create Complete Street View Scene"))
        {
            CreateStreetViewScene();
        }
        
        if (GUILayout.Button("Add Street View Components to Current Scene"))
        {
            AddComponentsToCurrentScene();
        }
        
        GUILayout.Space(5);
        GUILayout.Label("Sample Locations:", EditorStyles.boldLabel);
        
        if (GUILayout.Button("Load Famous Landmarks"))
        {
            LoadSampleLocations();
        }
        
        EditorGUILayout.EndVertical();
    }

    private void SaveAPIKeyToComponents()
    {
        if (string.IsNullOrEmpty(apiKey))
        {
            EditorUtility.DisplayDialog("Error", "Please enter your API key first.", "OK");
            return;
        }

        GoogleStreetViewReal360[] loaders = FindObjectsOfType<GoogleStreetViewReal360>();
        
        if (loaders.Length == 0)
        {
            EditorUtility.DisplayDialog("No Components Found", "No GoogleStreetViewReal360 components found in the scene.", "OK");
            return;
        }

        foreach (var loader in loaders)
        {
            loader.googleApiKey = apiKey;
            EditorUtility.SetDirty(loader);
        }

        AssetDatabase.SaveAssets();
        EditorUtility.DisplayDialog("Success", $"API key saved to {loaders.Length} GoogleStreetViewReal360 component(s).", "OK");
    }

    private void CreateAPIKeyStorage()
    {
        string script = @"using UnityEngine;

[CreateAssetMenu(fileName = ""GoogleAPIConfig"", menuName = ""Panorama/Google API Config"")]
public class GoogleAPIConfig : ScriptableObject
{
    [Header(""Google Maps Platform"")]
    [Tooltip(""Your Google Maps Platform API Key"")]
    public string apiKey = """";
    
    [Header(""Default Settings"")]
    public int defaultImageWidth = 640;
    public int defaultImageHeight = 640;
    public float defaultFieldOfView = 90f;
    public bool enableCaching = true;
}";

        string path = "Assets/_VR/Scripts/WorldTour/Panorama/GoogleAPIConfig.cs";
        File.WriteAllText(path, script);
        AssetDatabase.Refresh();
        
        EditorUtility.DisplayDialog("Created", $"GoogleAPIConfig.cs created at {path}\nYou can now create a ScriptableObject from the Assets menu.", "OK");
    }

    private void CreateStreetViewScene()
    {
        // Create new scene
        var scene = UnityEditor.SceneManagement.EditorSceneManager.NewScene(
            UnityEditor.SceneManagement.NewSceneSetup.DefaultGameObjects, 
            UnityEditor.SceneManagement.NewSceneMode.Single);

        // Create Street View Loader
        GameObject streetViewGO = new GameObject("Google Street View Real360");
        var loader = streetViewGO.AddComponent<GoogleStreetViewReal360>();
        loader.googleApiKey = apiKey;

        // Create Skybox Material
        Material skyboxMat = new Material(Shader.Find("Skybox/Panoramic"));
        skyboxMat.name = "Street View Skybox";
        
        string matPath = "Assets/Materials/StreetViewSkybox.mat";
        Directory.CreateDirectory(Path.GetDirectoryName(matPath));
        AssetDatabase.CreateAsset(skyboxMat, matPath);
        
        loader.skyboxMaterial = skyboxMat;

        // Setup camera for VR if XR is detected
        Camera mainCam = Camera.main;
        if (mainCam != null)
        {
            mainCam.gameObject.AddComponent<SimplePanoramaLook>();
        }

        EditorUtility.DisplayDialog("Scene Created", "Street View scene created with all necessary components!", "OK");
    }

    private void AddComponentsToCurrentScene()
    {
        if (FindObjectOfType<GoogleStreetViewReal360>() != null)
        {
            EditorUtility.DisplayDialog("Already Exists", "GoogleStreetViewReal360 already exists in the scene.", "OK");
            return;
        }

        CreateStreetViewScene();
    }

    private void LoadSampleLocations()
    {
        GoogleStreetViewReal360 streetView = FindObjectOfType<GoogleStreetViewReal360>();
        
        if (streetView == null)
        {
            EditorUtility.DisplayDialog("No Street View Component", "Please create a GoogleStreetViewReal360 component first.", "OK");
            return;
        }

        // Load Times Square as sample
        streetView.latitude = 40.7580;
        streetView.longitude = -73.9855;
        
        EditorUtility.SetDirty(streetView);
        EditorUtility.DisplayDialog("Sample Location Loaded", "Times Square coordinates loaded into GoogleStreetViewReal360!", "OK");
    }
}
