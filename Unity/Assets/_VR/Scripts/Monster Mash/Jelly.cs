using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class Jelly : GameItems
{
    public AudioSource audioSource;
    public AudioClip currentClip;
    public Animator anim;

    private void Awake()
    {
        audioSource = GetComponent<AudioSource>();
    }
    public override void SelectItem()
    {
        audioSource.clip = currentClip;
        PlayNoise();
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

    // The info panel shows the jelly larger while it has the focus.
    protected override void FocusArrived()
    {
        SetPanelImageScale(0.8f);
    }

    protected override void FocusLeft()
    {
        SetPanelImageScale(0.52f);
    }

    private static void SetPanelImageScale(float scale)
    {
        PotGameManager.Instance.InfoPanel.GetComponent<InfoPanelUpdate>().itemImage.rectTransform.localScale =
            new Vector3(scale, scale, scale);
    }

    public void PlayNoise() {
        int randomIndex = Random.Range(1, PotGameManager.Instance.jellyClips.Length);
        audioSource.clip = PotGameManager.Instance.jellyClips[randomIndex-1];
        audioSource.Play();

    }
    public void ReSetJelly() {

        anim.Play("Default");
    }
}
