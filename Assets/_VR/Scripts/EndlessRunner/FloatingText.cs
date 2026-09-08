using UnityEngine;
using TMPro;

public class FloatingText : MonoBehaviour
{
    public TextMeshPro textMesh;
    public float floatHeight = 2f;
    public float duration = 1f;
    public float zFollowSpeed = 10f;

    private Vector3 startPos;
    private float elapsed;

    public void Setup(string text, Color color, float size = 1f, float durationOverride = 1f)
    {
        textMesh.text = text;
        textMesh.color = color;
        textMesh.fontSize *= size;
        startPos = transform.position;
        duration = durationOverride;
    }

    void Update()
    {
        elapsed += Time.deltaTime;
        float t = Mathf.Clamp01(elapsed / duration);

        Vector3 upwardOffset = Vector3.up * floatHeight * t;
        Vector3 forwardOffset = Vector3.forward * zFollowSpeed * elapsed;
        transform.position = startPos + upwardOffset + forwardOffset;

        textMesh.alpha = 1f - t;

        Transform camera = Camera.main != null ? Camera.main.transform : null;
        if (camera != null)
        {
            transform.LookAt(camera);
            transform.Rotate(0f, 180f, 0f);
        }

        if (t >= 1f)
            Destroy(gameObject);
    }
}
