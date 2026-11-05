using UnityEngine;

public class DesaturateControl : MonoBehaviour
{
    public Material material; // Assign a material using DesaturateShader to this field
    public float desaturationLevel = 1.0f; // Initial desaturation level

    void Update()
    {
        if (material != null)
        {
            // Update the _Desaturation value dynamically
            material.SetFloat("_Desaturation", desaturationLevel);
        }
    }

    // Other scripts can use this method to adjust desaturation
    public void SetDesaturation(float level)
    {
        desaturationLevel = level;
    }
}