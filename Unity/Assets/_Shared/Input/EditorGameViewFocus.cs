using UnityEngine;

/// <summary>
/// Editor-only helper: the Input System ignores keyboard/mouse while the Game
/// view is unfocused. Calibration's hold step needs a sustained press, so we
/// pull focus back onto the Game view when that step starts.
/// </summary>
public static class EditorGameViewFocus
{
    public static void FocusIfNeeded()
    {
#if UNITY_EDITOR
        if (!Application.isPlaying)
        {
            return;
        }

        // Delay one editor tick so panel swaps / layout rebuilds finish first.
        UnityEditor.EditorApplication.delayCall += FocusGameView;
#endif
    }

#if UNITY_EDITOR
    private static void FocusGameView()
    {
        System.Type gameViewType = typeof(UnityEditor.EditorWindow).Assembly.GetType("UnityEditor.GameView");
        if (gameViewType == null)
        {
            return;
        }

        UnityEditor.EditorWindow window = UnityEditor.EditorWindow.GetWindow(gameViewType);
        if (window != null)
        {
            window.Focus();
        }
    }
#endif
}
