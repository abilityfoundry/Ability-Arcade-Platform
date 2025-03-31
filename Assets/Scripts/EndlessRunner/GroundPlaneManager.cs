using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class GroundPlaneManager : MonoBehaviour
{
    public static GroundPlaneManager Instance;
    private Transform playerTransform;
    public GameObject currentGroundPlane;
    void Awake()
    {
        Instance = this;
      
        playerTransform = GameObject.FindGameObjectWithTag("Player").transform;
    }

    public void UpdateGroundPlane(GameObject newGroundPlane)
    {
        GameObject GroundPlane= Instantiate(newGroundPlane, transform.position, Quaternion.identity);
        Destroy(currentGroundPlane);
        currentGroundPlane = GroundPlane;
        currentGroundPlane.transform.parent = transform;
    }

    public void FollowPlayer()
    {
        Vector3 newPosition = new Vector3(playerTransform.position.x, -0.1f, playerTransform.position.z);
        transform.position = newPosition;
    }
    void Update()
    {
        FollowPlayer();
    }
}
