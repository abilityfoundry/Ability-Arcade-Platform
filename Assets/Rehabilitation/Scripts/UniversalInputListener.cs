using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Utilities;

public class UniversalInputListener : MonoBehaviour
{
    // 用于存储订阅的事件，以便之后可以取消订阅
    private IDisposable onAnyButtonPressSubscription;

    private void OnEnable()
    {
        // 订阅所有按钮按下的事件
        onAnyButtonPressSubscription = InputSystem.onAnyButtonPress
            .Call(ctrl => Debug.Log($"Button {ctrl.path} was pressed"));
    }

    private void OnDisable()
    {
        // 当对象不再激活时取消订阅，以避免内存泄漏
        onAnyButtonPressSubscription?.Dispose();
    }
}