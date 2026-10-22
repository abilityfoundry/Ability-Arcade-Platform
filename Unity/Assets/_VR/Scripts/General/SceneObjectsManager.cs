using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

public class SceneObjectsManager : MonoBehaviour
{
   
    public static SceneObjectsManager Instance { get; private set; }

    [SerializeField]
    private List<GameObject> objectsToHide = new List<GameObject>();

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private void OnDestroy()
    {
        if (Instance != this)
        {
            return;
        }

        SceneManager.sceneLoaded -= OnSceneLoaded;
        Instance = null;
    }

 
    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        UpdateObjectsToHideList();
        if (GameManager.isARMode) {
            SwitchToAR();
           //Debug.Log("AR状态切换场景");
        }
    }

    
    private void UpdateObjectsToHideList()
    {
        ClearObjectsToHide();

        GameObject[] allObjects = FindObjectsOfType<GameObject>();
        foreach (GameObject obj in allObjects)
        {
            if (obj.layer == LayerMask.NameToLayer("AR Ignore"))
            {
                objectsToHide.Add(obj);
            }
        }
    }
    public void AddChildrenToHideList(GameObject parentObject)
    {
        // 检查传入的游戏对象本身是否应该被隐藏
        if (parentObject.layer == LayerMask.NameToLayer("AR Ignore"))
        {
            if (!objectsToHide.Contains(parentObject))
            {
                objectsToHide.Add(parentObject);
            }
        }

        // 遍历所有子物体
        foreach (Transform child in parentObject.transform)
        {
            // 递归调用以包括子物体的子物体
            AddChildrenToHideList(child.gameObject);
        }
    }

    private void ClearObjectsToHide()
    {
        objectsToHide.Clear();
    }

    
    public void ApplyARMode(bool isARMode)
    {
        foreach (GameObject obj in objectsToHide)
        {
            obj.SetActive(!isARMode);
        }
    }
    public void ARSwitcher()
    {
        if (GameManager.isARMode)
        {
            SwitchToVR();
            Debug.Log("Switched to VR");
        }
        else
        {
            SwitchToAR();
            Debug.Log("Switched to AR");
        }
    }
    public void SwitchToAR() {
        GameManager.isARMode = true;
        ApplyARMode(GameManager.isARMode);
        Camera.main.backgroundColor = new Color(0f, 0f, 0f, 0f);
        Camera.main.clearFlags = CameraClearFlags.SolidColor;
        if (MusicManager.Instance)
        {

            if (MusicManager.Instance.CurrentLevelSequence == MusicManager.Instance.level2NoteSequence)
            {
                Camera.main.backgroundColor = new Color(0, 0, 0, 0) ;
                RenderSettings.fog = true;
                RenderSettings.fogDensity = 0.02f;

            }
            else
            {
                RenderSettings.fogDensity = 0f;
                RenderSettings.fog = false;
               
            }
        }
       
    }

    public void SwitchToVR() {
        GameManager.isARMode = false;
        ApplyARMode(GameManager.isARMode);
        Camera.main.backgroundColor = new Color(Camera.main.backgroundColor.r, Camera.main.backgroundColor.g, Camera.main.backgroundColor.b, 1f);

        if (MusicManager.Instance)
        {

            if (MusicManager.Instance.CurrentLevelSequence == MusicManager.Instance.level2NoteSequence)
            {
                Camera.main.clearFlags = CameraClearFlags.SolidColor;
                Camera.main.backgroundColor = new Color(135f / 255f, 206f / 255f, 235f / 255f, 1f);
                RenderSettings.fog = true;
                RenderSettings.fogDensity = 0.28f;
              //  RenderSettings.fog = false;
            }
            else {
                Camera.main.clearFlags = CameraClearFlags.Skybox;
            }
        }
        else {
            Camera.main.clearFlags = CameraClearFlags.Skybox;
        }
    }
}