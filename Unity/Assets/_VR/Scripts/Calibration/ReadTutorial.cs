using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TMPro;
using System.Text;

public class ReadTutorial : MonoBehaviour
{
    public string tutorialText;
    public List<DynamicButtonIcon> textList = new List<DynamicButtonIcon>();
    
    // Flag to prevent duplicate TTS calls
    private static bool isCurrentlyReading = false;
    private static float lastReadingTime = 0f;
    private const float MIN_READING_INTERVAL = 0.5f; // Minimum interval between readings
    
    private void Start()
    {
        SetText();
        // Allow first reading when entering scene for the first time, but prevent duplicate calls
        if (!isCurrentlyReading && (lastReadingTime == 0f || Time.time - lastReadingTime > MIN_READING_INTERVAL))
        {
            startReading();
        }
    }

    public void SetText() {
        StringBuilder stringBuilder = new StringBuilder();

        // Iterate over the list with foreach
        foreach (DynamicButtonIcon text in textList)
        {
            if (stringBuilder.Length > 0)
            {
                stringBuilder.Append(", ");  // Add a comma separator
            }
            
            // Use the new button icon system
            if (text.useStoredIconInfo && !text.NoIcon)
            {
                // Use button names rather than sprite tags for TTS
                string buttonName = text.isPrimary ?
                    InputProfile.PrimaryButtonName :
                    InputProfile.SecondaryButtonName;
                
                // Use default text if the button name is empty
                if (string.IsNullOrEmpty(buttonName))
                {
                    buttonName = text.isPrimary ? "primary button" : "secondary button";
                }
                
                // Add debug logging
                Debug.Log($"TTS Text Generation - isPrimary: {text.isPrimary}, buttonName: {buttonName}, prefix: {text.prefix}, suffix: {text.suffix}");
                
                stringBuilder.Append(text.prefix + " " + buttonName + " " + text.suffix);
            }
            else if (text.NoIcon)
            {
               
                stringBuilder.Append(text.prefix + text.suffix);
            }
            else
            {
                
                stringBuilder.Append(text.prefix + " " + text.buttonName + " " + text.suffix);
            }
        }

        tutorialText = stringBuilder.ToString();
        Debug.Log("Generated tutorial text: " + tutorialText);
    }

    public async void startReading() {
        // Prevent duplicate readings with a small time window
        if (isCurrentlyReading || Time.time - lastReadingTime < MIN_READING_INTERVAL)
        {
            Debug.Log($"[ReadTutorial] Skipping duplicate TTS call. isReading: {isCurrentlyReading}, timeSinceLastCall: {Time.time - lastReadingTime}");
            return;
        }
        
        isCurrentlyReading = true;
        lastReadingTime = Time.time;
        
        Debug.Log($"[ReadTutorial] Starting TTS reading: {tutorialText}");
        
        // Guards submission, not audible duration: Unity announcements expose no
        // completion callback. MIN_READING_INTERVAL still suppresses rapid repeats.
        await Narration.SpeakAndWait(tutorialText);

        isCurrentlyReading = false;
    }
}
