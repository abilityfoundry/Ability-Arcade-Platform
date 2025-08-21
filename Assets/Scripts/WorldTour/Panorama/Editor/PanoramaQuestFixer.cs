using UnityEngine;
using UnityEditor;
using UnityEngine.Rendering;
using System.Collections.Generic;
using System.Linq;

/// <summary>
/// Editor utility to fix common Quest/Android panorama display issues.
/// Automatically ensures Skybox/Panoramic shader is included in builds.
/// </summary>
public class PanoramaQuestFixer : EditorWindow
{
    [MenuItem("Tools/Panorama/Quest Fixer")]
    public static void ShowWindow()
    {
        GetWindow<PanoramaQuestFixer>("Panorama Quest Fixer");
    }

    private void OnGUI()
    {
        GUILayout.Label("Quest 3 Panorama Troubleshooting", EditorStyles.boldLabel);
        GUILayout.Space(10);

        if (GUILayout.Button("Fix Always Included Shaders"))
        {
            FixAlwaysIncludedShaders();
        }

        GUILayout.Space(5);
        if (GUILayout.Button("Check StreamingAssets Structure"))
        {
            CheckStreamingAssetsStructure();
        }

        GUILayout.Space(5);
        if (GUILayout.Button("Validate Panorama Materials"))
        {
            ValidatePanoramaMaterials();
        }

        GUILayout.Space(10);
        GUILayout.Label("Manual Checks:", EditorStyles.boldLabel);
        GUILayout.Label("1. Ensure images are in Assets/StreamingAssets/panos/");
        GUILayout.Label("2. Image resolution should be ≤ 4096x2048");
        GUILayout.Label("3. Check console for runtime errors on Quest");
        GUILayout.Label("4. Verify material uses Skybox/Panoramic shader");
    }

    private void FixAlwaysIncludedShaders()
    {
        var graphicsSettings = AssetDatabase.LoadAssetAtPath<GraphicsSettings>("ProjectSettings/GraphicsSettings.asset");
        if (graphicsSettings == null)
        {
            Debug.LogError("Could not load GraphicsSettings asset");
            return;
        }

        var serializedObject = new SerializedObject(graphicsSettings);
        var alwaysIncludedShaders = serializedObject.FindProperty("m_AlwaysIncludedShaders");

        var panoramicShader = Shader.Find("Skybox/Panoramic");
        if (panoramicShader == null)
        {
            Debug.LogError("Skybox/Panoramic shader not found!");
            return;
        }

        // Check if already included
        bool alreadyIncluded = false;
        for (int i = 0; i < alwaysIncludedShaders.arraySize; i++)
        {
            var shaderProperty = alwaysIncludedShaders.GetArrayElementAtIndex(i);
            if (shaderProperty.objectReferenceValue == panoramicShader)
            {
                alreadyIncluded = true;
                break;
            }
        }

        if (!alreadyIncluded)
        {
            alwaysIncludedShaders.arraySize++;
            var newElement = alwaysIncludedShaders.GetArrayElementAtIndex(alwaysIncludedShaders.arraySize - 1);
            newElement.objectReferenceValue = panoramicShader;
            serializedObject.ApplyModifiedProperties();
            Debug.Log("✓ Added Skybox/Panoramic to Always Included Shaders");
        }
        else
        {
            Debug.Log("✓ Skybox/Panoramic already in Always Included Shaders");
        }
    }

    private void CheckStreamingAssetsStructure()
    {
        string streamingAssetsPath = Application.streamingAssetsPath;
        string panosPath = System.IO.Path.Combine(streamingAssetsPath, "panos");

        if (!System.IO.Directory.Exists(panosPath))
        {
            Debug.LogWarning("Directory does not exist: " + panosPath);
            Debug.Log("Creating directory: " + panosPath);
            System.IO.Directory.CreateDirectory(panosPath);
            AssetDatabase.Refresh();
            return;
        }

        var files = System.IO.Directory.GetFiles(panosPath, "*.*", System.IO.SearchOption.TopDirectoryOnly)
            .Where(f => f.EndsWith(".jpg", System.StringComparison.OrdinalIgnoreCase) || 
                       f.EndsWith(".png", System.StringComparison.OrdinalIgnoreCase))
            .ToArray();

        if (files.Length == 0)
        {
            Debug.LogWarning("No image files found in: " + panosPath);
            Debug.Log("Please add your panorama images (jpg/png) to Assets/StreamingAssets/panos/");
        }
        else
        {
            Debug.Log($"✓ Found {files.Length} image(s) in StreamingAssets/panos:");
            foreach (var file in files)
            {
                var fileName = System.IO.Path.GetFileName(file);
                var fileInfo = new System.IO.FileInfo(file);
                Debug.Log($"  - {fileName} ({fileInfo.Length / 1024}KB)");
            }
        }
    }

    private void ValidatePanoramaMaterials()
    {
        var panoramaViewers = FindObjectsOfType<PanoramaViewer>();
        var googleStreetViews = FindObjectsOfType<GoogleStreetViewReal360>();

        Debug.Log($"Found {panoramaViewers.Length} PanoramaViewer(s) and {googleStreetViews.Length} GoogleStreetViewReal360(s) in scene");

        foreach (var viewer in panoramaViewers)
        {
            if (viewer.skyboxPanoramic == null)
            {
                Debug.LogWarning($"PanoramaViewer on '{viewer.gameObject.name}' has no skyboxPanoramic material assigned!");
                continue;
            }

            if (viewer.skyboxPanoramic.shader.name != "Skybox/Panoramic")
            {
                Debug.LogWarning($"Material '{viewer.skyboxPanoramic.name}' does not use Skybox/Panoramic shader (uses {viewer.skyboxPanoramic.shader.name})");
            }
            else
            {
                Debug.Log($"✓ PanoramaViewer on '{viewer.gameObject.name}' has valid material setup");
            }
        }

        foreach (var streetView in googleStreetViews)
        {
            if (streetView.skyboxMaterial == null)
            {
                Debug.LogWarning($"GoogleStreetViewReal360 on '{streetView.gameObject.name}' has no skyboxMaterial assigned!");
            }
            else if (streetView.skyboxMaterial.shader.name != "Skybox/Panoramic")
            {
                Debug.LogWarning($"Material '{streetView.skyboxMaterial.name}' does not use Skybox/Panoramic shader (uses {streetView.skyboxMaterial.shader.name})");
            }
            else
            {
                Debug.Log($"✓ GoogleStreetViewReal360 on '{streetView.gameObject.name}' has valid material setup");
            }
        }
    }
}
