using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Utilities;

public class UniversalInputListener : MonoBehaviour
{
    // Store event subscriptions so they can be removed later
    private IDisposable onAnyButtonPressSubscription;

    private void OnEnable()
    {
        // Subscribe to all button press events
        onAnyButtonPressSubscription = InputSystem.onAnyButtonPress
            .Call(ctrl => Debug.Log($"Button {ctrl.path} was pressed"));
    }

    private void OnDisable()
    {
        // Unsubscribe when the object is disabled to prevent memory leaks
        onAnyButtonPressSubscription?.Dispose();
    }
}