using System.Collections;
using System.Collections.Generic;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using LeastSquares.Overtone;
public class OvertoneManager : MonoBehaviour
{
    public TTSPlayer ttsPlayer;

    public async void ReadText() {
        if (ttsPlayer.Voice == null)
        {
            Debug.LogError("TTSVoice instance is null");
        }
        else if (ttsPlayer.Voice.VoiceModel == null)
        {
            Debug.LogError("TTSVoice.VoiceModel is null");
        }
        else
        {
            await ttsPlayer.Speak(GameManager.currentButton.GetComponent<BaseButton>().tag);
//            Debug.Log("Preparing to read: "+ GameManager.currentButton.GetComponent<UIButton>().tag);
        }

    }
    }

