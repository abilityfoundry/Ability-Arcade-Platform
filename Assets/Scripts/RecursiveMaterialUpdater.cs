using UnityEngine;

public class RecursiveMaterialUpdater : MonoBehaviour
{
    public float initialDesaturation = 0.0f;

    private void OnEnable()
    {
        GameManager.instance.OnDesaturationChanged += UpdateAllMaterials;
        UpdateAllMaterials(GameManager.instance.IsDesaturated); // 初始化时应用当前状态
    }

    private void OnDisable()
    {
        GameManager.instance.OnDesaturationChanged -= UpdateAllMaterials;
    }

    private void UpdateAllMaterials(bool isDesaturated)
    {
        float desaturationLevel = isDesaturated ? 1.0f : initialDesaturation;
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