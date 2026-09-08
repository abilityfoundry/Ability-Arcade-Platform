using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class CarController : MonoBehaviour
{
    public Transform[] waypoints; // 用于存储路径点
    int currentWaypointIndex = 0; // 当前目标路径点索引
    public float speed = 5f; // 汽车移动速度

    void Update()
    {
        if (Vector3.Distance(transform.position, waypoints[currentWaypointIndex].position) < 0.1f)
        {
            // 当接近当前路径点时，切换至下一个路径点
            currentWaypointIndex++;
            if (currentWaypointIndex >= waypoints.Length)
            {
                currentWaypointIndex = 0; // 重新开始或停止
            }
        }

        // 移动并朝向下一个路径点
        Vector3 direction = waypoints[currentWaypointIndex].position - transform.position;
        transform.forward = Vector3.Lerp(transform.forward, direction, Time.deltaTime * speed);
        transform.position += transform.forward * speed * Time.deltaTime;
    }
}