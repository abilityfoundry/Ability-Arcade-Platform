using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

public class Door : GameItems
{
    public Animator Anim;
    public AudioSource audioSource;
    public Transform fixedPointerPosition;
    public GameObject doorlight;
    private void Awake()
    {
        Anim = GetComponent<Animator>();
        audioSource = GetComponent<AudioSource>();
    }
    public override void SelectItem()
    {
        SceneTransationManager.Instance.LoadSceneByName("Main Menu");
       
       
      

    }
    public override void GoNext()
    {
        PotGameManager.NavPressCount++;
        StepFocus(true);
    }

    public override void GoLast()
    {
        PotGameManager.NavPressCount++;
        StepFocus(false);
    }

    protected override void FocusArrived()
    {
        Anim.Play("DoorHalfOpen");
        doorlight.SetActive(true);
    }

    protected override void FocusLeft()
    {
        Anim.Play("DoorClose");
        doorlight.SetActive(false);
    }
}
