using UnityEngine;
using System.Collections;
using System.Collections.Generic;

public class CloudSpawner : MonoBehaviour
{
    public List<GameObject> cloudPrefabs;
    public float spawnInterval = 5f;

    public float cloudSpeedMin = 0.1f;
    public float cloudSpeedMax = 0.3f;
    public float cloudLifetime = 60f;

    void Start()
    {
        StartCoroutine(SpawnCloudLoop());
    }

    IEnumerator SpawnCloudLoop()
    {
        while (true)
        {
            SpawnCloud();
            yield return new WaitForSeconds(spawnInterval);
        }
    }

    void SpawnCloud()
    {
        if (cloudPrefabs == null || cloudPrefabs.Count == 0)
        {
            Debug.LogWarning("Cloud prefab list is empty.");
            return;
        }

        GameObject prefab = cloudPrefabs[Random.Range(0, cloudPrefabs.Count)];
        Vector3 spawnPos = transform.position;

        GameObject cloud = Instantiate(prefab, spawnPos, Quaternion.identity, transform);

        float speed = Random.Range(cloudSpeedMin, cloudSpeedMax);
        cloud.AddComponent<CloudMover>().Init(Vector3.right, speed, cloudLifetime);
    }
}
