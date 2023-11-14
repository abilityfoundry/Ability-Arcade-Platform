using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using Unity.XR.CoreUtils;
using UnityEngine.SceneManagement;
//using static UnityEditor.VersionControl.Asset;

public class GameManager : MonoBehaviour
{

    public static GameManager instance;


    public static GameObject currentButton;

    public static XROrigin playerOrigin;
    public static Transform playerOriginTransform;

    private void Awake()
    {
        if (instance == null)
        {
            instance = this;
            SceneManager.sceneLoaded += OnSceneLoaded;
           // SceneManager.sceneUnloaded += OnSceneUnloaded;
            ResetOrigin();
            DontDestroyOnLoad(this.gameObject);
        }
        else if (instance != this)
        {
            Destroy(this.gameObject);
        }
    }

    public void SetCurrentButton(GameObject newButton)
    {
        currentButton = newButton;
    }


    public static void ResetOrigin()
    {
        playerOrigin = GameObject.Find("PlayerOrigin").GetComponent<XROrigin>();
        playerOriginTransform = GameObject.Find("PlayerOrigin").transform;
        Debug.Log("重新绑定位置");
    }


    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        ResetOrigin();

    }
}
