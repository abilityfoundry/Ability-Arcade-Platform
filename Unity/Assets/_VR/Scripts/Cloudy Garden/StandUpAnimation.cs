using UnityEngine;
using System.Collections;

public class StandUpAnimation : MonoBehaviour
{
    public float standUpDuration = 0.5f;  
    public float delayBeforeStanding = 0.0f; 
    private Vector3 originalPosition;
    private Quaternion originalRotation;
    private Vector3 originalScale;
    private Vector3 lyingRotation = new Vector3(0, 0, 0);  
    private Vector3 standingRotation = new Vector3(90, 0, 0);
    public bool transformSaved = false;
    [HideInInspector]
    public bool IsStandingComplete = false;
    void Awake()
    {
        Debug.Log("Awake scale: " + transform.localScale);
    }
    void Start()
    {
       
        Debug.Log(originalScale);
        transformSaved = true;
        FlowerGameManager.Instance.Register(this);
 
        ResetAndStandUp();
    }

    public void ResetAndStandUp()
    {
        // Flowers of inactive levels stay registered, and a coroutine cannot start on
        // them. LoadLevel resets again after activating a level, so nothing is missed.
        if (!isActiveAndEnabled)
        {
            return;
        }

       // resetTransformAfterMoving();
        if (GetComponent<WalkAndWobble>())
            GetComponent<WalkAndWobble>().enabled = false;
        if (GetComponent<FlowerWobble>())
            GetComponent<FlowerWobble>().enabled = false;
        if (GetComponent<JumpAndTurn>())
            GetComponent<JumpAndTurn>().enabled = false;
        transform.eulerAngles = lyingRotation;
      
        StopAllCoroutines();
        
       
        StartCoroutine(DelayedStandUp());
    }

    IEnumerator DelayedStandUp()
    {
        
        yield return new WaitForSeconds(delayBeforeStanding);

       
        float time = 0;
        while (time < standUpDuration)
        {
            transform.eulerAngles = Vector3.Lerp(lyingRotation, standingRotation, time / standUpDuration);
            time += Time.deltaTime;
            yield return null;
        }

      
        transform.eulerAngles = standingRotation;
        if (GetComponent<WalkAndWobble>())
        GetComponent<WalkAndWobble>().enabled = true;
        if (GetComponent<JumpAndTurn>())
            GetComponent<JumpAndTurn>().enabled = true;
        if (GetComponent<FlowerWobble>())
            GetComponent<FlowerWobble>().enabled = true;
    }
   
}