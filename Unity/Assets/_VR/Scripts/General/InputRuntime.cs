using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Persistent host for <see cref="MenuInputRouter"/> and <see cref="GameplayInput"/>.
/// Calibration owns the devices while it is loaded; every other scene gets one of
/// these so gameplay never reads a control path.
/// </summary>
[DefaultExecutionOrder(-400)]
public class InputRuntime : MonoBehaviour
{
    public static InputRuntime Instance { get; private set; }

    public MenuInputRouter Router { get; private set; }
    public GameplayInput Gameplay { get; private set; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Bootstrap()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
        SyncToScene(SceneManager.GetActiveScene());
    }

    private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        SyncToScene(scene);
    }

    private static void SyncToScene(Scene scene)
    {
        if (XogoShell.SceneIsFlat(scene))
        {
            return;
        }

        bool calibration = scene.name != null &&
                           scene.name.IndexOf("Calibration", System.StringComparison.OrdinalIgnoreCase) >= 0;

        if (calibration)
        {
            if (!InputProfile.IsCalibrated && Instance != null)
            {
                Destroy(Instance.gameObject);
            }
            return;
        }

        if (FindObjectOfType<MenuInputRouter>() != null)
        {
            return;
        }

        Ensure();
    }

    public static InputRuntime Ensure()
    {
        if (Instance != null)
        {
            return Instance;
        }

        var go = new GameObject("InputRuntime");
        DontDestroyOnLoad(go);
        return go.AddComponent<InputRuntime>();
    }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);

        Router = GetComponent<MenuInputRouter>() ?? gameObject.AddComponent<MenuInputRouter>();
        var controls = new PlayerControls();
        Router.BindActions(controls.asset);

        Gameplay = GetComponent<GameplayInput>() ?? gameObject.AddComponent<GameplayInput>();

        if (GetComponent<VoiceInputManager>() == null)
        {
            gameObject.AddComponent<VoiceInputManager>();
        }
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            Instance = null;
        }
    }
}
