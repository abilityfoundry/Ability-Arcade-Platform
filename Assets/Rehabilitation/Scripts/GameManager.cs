using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
//using static UnityEditor.VersionControl.Asset;

public class GameManager : MonoBehaviour
{
    [SerializeField]
    public static GameObject currentButton;
    public static InputStates currentState;
    public static float TapDuration, holdTime;
    public GameObject CTL_onebt, CTL_twobt, CTL_threebt, CTL_full;
    public static bool firstTime = true;
    
    public enum InputStates
    {
        STATE_oneBt,
        STATE_twoBt,
        STATE_threeBt,
        STATE_Full
    }
    private void Awake()
    {
        // 查找场景中所有具有相同标签的对象
        GameObject[] objs = GameObject.FindGameObjectsWithTag(gameObject.tag);

        // 如果存在多于1个这样的对象，那么销毁这个新的实例
        if (objs.Length > 1)
        {
            Destroy(this.gameObject);
        }
        else
        {
            DontDestroyOnLoad(this.gameObject);
        }
    }

    public GameObject firstButton;
    void Start()
    {
        
        currentState = InputStates.STATE_oneBt;
        UpdateInput();
        currentButton = firstButton;
        EventSystem.current.SetSelectedGameObject(GameManager.currentButton);
        if (firstTime == true) {
            FirstTimeCalibrate();

        }
    }


    public void FirstTimeCalibrate() {


    }
    public void UpdateInput()
    {
        switch (currentState)
        {
            case InputStates.STATE_oneBt:

                CTL_onebt.SetActive(true);
                CTL_twobt.SetActive(false);
                CTL_threebt.SetActive(false);
                CTL_full.SetActive(false);
                break;

            case InputStates.STATE_twoBt:

                CTL_onebt.SetActive(false);
                CTL_twobt.SetActive(true);
                CTL_threebt.SetActive(false);
                CTL_full.SetActive(false);
                break;

            case InputStates.STATE_threeBt:

                CTL_onebt.SetActive(false);
                CTL_twobt.SetActive(false);
                CTL_threebt.SetActive(true);
                CTL_full.SetActive(false);
                break;
            case InputStates.STATE_Full:

                CTL_onebt.SetActive(false);
                CTL_twobt.SetActive(false);
                CTL_threebt.SetActive(false);
                CTL_full.SetActive(true);
                break;
            default:
                // Do something if none of the above states match
                CTL_onebt.SetActive(false);
                CTL_twobt.SetActive(false);
                CTL_threebt.SetActive(false);
                CTL_full.SetActive(true);
                break;
        }
    }


}
