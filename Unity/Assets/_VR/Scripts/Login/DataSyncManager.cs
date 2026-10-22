#if !UNITY_WEBGL || UNITY_EDITOR
using UnityEngine;

/// <summary>
/// Compatibility component for existing scene references. PlayerSave and
/// CloudSyncHost own progress and uploads; the old Firebase Storage file must
/// never become a second source of truth.
/// </summary>
public class DataSyncHandler : MonoBehaviour
{
    public static DataSyncHandler instance;
    private void Awake() { instance = this; }
    private void OnDestroy() { if (instance == this) instance = null; }
}
#endif
