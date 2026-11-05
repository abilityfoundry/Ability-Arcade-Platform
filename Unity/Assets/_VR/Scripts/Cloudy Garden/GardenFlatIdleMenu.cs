using UnityEngine;

/// <summary>
/// Flat-only: after the player has started interacting, <see cref="idleSeconds"/>
/// with no further mapped input pauses the level and opens the menu, focused on
/// Continue. Does not arm on scene entry alone — otherwise watching the first load
/// looks like "menu opens by default". VR is unchanged.
/// </summary>
public class GardenFlatIdleMenu : MonoBehaviour
{
    public float idleSeconds = 30f;

    private float _idle;
    private MenuInputRouter _router;
    private bool _armed;

    private void OnEnable()
    {
        if (!XogoShell.IsFlat)
        {
            enabled = false;
            return;
        }

        TryBindRouter();
        ResetForNewLevel();
    }

    private void OnDisable()
    {
        UnbindRouter();
    }

    /// <summary>Call when a level loads so entry idle cannot pop the menu.</summary>
    public void ResetForNewLevel()
    {
        _armed = false;
        ResetIdle();
    }

    private void Update()
    {
        if (!XogoShell.IsFlat)
        {
            return;
        }

        if (_router == null)
        {
            TryBindRouter();
        }

        FlowerGameManager garden = FlowerGameManager.Instance;
        if (garden == null || !garden.CanOpenIdleMenu())
        {
            ResetIdle();
            return;
        }

        // Not armed until the player has pressed something this level.
        if (!_armed)
        {
            ResetIdle();
            return;
        }

        _idle += Time.unscaledDeltaTime;
        if (_idle < idleSeconds)
        {
            return;
        }

        ResetIdle();
        garden.PauseFromIdle();
    }

    private void TryBindRouter()
    {
        if (_router != null)
        {
            return;
        }

        _router = FindObjectOfType<MenuInputRouter>();
        if (_router == null)
        {
            return;
        }

        _router.MoveNext += OnActivity;
        _router.MovePrevious += OnActivity;
        _router.Confirm += OnActivity;
        _router.PrimaryPressed += OnActivity;
        _router.PrimaryReleased += OnActivity;
        _router.ChargeProgress += OnCharge;
    }

    private void UnbindRouter()
    {
        if (_router == null)
        {
            return;
        }

        _router.MoveNext -= OnActivity;
        _router.MovePrevious -= OnActivity;
        _router.Confirm -= OnActivity;
        _router.PrimaryPressed -= OnActivity;
        _router.PrimaryReleased -= OnActivity;
        _router.ChargeProgress -= OnCharge;
        _router = null;
    }

    private void OnCharge(float _)
    {
        OnActivity();
    }

    private void OnActivity()
    {
        if (!XogoShell.IsFlat)
        {
            return;
        }

        FlowerGameManager garden = FlowerGameManager.Instance;
        if (garden != null && garden.CanOpenIdleMenu())
        {
            _armed = true;
        }

        ResetIdle();
    }

    private void ResetIdle()
    {
        _idle = 0f;
    }
}
