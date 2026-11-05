using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class CarController : MonoBehaviour
{
    public Transform[] waypoints; // Stores waypoints
    int currentWaypointIndex = 0; // Index of the current target waypoint
    public float speed = 5f; // Car movement speed

    void Update()
    {
        if (Vector3.Distance(transform.position, waypoints[currentWaypointIndex].position) < 0.1f)
        {
            // Move to the next waypoint when close to the current one
            currentWaypointIndex++;
            if (currentWaypointIndex >= waypoints.Length)
            {
                currentWaypointIndex = 0; // Restart or stop
            }
        }

        // Move and turn toward the next waypoint
        Vector3 direction = waypoints[currentWaypointIndex].position - transform.position;
        transform.forward = Vector3.Lerp(transform.forward, direction, Time.deltaTime * speed);
        transform.position += transform.forward * speed * Time.deltaTime;
    }
}