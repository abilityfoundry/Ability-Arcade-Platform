using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(GoogleStreetViewReal360))]
public class GoogleStreetViewReal360Editor : Editor
{
    private bool showNeighbors = true;

    public override void OnInspectorGUI()
    {
        // 默认检查器
        DrawDefaultInspector();

        var script = (GoogleStreetViewReal360)target;

        EditorGUILayout.Space();
        EditorGUILayout.LabelField("当前 PanoId", EditorStyles.boldLabel);
        using (new EditorGUILayout.HorizontalScope())
        {
            string pid = script.CurrentPanoId ?? string.Empty;
            EditorGUILayout.SelectableLabel(pid, GUILayout.Height(16));
            using (new EditorGUI.DisabledScope(string.IsNullOrEmpty(pid)))
            {
                if (GUILayout.Button("复制", GUILayout.Width(48)))
                {
                    EditorGUIUtility.systemCopyBuffer = pid;
                }
            }
        }

        EditorGUILayout.Space();
        showNeighbors = EditorGUILayout.Foldout(showNeighbors, "Neighbors (可快速跳转)", true);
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
                    if (GUILayout.Button("跳转", GUILayout.Width(60)))
                    {
                        script.NavigateToNeighbor(i);
                    }
                    EditorGUILayout.EndHorizontal();
                    EditorGUILayout.EndVertical();
                }
            }
            else
            {
                EditorGUILayout.HelpBox("当前无可用邻居链接（需在运行时并成功加载元数据后出现）。", MessageType.Info);
            }
        }

        if (!Application.isPlaying)
        {
            EditorGUILayout.HelpBox("进入 Play 模式后可点击上方按钮跳转到邻居全景。", MessageType.None);
        }

        // 轻微刷新，便于邻居更新后及时重绘
        if (Event.current != null && Event.current.type == EventType.Layout)
        {
            Repaint();
        }
    }
}


