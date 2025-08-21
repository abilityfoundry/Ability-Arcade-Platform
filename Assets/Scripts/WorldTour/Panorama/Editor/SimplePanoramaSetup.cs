using UnityEngine;
using UnityEditor;

/// <summary>
/// Simple setup wizard for the cleaned up panorama system.
/// </summary>
public class SimplePanoramaSetup : EditorWindow
{
    private string apiKey = "";
    
    [MenuItem("Tools/Panorama/Simple Setup")]
    public static void ShowWindow()
    {
        SimplePanoramaSetup window = GetWindow<SimplePanoramaSetup>("Panorama Setup");
        window.minSize = new Vector2(400, 350);
        window.Show();
    }

    private void OnGUI()
    {
        GUILayout.Label("Panorama System Setup", EditorStyles.boldLabel);
        GUILayout.Space(10);

        DrawComponents();
        GUILayout.Space(10);
        DrawGoogleAPISection();
        GUILayout.Space(10);
        DrawQuickActions();
    }

    private void DrawComponents()
    {
        EditorGUILayout.BeginVertical("box");
        GUILayout.Label("📦 Available Components", EditorStyles.boldLabel);
        
        GUILayout.Label("Core Components:");
        GUILayout.Label("• PanoramaViewer - Display any panoramic image");
        GUILayout.Label("• GoogleStreetViewReal360 - Get real Google 360° data");
        GUILayout.Label("• SimplePanoramaLook - Mouse/VR camera control");
        GUILayout.Label("• PanoramaStereoVideo - Play 360° stereo videos");
        
        EditorGUILayout.EndVertical();
    }

    private void DrawGoogleAPISection()
    {
        EditorGUILayout.BeginVertical("box");
        GUILayout.Label("🔑 Google API (Optional)", EditorStyles.boldLabel);
        
        GUILayout.Label("For GoogleStreetViewReal360 component:");
        apiKey = EditorGUILayout.TextField("API Key:", apiKey);
        
        if (GUILayout.Button("Get API Key (Google Console)"))
        {
            Application.OpenURL("https://console.cloud.google.com/apis/library/street-view-image-backend.googleapis.com");
        }
        
        if (!string.IsNullOrEmpty(apiKey) && GUILayout.Button("Apply to GoogleStreetViewReal360 Components"))
        {
            ApplyAPIKey();
        }
        
        EditorGUILayout.EndVertical();
    }

    private void DrawQuickActions()
    {
        EditorGUILayout.BeginVertical("box");
        GUILayout.Label("⚡ Quick Setup", EditorStyles.boldLabel);
        
        if (GUILayout.Button("Add PanoramaViewer to Scene"))
        {
            CreatePanoramaViewer();
        }
        
        if (GUILayout.Button("Add GoogleStreetViewReal360 to Scene"))
        {
            CreateGoogleStreetView();
        }
        

        
        if (GUILayout.Button("Add Camera Controls"))
        {
            AddCameraControls();
        }
        
        EditorGUILayout.EndVertical();
    }

    private void ApplyAPIKey()
    {
        GoogleStreetViewReal360[] components = FindObjectsOfType<GoogleStreetViewReal360>();
        
        if (components.Length == 0)
        {
            EditorUtility.DisplayDialog("No Components", "No GoogleStreetViewReal360 components found in scene.", "OK");
            return;
        }

        foreach (var component in components)
        {
            component.googleApiKey = apiKey;
            EditorUtility.SetDirty(component);
        }

        EditorUtility.DisplayDialog("Success", $"API key applied to {components.Length} component(s).", "OK");
    }

    private void CreatePanoramaViewer()
    {
        GameObject go = new GameObject("PanoramaViewer");
        var viewer = go.AddComponent<PanoramaViewer>();
        
        // Try to find existing PanoTest material
        string[] guids = AssetDatabase.FindAssets("PanoTest t:Material");
        if (guids.Length > 0)
        {
            string path = AssetDatabase.GUIDToAssetPath(guids[0]);
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            viewer.skyboxPanoramic = mat;
        }
        
        Selection.activeGameObject = go;
        EditorUtility.DisplayDialog("Created", "PanoramaViewer added to scene!", "OK");
    }

    private void CreateGoogleStreetView()
    {
        GameObject go = new GameObject("GoogleStreetViewReal360");
        var streetView = go.AddComponent<GoogleStreetViewReal360>();
        
        if (!string.IsNullOrEmpty(apiKey))
        {
            streetView.googleApiKey = apiKey;
        }
        
        // Try to find existing PanoTest material
        string[] guids = AssetDatabase.FindAssets("PanoTest t:Material");
        if (guids.Length > 0)
        {
            string path = AssetDatabase.GUIDToAssetPath(guids[0]);
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            streetView.skyboxMaterial = mat;
        }
        
        Selection.activeGameObject = go;
        EditorUtility.DisplayDialog("Created", "GoogleStreetViewReal360 added to scene!", "OK");
    }



    private void AddCameraControls()
    {
        Camera mainCam = Camera.main;
        if (mainCam == null)
        {
            EditorUtility.DisplayDialog("No Camera", "No main camera found in scene.", "OK");
            return;
        }

        var lookControl = mainCam.GetComponent<SimplePanoramaLook>();
        if (lookControl == null)
        {
            lookControl = mainCam.gameObject.AddComponent<SimplePanoramaLook>();
            lookControl.targetCamera = mainCam.transform;
            
            EditorUtility.DisplayDialog("Added", "SimplePanoramaLook added to main camera!", "OK");
        }
        else
        {
            EditorUtility.DisplayDialog("Already Exists", "SimplePanoramaLook already on main camera.", "OK");
        }
    }
}
