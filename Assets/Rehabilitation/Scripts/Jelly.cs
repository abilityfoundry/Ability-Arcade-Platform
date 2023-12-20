using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class Jelly : GameItems
{
    public AudioSource audioSource;
    public AudioClip currentClip;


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
        if (!NextItem.GetComponent<GameItems>().isSelectable)
        {
            NextItem.GetComponent<GameItems>().GoNext();
            return;
        }
        GameManager.currentItem = NextItem;
        if (GameManager.currentButton.GetComponent<InfoPanelUpdate>() != null)
        {
            GameManager.currentButton.GetComponent<InfoPanelUpdate>().UpdateTitle();
        }

        if (NextItem.GetComponent<GameItems>().isSelectable)
        {
            GameManager.TTCControler.GetComponent<OvertoneManager>().ReadText();
        }


        Pointer.transform.position = NextItem.transform.position + new Vector3(0, 2.5f, -0.1f);
    }

    public override void GoLast()
    {

        if (!LastItem.GetComponent<GameItems>().isSelectable)
        {
            LastItem.GetComponent<GameItems>().GoLast();
            return;
        }
        GameManager.currentItem = LastItem;
        if (GameManager.currentButton.GetComponent<InfoPanelUpdate>() != null)
        {
            GameManager.currentButton.GetComponent<InfoPanelUpdate>().UpdateTitle();
        }

        if (LastItem.GetComponent<GameItems>().isSelectable)
        {
            GameManager.TTCControler.GetComponent<OvertoneManager>().ReadText();
        }

        Pointer.transform.position = NextItem.transform.position + new Vector3(0, 2.5f, -0.1f);

    }

    public void PlayNoise() {
        int randomIndex = Random.Range(1, PotGameManager.potGameManager.jellyClips.Length);
        audioSource.clip = PotGameManager.potGameManager.jellyClips[randomIndex-1];
        audioSource.Play();

    }
}
