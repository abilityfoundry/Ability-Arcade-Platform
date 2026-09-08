using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class GroundPlaneManager : MonoBehaviour
{
    public static GroundPlaneManager Instance;

    private Transform playerTransform;
    public GameObject currentGroundPlane;

    // Texture scrolling parameters
    public float tileSizeInUnits = 10f;  // How many world units one texture tile represents
    private const string TargetShaderName = "Custom/PlayerDrivenScrolling";

    void Awake()
    {
        Instance = this;
        playerTransform = GameObject.FindGameObjectWithTag("Player").transform;
    }

    // Replace current ground plane with a new one (e.g., for theme switching)
    public void UpdateGroundPlane(GameObject newGroundPlane)
    {
        GameObject groundPlane = Instantiate(newGroundPlane, transform.position, Quaternion.identity);
        Destroy(currentGroundPlane);
        currentGroundPlane = groundPlane;
        currentGroundPlane.transform.parent = transform;
    }

    void Update()
    {
        FollowPlayer();
        UpdateScrollingShader();
    }

    // Keep the ground plane's position synced with the player to simulate endless ground
    public void FollowPlayer()
    {
        Vector3 newPosition = new Vector3(playerTransform.position.x, -0.1f, playerTransform.position.z);
        transform.position = newPosition;
    }

    // Update shader parameters if the material uses our custom scrolling shader
    private void UpdateScrollingShader()
    {
        if (currentGroundPlane == null) return;

        Renderer rend = currentGroundPlane.GetComponent<Renderer>();
        if (rend == null || rend.material == null) return;

        Material mat = rend.material;
        if (mat.shader.name != TargetShaderName) return;

        float scrollMultiplier = 1f / tileSizeInUnits;
        float playerZ = playerTransform.position.z;

        mat.SetFloat("_ScrollMultiplier", scrollMultiplier);
        mat.SetFloat("_PlayerZ", playerZ);
    }
}
