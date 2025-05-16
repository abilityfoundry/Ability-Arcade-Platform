// CalibrationBindingAgent.cs
using UnityEngine;
using Unity.XR.CoreUtils;

public class CalibrationBindingAgent : MonoBehaviour
{
    [Header("Scene Refs")]
    [SerializeField] private XROrigin xrOrigin;
    [SerializeField] private Animator frogAnimator;
    [SerializeField] private DynamicButtonIcon confirmText;
    [SerializeField] private DynamicButtonIcon tutorial1;
    [SerializeField] private DynamicButtonIcon tutorial2;
    [SerializeField] private DynamicButtonIcon tutorial3;

    void Start()          
    {
        var mgr = DynamicInputManager.instance;
        if (mgr == null)
        {
            Debug.LogError("DynamicInputManager Not Exist！");
            return;
        }

        mgr.ApplyCalibrationRefs(
            xrOrigin,
            frogAnimator,
            confirmText,
            tutorial1,
            tutorial2,
            tutorial3);
    }
}
