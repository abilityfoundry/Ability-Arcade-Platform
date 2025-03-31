using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "NewStyle", menuName = "Game Style/Style Preset")]
public class Style : ScriptableObject
{
    public string styleName; 
    public GameObject GroundPrefab;   
    public GameObject tunnelPrefab; 
    public GameObject endTunnelPrefab;
    public GameObject tunnelTilePrefab; 
    public GameObject coinPrefab;  
    public List<GameObject> obstaclePrefabs; 
    public Material skyboxMaterial;
    public GameObject backgroundObject;
    public AudioClip musicClip;
    public GameObject groundPlaneObject;

    public GameObject bulletPrefab; 
}
