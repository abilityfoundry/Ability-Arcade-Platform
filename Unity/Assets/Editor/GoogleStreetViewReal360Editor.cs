using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(GoogleStreetViewReal360))]
public class GoogleStreetViewReal360Editor : Editor
{
    private bool showNeighbors = true;

    public override void OnInspectorGUI()
    {
        // Default inspector
        DrawDefaultInspector();

        var script = (GoogleStreetViewReal360)target;

        EditorGUILayout.Space();
        EditorGUILayout.LabelField("Current PanoId", EditorStyles.boldLabel);
        using (new EditorGUILayout.HorizontalScope())
        {
            string pid = script.CurrentPanoId ?? string.Empty;
            EditorGUILayout.SelectableLabel(pid, GUILayout.Height(16));
            using (new EditorGUI.DisabledScope(string.IsNullOrEmpty(pid)))
            {
                if (GUILayout.Button("Copy", GUILayout.Width(48)))
                {
                    EditorGUIUtility.systemCopyBuffer = pid;
                }
            }
        }

        EditorGUILayout.Space();
        showNeighbors = EditorGUILayout.Foldout(showNeighbors, "Neighbors (quick navigation)", true);
        if (!showNeighbors) return;

        using (new EditorGUI.DisabledScope(!Application.isPlaying))
        {
            if (script.neighborLinks != null && script.neighborLinks.Count > 0)
            {
                for (int i = 0; i < script.neighborLinks.Count; i++)
                {
                    var link = script.neighborLinks[i];
                    EditorGUILayout.BeginVertical("box");
                    EditorGUILayout.BeginHorizontal();
                    EditorGUILayout.LabelField($"#{i}", GUILayout.Width(28));
                    EditorGUILayout.LabelField($"Heading: {link.heading:F1}°", GUILayout.Width(120));
                    string pid = string.IsNullOrEmpty(link.panoId) ? "<no panoId>" : link.panoId;
                    if (pid.Length > 22) pid = pid.Substring(0, 22) + "…";
                    EditorGUILayout.LabelField($"panoId: {pid}");
                    if (GUILayout.Button("Go", GUILayout.Width(60)))
                    {
                        script.NavigateToNeighbor(i);
                    }
                    EditorGUILayout.EndHorizontal();
                    EditorGUILayout.EndVertical();
                }
            }
            else
            {
                EditorGUILayout.HelpBox("No neighbor links available. They appear at runtime after metadata loads successfully.", MessageType.Info);
            }
        }

        if (!Application.isPlaying)
        {
            EditorGUILayout.HelpBox("Enter Play mode to use the buttons above to navigate to neighboring panoramas.", MessageType.None);
        }

        // Refresh to repaint promptly when neighbors change
        if (Event.current != null && Event.current.type == EventType.Layout)
        {
            Repaint();
        }
    }
}


