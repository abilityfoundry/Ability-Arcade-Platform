using System.IO;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class SaveGameManager : MonoBehaviour
{
    public TextMeshProUGUI[] saveSlotTexts; // Text components for display
    public GameObject[] saveSlotButtons; // Corresponding buttons for each slot
    public GameObject NewGameChildrenPanel, LoadGameChildrenPanel;

    private void Start()
    {
        InitializeSaveSlots();
        ReadSlotsText();
    }

    private void InitializeSaveSlots()
    {
        for (int i = 0; i < saveSlotTexts.Length; i++)
        {
            int index = i;
            string saveFilePath = Application.persistentDataPath + "/saveSlot" + (index + 1) + ".json";
            bool fileExists = File.Exists(saveFilePath);

            // Update text based on file existence
            saveSlotTexts[index].text = fileExists ? $" {JsonUtility.FromJson<GameData>(File.ReadAllText(saveFilePath)).saveDate}"
                                                   : "New Profile " + (index + 1);

            // Update children panel based on file existence
            saveSlotButtons[index].GetComponent<BaseButton>().childrenPanel = fileExists ? LoadGameChildrenPanel
                                                                                      : NewGameChildrenPanel;

            // Remove any existing listeners and add new ones
            Button btn = saveSlotButtons[index].GetComponent<Button>();
            btn.onClick.RemoveAllListeners();
            btn.onClick.AddListener(() => HandleSlotClick(index, fileExists));
            btn.onClick.AddListener(() => saveSlotButtons[index].GetComponent<UIButton>().ChangePanel());
        }

        DeleteAllSaves();
    }

    private void HandleSlotClick(int slotIndex, bool isLoad)
    {
        if (isLoad)
        {
            LoadGame(slotIndex);
            GameObject.Find("Background Panel").GetComponent<TutorialManager>().FinalStep();
        }
        else
        {
            NewGame(slotIndex);
        }
    }

    public void LoadGame(int slotIndex)
    {
        string filePath = Application.persistentDataPath + "/saveSlot" + (slotIndex + 1) + ".json";
        if (File.Exists(filePath))
        {
            GameData data = JsonUtility.FromJson<GameData>(File.ReadAllText(filePath));
            Debug.Log($"Loaded game from slot {slotIndex + 1}");
            GameManager.instance.gameData = data;
        }
        else
        {
            Debug.LogError($"No save file found in slot {slotIndex + 1}");
        }
    }

    public void NewGame(int slotIndex)
    {
        Debug.Log($"Starting new game in slot {slotIndex + 1}");
        GameManager.instance.selectedSaveSlot = slotIndex;
        GameManager.instance.gameData = new GameData();
        GameManager.instance.SaveGameData();
        // Additional logic to initialize new game state
    }
    public async void ReadSlotsText() {

        if (GameManager.isTTSOn)
            await GameManager.TTCControler.GetComponent<OvertoneManager>().ttsPlayer.Speak("Select your profile:");
    }

    public void DeleteAllSaves()
    {
        for (int i = 0; i < saveSlotTexts.Length; i++)
        {
            string saveFilePath = Application.persistentDataPath + "/saveSlot" + (i + 1) + ".json";
            if (File.Exists(saveFilePath))
            {
                File.Delete(saveFilePath);
                Debug.Log($"Deleted save file in slot {i + 1}");
            }
            else
            {
                Debug.Log($"No save file found in slot {i + 1} to delete");
            }

            // 更新 UI 显示
            saveSlotTexts[i].text = "New Profile " + (i + 1);
            saveSlotButtons[i].GetComponent<BaseButton>().childrenPanel = NewGameChildrenPanel;
        }

    
       
    }

}
