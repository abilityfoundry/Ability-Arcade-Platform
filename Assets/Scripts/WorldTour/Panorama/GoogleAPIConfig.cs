using UnityEngine;

[CreateAssetMenu(fileName = "GoogleAPIConfig", menuName = "Panorama/Google API Config")]
public class GoogleAPIConfig : ScriptableObject
{
    [Header("Google Maps Platform")]
    [Tooltip("Your Google Maps Platform API Key")]
    public string apiKey = "";
    
    [Header("Default Settings")]
    public int defaultImageWidth = 640;
    public int defaultImageHeight = 640;
    public float defaultFieldOfView = 90f;
    public bool enableCaching = true;
}