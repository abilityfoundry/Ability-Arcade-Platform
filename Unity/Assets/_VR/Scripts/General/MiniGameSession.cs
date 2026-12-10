using System.Collections.Generic;
using UnityEngine;
using static InputProfile;

/// <summary>
/// What every mini-game manager offers whatever its type, so code outside a game
/// (the Caretaker app's remote) can reach the one in the loaded scene.
/// </summary>
public abstract class MiniGameSession : MonoBehaviour
{
    /// <summary>The manager of the loaded mini-game, or null outside one.</summary>
    public static MiniGameSession Active { get; protected set; }

    /// <summary>Leaves the game for the main menu the way the game's own Quit does.</summary>
    public abstract void QuitToMainMenu();

    /// <summary>
    /// The buttons the Caretaker app should show right now, or null for the
    /// default for the input mode (Hit while one-tap, else Last, Next, Select).
    /// A game overrides this to rename a button while it means something of its
    /// own, such as Select making rain; the app keeps sending the same key.
    /// </summary>
    public virtual List<RemoteControl> RemoteControls() => null;

    /// <summary>
    /// The Caretaker app's Pause: opens the game's pause menu, or closes it if
    /// open. By default that is the scene's look-to-open menu; a game without one
    /// (Monster Mash) does nothing.
    /// </summary>
    public virtual void TogglePauseMenu()
    {
        if (LookAtObjectToShowUI.Instance != null)
        {
            LookAtObjectToShowUI.Instance.ToggleFromRemote();
        }
    }
}

/// <summary>
/// Shared scaffolding for the one-per-scene mini-game managers (Monster Mash, Cart
/// Endless Runner, Music Cafe, Cloudy Garden).
/// <para>
/// Each of those used to hand-roll the same three things, slightly differently every
/// time: the static <c>Instance</c> singleton, a <c>Timer</c> accumulated in Update
/// behind a differently-named boolean, and the scene-entry work of grabbing
/// <c>gameData</c> and applying the player-origin offset. Only that scaffolding lives
/// here — the actual game rules and every Inspector-assigned field stay in the
/// subclass, so no scene wiring changes.
/// </para>
/// <para>
/// Subclasses that need their own Awake/Start/Update must override and call the base
/// version. Declaring a plain <c>private void Awake()</c> instead would hide this one
/// and silently skip the singleton and gameData setup.
/// </para>
/// </summary>
/// <typeparam name="T">The concrete manager, so <c>Instance</c> is strongly typed.</typeparam>
public abstract class MiniGameSession<T> : MiniGameSession where T : MiniGameSession<T>
{
    /// <summary>The manager for the currently loaded scene.</summary>
    public static T Instance { get; private set; }

    /// <summary>The player's save data, resolved once on Awake.</summary>
    protected GameData gameData;

    /// <summary>Seconds elapsed in the current level or run.</summary>
    protected float Timer;

    /// <summary>Whether <see cref="Timer"/> is currently accumulating.</summary>
    protected bool isTimerRunning;

    /// <summary>
    /// Player-origin offset scale for this scene, or null to leave the origin alone.
    /// The Cart runner returns null because it positions the player itself.
    /// </summary>
    protected abstract float? SceneOffsetScale { get; }

    /// <summary>Input mode the scene should start in.</summary>
    protected abstract GameInputMode StartingInputMode { get; }

    /// <summary>Canonical game id for session tracking, or null if this scene is not tracked.</summary>
    protected abstract string TrackedGameId { get; }

    protected virtual void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = (T)this;
        Active = this;
        GameManager gm = GameManager.instance;
        if (gm == null)
        {
            gm = FindObjectOfType<GameManager>();
        }
        if (gm != null)
        {
            gm.ApplyCurrentSaveToRuntime();
            if (gm.gameData == null)
            {
                gm.gameData = new GameData();
            }
            gameData = gm.gameData;
        }
        else
        {
            gameData = new GameData();
        }
        currentGameInputMode = StartingInputMode;

        if (!string.IsNullOrEmpty(TrackedGameId))
        {
            GameplayAnalytics.EnsureSession(TrackedGameId, GameplayAnalytics.CurrentLevelFor(TrackedGameId));
        }
    }

    protected virtual void Start()
    {
        if (SceneOffsetScale.HasValue)
        {
            GameManager.currentOS = SceneOffsetScale.Value;
            GameManager.AddOffset();
        }
    }

    protected virtual void Update()
    {
        if (isTimerRunning)
        {
            Timer += Time.deltaTime;
        }
    }

    protected virtual void OnDestroy()
    {
        if (Instance == this)
        {
            Instance = null;
        }
        if (Active == this)
        {
            Active = null;
        }
    }

    /// <summary>Restarts the level timer from zero.</summary>
    protected void StartTimer()
    {
        Timer = 0f;
        isTimerRunning = true;
        GameplayAnalytics.SetGameplayInProgress(true);
    }

    /// <summary>Stops the level timer, keeping the elapsed value for logging.</summary>
    protected void StopTimer()
    {
        isTimerRunning = false;
        GameplayAnalytics.SetGameplayInProgress(false);
    }

    /// <summary>
    /// Freezes the level timer for a pause. The level is still in progress, so
    /// leaving from the pause records the session as abandoned.
    /// </summary>
    protected void PauseTimer()
    {
        isTimerRunning = false;
    }

    /// <summary>Continues the level timer after <see cref="PauseTimer"/>.</summary>
    protected void ResumeTimer()
    {
        isTimerRunning = true;
    }

    /// <summary>Stops the level timer and resets the elapsed value to zero.</summary>
    protected void ResetTimer()
    {
        isTimerRunning = false;
        Timer = 0f;
        GameplayAnalytics.SetGameplayInProgress(false);
    }

    /// <summary>
    /// Focuses the named child of a completion panel. If the player is looking
    /// away, the button is written into the recenter buffer instead of stealing
    /// the current highlight.
    /// </summary>
    protected void FocusCompletionButton(GameObject panel, string childName)
    {
        currentGameInputMode = GameInputMode.None;
        if (panel == null)
        {
            return;
        }

        Transform child = panel.transform.Find(childName);
        if (child == null)
        {
            Debug.LogWarning($"{GetType().Name}: completion button '{childName}' not found under {panel.name}.");
            return;
        }

        GameObject button = child.gameObject;
        if (GameManager.instance != null && GameManager.instance.checkRecenterOverrideInput())
        {
            if (GameManager.RecenterButtonBuffers.Count > 0)
            {
                GameManager.RecenterButtonBuffers[GameManager.RecenterButtonBuffers.Count - 1] = button;
            }
            GameManager.bufferedGameInputMode = GameInputMode.None;
            return;
        }

        GameManager.currentButton = button;
        var baseButton = button.GetComponent<BaseButton>();
        if (baseButton != null)
        {
            baseButton.Highlighted();
        }
    }
}
