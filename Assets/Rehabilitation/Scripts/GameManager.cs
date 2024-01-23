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
    public GameObject OvertonePrefab;
    public static GameObject TTCControler;
    public static GameObject RecenterButtonBuffer;

    public static GameObject currentButton;
    public static GameObject currentItem;
    public static bool recenterOverrideInput=false;
    public static bool isTTSOn = true;
    public static bool bufferedGameMode;
    public static XROrigin playerOrigin;
    public static Transform playerOriginTransform;
    public static Vector3 initialForward;
    private void Awake()
    {
        if (instance == null)
        {
            instance = this;
            SceneManager.sceneLoaded += OnSceneLoaded;
            // SceneManager.sceneUnloaded += OnSceneUnloaded;
            ResetOrigin();
            if (TTCControler == null)
            {
                TTCControler = GameObject.Instantiate(OvertonePrefab);
            }
           
            DontDestroyOnLoad(TTCControler);
            DontDestroyOnLoad(this.gameObject);
        }
        else
        {
            Destroy(this.gameObject);
        }
        currentButton = EventSystem.current.firstSelectedGameObject;
        
    }

    private void Update()
    {
        
    }

    public void SetCurrentButton(GameObject newButton)
    {
        currentButton = newButton;
    }


    public static void ResetOrigin()
    {
        playerOrigin = GameObject.Find("PlayerOrigin").GetComponent<XROrigin>();
        playerOriginTransform = GameObject.Find("PlayerOrigin").transform;
        initialForward = playerOriginTransform.forward;
       // Debug.Log("重新绑定位置");
    }


    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        ResetOrigin();

    }

    public static void BufferButton(GameObject button) {

        bufferedGameMode = DynamicInputManager.isGameMode;
        Debug.Log("记录当前是否为游戏模式" + bufferedGameMode);
        DynamicInputManager.isGameMode = false;
        RecenterButtonBuffer = currentButton;
      // currentButton.GetComponent<UIButton>().ScaleDown();
        currentButton = button;
        EventSystem.current.SetSelectedGameObject(GameManager.currentButton);
        //GameManager.currentButton.GetComponent<UAP_BaseElement>().SelectItem();
        if(isTTSOn)
            TTCControler.GetComponent<OvertoneManager>().ReadText();
        // currentButton.GetComponent<UIButton>().ScaleUp();
    }

    public static void ReleaseBuffer()
    {
        //currentButton.GetComponent<UIButton>().ScaleDown();
        currentButton = RecenterButtonBuffer;
        DynamicInputManager.isGameMode = bufferedGameMode;
        if (DynamicInputManager.isGameMode)
        {
            Debug.Log(GameManager.currentItem);
            EventSystem.current.SetSelectedGameObject(GameManager.currentItem);
            Debug.Log("当前选择：" + EventSystem.current.currentSelectedGameObject.name);
        }
        else {
            EventSystem.current.SetSelectedGameObject(GameManager.currentButton);
        }
       
        if (isTTSOn)
            TTCControler.GetComponent<OvertoneManager>().ReadText();
        ////  GameManager.currentButton.GetComponent<UAP_BaseElement>().SelectItem();
        //  OvertoneManager.instance.ReadText();
        // currentButton.GetComponent<UIButton>().ScaleUp();
    }
}
