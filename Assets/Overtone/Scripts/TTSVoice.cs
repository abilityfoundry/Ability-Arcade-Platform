using LeastSquares.Overtone;
using UnityEngine;

namespace Assets.Overtone.Scripts
{
    public class TTSVoice : MonoBehaviour
    {
        public string voiceName;
        public int speakerId;
        private string oldVoiceName;
        private int oldSpeakerId;
        public TTSVoiceNative VoiceModel { get; private set; }
        private void Awake()
        {
            if (voiceName != oldVoiceName)
            {
                oldVoiceName = voiceName;
                VoiceModel?.Dispose();

                VoiceModel = TTSVoiceNative.LoadVoiceFromResources(voiceName);
                if (VoiceModel == null)
                {
                    Debug.LogError($"Failed to load voice model for voice name: {voiceName}");
                }
            }

            if (speakerId != oldSpeakerId)
            {
                oldSpeakerId = speakerId;
                if (VoiceModel != null)
                {
                    VoiceModel.SetSpeakerId(speakerId);
                }
                else
                {
                    Debug.LogError("Attempted to set speaker ID on a null VoiceModel");
                }
            }
        }
        void Update()
        {
            if (voiceName != oldVoiceName)
            {
                oldVoiceName = voiceName;
                VoiceModel?.Dispose();

                VoiceModel = TTSVoiceNative.LoadVoiceFromResources(voiceName);
                if (VoiceModel == null)
                {
                    Debug.LogError($"Failed to load voice model for voice name: {voiceName}");
                }
            }

            if (speakerId != oldSpeakerId)
            {
                oldSpeakerId = speakerId;
                if (VoiceModel != null)
                {
                    VoiceModel.SetSpeakerId(speakerId);
                }
                else
                {
                    Debug.LogError("Attempted to set speaker ID on a null VoiceModel");
                }
            }
        }

        void OnDestroy()
        {
            VoiceModel?.Dispose();
        }
    }
}