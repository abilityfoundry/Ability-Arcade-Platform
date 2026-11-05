using UnityEngine;

public class RecursiveMaterialUpdater : MonoBehaviour
{
    public float initialDesaturation = 0.0f;

    // GameManager clears its static instance in OnDestroy, which can run before this
    // OnDisable during teardown, so unsubscribe from the instance actually subscribed to.
    private GameManager subscribedManager;

    private void OnEnable()
    {
        subscribedManager = GameManager.instance;
        if (subscribedManager == null)
        {
            return;
        }

        subscribedManager.OnDesaturationChanged += UpdateAllMaterials;
        UpdateAllMaterials(subscribedManager.IsDesaturated); // Apply the current state during initialization
    }

    private void OnDisable()
    {
        if (subscribedManager != null)
        {
            subscribedManager.OnDesaturationChanged -= UpdateAllMaterials;
        }
        subscribedManager = null;
    }

    private void UpdateAllMaterials(bool isDesaturated)
    {
        float desaturationLevel = isDesaturated ? 0.7f : initialDesaturation;
        ApplyDesaturation(transform, desaturationLevel);
    }

    private void ApplyDesaturation(Transform target, float desaturation)
    {
        Renderer renderer = target.GetComponent<Renderer>();
        if (renderer != null)
        {
            Material mat = renderer.sharedMaterial;
            if (mat != null && mat.HasProperty("_Desaturation"))
            {
                mat.SetFloat("_Desaturation", desaturation);
            }
        }

        foreach (Transform child in target)
        {
            ApplyDesaturation(child, desaturation);
        }
    }

}