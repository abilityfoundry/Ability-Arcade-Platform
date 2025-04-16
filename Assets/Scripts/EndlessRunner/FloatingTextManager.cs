using UnityEngine;

public class FloatingTextManager : MonoBehaviour
{
    public static FloatingTextManager Instance;
    public GameObject floatingTextPrefab;

    void Awake()
    {
        Instance = this;
    }

    public void ShowFloatingText(string text, Vector3 worldPosition, Color color, float size = 1f, float duration = 1f, float zSpeed = 10f)
    {
        if (!floatingTextPrefab) return;

        GameObject obj = Instantiate(floatingTextPrefab, worldPosition, Quaternion.identity);
        var ft = obj.GetComponent<FloatingText>();
        ft.Setup(text, color, size, duration);
        ft.zFollowSpeed = zSpeed;
    }
}
