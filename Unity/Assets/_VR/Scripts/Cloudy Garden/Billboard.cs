using UnityEngine;

public class Billboard : MonoBehaviour
{
    private Camera playerCamera;

    void Start()
    {
        // Find the camera tagged "Main Camera"
        playerCamera = Camera.main;
    }

    void Update()
    {
        // Ensure a camera has been found
        if (playerCamera != null)
        {
            // Make this GameObject face the camera
            // Uncomment the next line to face the camera on all axes, including vertically
             transform.LookAt(playerCamera.transform.position);

            // Alternatively, face the camera only around the Y axis (horizontally)
           // Vector3 targetPosition = new Vector3(playerCamera.transform.position.x,
                                              //   transform.position.y,
                                               //  playerCamera.transform.position.z);
            //transform.LookAt(targetPosition);
        }
    }
}