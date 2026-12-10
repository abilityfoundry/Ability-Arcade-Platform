using System.Collections.Generic;
using Unity.XR.CoreUtils;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.InputSystem.XR;
using UnityEngine.SceneManagement;
using UnityEngine.XR;

/// <summary>
/// Draws a cartoon glove and a line from the tracked controller.
/// The line focuses a <see cref="BaseButton"/>, or in item play a <see cref="GameItems"/>,
/// only when what it points at changes. It never confirms. Play modes driven by a raw
/// press are left alone.
/// </summary>
public class ControllerRayPointer : MonoBehaviour
{
    private const float MaxDistance = 6f;
    private const float IdleLength = 1.15f;

    private readonly RayFocusTracker focus = new RayFocusTracker();
    private GameObject hand;
    private LineRenderer line;
    private XROrigin origin;
    private int originScene = int.MinValue;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Boot()
    {
        SceneManager.sceneLoaded -= OnScene;
        SceneManager.sceneLoaded += OnScene;
        OnScene(SceneManager.GetActiveScene(), LoadSceneMode.Single);
    }

    private static void OnScene(Scene scene, LoadSceneMode mode)
    {
        if (!Application.isPlaying || XogoShell.SceneIsFlat(scene))
        {
            return;
        }
        if (FindAnyObjectByType<ControllerRayPointer>() != null)
        {
            return;
        }
        var host = new GameObject("Controller Ray");
        DontDestroyOnLoad(host);
        host.AddComponent<ControllerRayPointer>();
    }

    private void Update()
    {
        if (XogoShell.IsFlat)
        {
            Hide();
            return;
        }

        RaySelectionMenu.Tick();
        if (!RaySelection.Enabled || InCalibration() ||
            !TryPose(out Vector3 position, out Quaternion rotation, out bool leftHand))
        {
            focus.Clear();
            Hide();
            return;
        }

        Show();
        hand.transform.SetPositionAndRotation(position, rotation);
        CartoonPointingGlove.SetHandedness(hand.transform.Find(CartoonPointingGlove.GloveName), leftHand);
        GameObject hit = null;
        float distance = IdleLength;
        var ray = new Ray(position, rotation * Vector3.forward);
        if (CanMoveFocus() && InputProfile.currentGameInputMode == InputProfile.GameInputMode.Regular)
        {
            GameItems item = GameItems.UnderRay(ray, MaxDistance, out distance);
            hit = item != null ? item.gameObject : null;
            if (focus.Consume(hit, GameManager.currentItem))
            {
                GameItems.Focus(item);
            }
        }
        else if (CanMoveFocus())
        {
            hit = ClosestButton(ray, out distance);
            // Next and Last already define which button can become current. The ray only moves among those.
            GameObject current = GameManager.currentButton;
            GameObject focusTarget = OnCurrentLoop(current, hit) ? hit : null;
            if (focus.Consume(focusTarget, current))
            {
                GameplayInput.FocusButton(focusTarget);
                Narration.SpeakCurrentButton();
            }
        }
        else
        {
            focus.Clear();
        }
        DrawLine(position, rotation * Vector3.forward, hit != null ? distance : IdleLength);
    }

    private static bool InCalibration()
    {
        return BindingCalibrator.Instance != null &&
               BindingCalibrator.Instance.CurrentSettingState != BindingCalibrator.SettingState.Finished;
    }

    /// <summary>
    /// True when <paramref name="hit"/> is the current button or one Next can reach from it.
    /// </summary>
    private static bool OnCurrentLoop(GameObject current, GameObject hit)
    {
        if (hit == null)
        {
            return false;
        }
        if (current == null || hit == current)
        {
            return true;
        }
        if (!current.TryGetComponent(out BaseButton button))
        {
            return false;
        }
        BaseButton start = button;
        for (int guard = 0; guard < 64; guard++)
        {
            if (button.NextButton == null)
            {
                return false;
            }
            if (button.NextButton == hit)
            {
                return true;
            }
            if (!button.NextButton.TryGetComponent(out BaseButton next) || next == start)
            {
                return false;
            }
            button = next;
        }
        return false;
    }

    private static bool CanMoveFocus()
    {
        if (InputProfile.isAnimating)
        {
            return false;
        }
        InputProfile.GameInputMode mode = InputProfile.currentGameInputMode;
        return mode != InputProfile.GameInputMode.OneTap &&
               mode != InputProfile.GameInputMode.MultiReact;
    }

    private bool TryPose(out Vector3 position, out Quaternion rotation, out bool leftHand)
    {
        position = default;
        rotation = Quaternion.identity;
        leftHand = false;
        XRController controller = TrackedController();
        Transform space = TrackingSpace();
        if (controller == null || space == null)
        {
            return false;
        }
        leftHand = controller == XRController.leftHand ||
                   UnityEngine.InputSystem.Utilities.ReadOnlyArrayExtensions.Contains(
                       controller.usages, UnityEngine.InputSystem.CommonUsages.LeftHand);

        Vector3Control posControl = controller.TryGetChildControl<Vector3Control>("pointerPosition")
                                     ?? controller.devicePosition;
        QuaternionControl rotControl = controller.TryGetChildControl<QuaternionControl>("pointerRotation")
                                       ?? controller.deviceRotation;
        if (posControl == null || rotControl == null)
        {
            return false;
        }

        position = space.TransformPoint(posControl.ReadValue());
        rotation = space.rotation * rotControl.ReadValue();
        return true;
    }

    private static XRController TrackedController()
    {
        if (IsTracked(XRController.rightHand))
        {
            return XRController.rightHand;
        }
        if (IsTracked(XRController.leftHand))
        {
            return XRController.leftHand;
        }
        foreach (UnityEngine.InputSystem.InputDevice device in InputSystem.devices)
        {
            if (device is XRController controller && IsTracked(controller))
            {
                return controller;
            }
        }
        return null;
    }

    private static bool IsTracked(XRController controller)
    {
        if (controller == null || !controller.added)
        {
            return false;
        }
        if (controller.trackingState != null)
        {
            int state = controller.trackingState.ReadValue();
            if (state != 0)
            {
                bool position = (state & (int)InputTrackingState.Position) != 0;
                bool rotation = (state & (int)InputTrackingState.Rotation) != 0;
                if (!position || !rotation)
                {
                    return false;
                }
            }
        }
        return controller.isTracked == null || controller.isTracked.ReadValue() > 0.5f;
    }

    private Transform TrackingSpace()
    {
        Scene active = SceneManager.GetActiveScene();
        if (origin == null || originScene != active.handle)
        {
            origin = FindAnyObjectByType<XROrigin>();
            originScene = active.handle;
        }
        if (origin == null)
        {
            return Camera.main != null ? Camera.main.transform.parent : null;
        }
        if (origin.CameraFloorOffsetObject != null)
        {
            return origin.CameraFloorOffsetObject.transform;
        }
        return origin.transform;
    }

    private static GameObject ClosestButton(Ray ray, out float distance)
    {
        GameObject best = null;
        distance = float.MaxValue;
        BaseButton[] buttons = FindObjectsByType<BaseButton>(FindObjectsSortMode.None);
        for (int i = 0; i < buttons.Length; i++)
        {
            BaseButton button = buttons[i];
            if (button == null || !button.isSelectable || !button.isActiveAndEnabled || !Shown(button.gameObject))
            {
                continue;
            }
            var rect = button.transform as RectTransform;
            if (rect == null)
            {
                continue;
            }
            if (!ControllerRayMath.Hits(ray, rect, MaxDistance, out float hitDistance))
            {
                continue;
            }
            // The button drawn on top wins. A closer tilted neighbour must not steal it.
            if (best != null && !DrawsAbove(button.transform, best.transform, hitDistance, distance))
            {
                continue;
            }
            best = button.gameObject;
            distance = hitDistance;
        }
        return best;
    }

    /// <summary>True when <paramref name="candidate"/> is painted over <paramref name="current"/>.</summary>
    private static bool DrawsAbove(Transform candidate, Transform current, float candidateDistance, float currentDistance)
    {
        int sortCandidate = SortKey(candidate);
        int sortCurrent = SortKey(current);
        if (sortCandidate != sortCurrent)
        {
            return sortCandidate > sortCurrent;
        }

        List<int> pathCandidate = SiblingPath(candidate);
        List<int> pathCurrent = SiblingPath(current);
        int shared = pathCandidate.Count < pathCurrent.Count ? pathCandidate.Count : pathCurrent.Count;
        for (int i = 0; i < shared; i++)
        {
            if (pathCandidate[i] != pathCurrent[i])
            {
                return pathCandidate[i] > pathCurrent[i];
            }
        }
        if (pathCandidate.Count != pathCurrent.Count)
        {
            return pathCandidate.Count > pathCurrent.Count;
        }
        return candidateDistance < currentDistance;
    }

    private static int SortKey(Transform target)
    {
        Canvas canvas = target.GetComponentInParent<Canvas>();
        if (canvas == null)
        {
            return 0;
        }
        return canvas.sortingOrder + (canvas.overrideSorting ? 5000 : 0);
    }

    private static List<int> SiblingPath(Transform target)
    {
        var chain = new List<int>(8);
        for (Transform node = target; node != null; node = node.parent)
        {
            chain.Add(node.GetSiblingIndex());
        }
        chain.Reverse();
        return chain;
    }

    private static bool Shown(GameObject target)
    {
        Canvas[] canvases = target.GetComponentsInParent<Canvas>();
        for (int i = 0; i < canvases.Length; i++)
        {
            if (!canvases[i].enabled)
            {
                return false;
            }
        }
        CanvasGroup[] groups = target.GetComponentsInParent<CanvasGroup>();
        for (int i = 0; i < groups.Length; i++)
        {
            if (groups[i].alpha <= 0.01f || !groups[i].interactable)
            {
                return false;
            }
        }
        return true;
    }

    private void Show()
    {
        if (hand == null)
        {
            hand = CartoonPointingGlove.Create();
            line = hand.GetComponent<LineRenderer>();
        }
        if (!hand.activeSelf)
        {
            hand.SetActive(true);
        }
    }

    private void Hide()
    {
        if (hand != null && hand.activeSelf)
        {
            hand.SetActive(false);
        }
    }

    private void DrawLine(Vector3 origin, Vector3 forward, float length)
    {
        if (line == null)
        {
            return;
        }
        line.SetPosition(0, origin);
        line.SetPosition(1, origin + forward * length);
    }

    private void OnDestroy()
    {
        if (hand != null)
        {
            Destroy(hand);
        }
    }
}

/// <summary>
/// The pointing glove shown at the controller, with the ray's line. The model is
/// generated by Tools/Blender/pointing_glove.py: toon shading and outline are
/// baked into its vertex colours, so it is drawn unlit. Its index fingertip sits
/// on the local origin, which is where the ray starts, and it points along +z.
/// </summary>
public static class CartoonPointingGlove
{
    public const string ModelResource = "PointingGlove";
    public const string GloveName = "Glove";
    public const string ShaderResource = "XogoUnlitVertexColor";

    private static readonly Color Line = new Color(1f, 0.95f, 0.72f);

    public static GameObject Create()
    {
        var root = new GameObject("Pointing Glove");
        Object.DontDestroyOnLoad(root);

        GameObject model = Resources.Load<GameObject>(ModelResource);
        Shader unlit = Resources.Load<Shader>(ShaderResource);
        if (model != null)
        {
            GameObject glove = Object.Instantiate(model, root.transform, false);
            glove.name = GloveName;
            Material material = unlit != null ? new Material(unlit) : null;
            foreach (var renderer in glove.GetComponentsInChildren<Renderer>(true))
            {
                renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                renderer.receiveShadows = false;
                if (material != null)
                {
                    renderer.sharedMaterial = material;
                }
            }
        }
        else
        {
            Debug.LogWarning("[ControllerRay] Pointing glove model is missing; showing the ray only.");
        }

        var line = root.AddComponent<LineRenderer>();
        line.positionCount = 2;
        line.useWorldSpace = true;
        line.widthMultiplier = 0.0045f;
        line.numCapVertices = 6;
        line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        line.receiveShadows = false;
        line.sortingOrder = short.MaxValue;
        Shader shader = Resources.Load<Shader>("XogoRayOverlay")
                        ?? Shader.Find("Xogo/Ray Overlay")
                        ?? Shader.Find("Sprites/Default")
                        ?? Shader.Find("Unlit/Color");
        if (shader != null)
        {
            var material = new Material(shader) { color = Color.white };
            material.renderQueue = 5000;
            line.material = material;
        }
        line.startColor = Line;
        line.endColor = new Color(Line.r, Line.g, Line.b, 0.15f);
        return root;
    }

    /// <summary>
    /// The model is a right hand. On the left controller it is mirrored across x;
    /// the fingertip is centred on x, so the ray still starts at it. Unity flips
    /// face winding for a negative scale, so shading and outline stay correct.
    /// </summary>
    public static void SetHandedness(Transform glove, bool leftHand)
    {
        if (glove == null)
        {
            return;
        }
        var scale = new Vector3(leftHand ? -1f : 1f, 1f, 1f);
        if (glove.localScale != scale)
        {
            glove.localScale = scale;
        }
    }
}
