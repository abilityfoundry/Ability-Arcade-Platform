using System.Collections;
using System.Collections.Generic;
using DG.Tweening.Core.Easing;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class PotGameManager : MonoBehaviour
{

    public static PotGameManager instance;
    public GameObject InfoPanel;
    public GameObject targetBoard,TargetMonster,checkmark,ColorsParent;
    
    public GameObject MixElement1, MixElement2, MixResult;
    public Animator potAnim;
    public FadeScreenManager fadeScreen;
    bool checkedFirstSelected = false;
    public static bool isFirstInPot;
    public static bool isSecondInPot;
    public static string firstColor,secondColor;
    public Colors Slot1, Slot2, Slot3, Slot4;
    public Colors Red, Yellow, Blue, White, Black;
    public Potion currentPotion;
    public Jelly currentJelly;
    public Pot pot;
    public Book book;
    public Sprite[] potionSprites;
    //public Material[] potionMaterial;
  //  public AnimationClip[] jellyMonster;
    public Sprite[] jellySprites;
    public Sprite MixDefaultSprite;
    public Sprite jellyBufferSprite;
   // public AnimationClip jellyBufferMonster;
    public Color jellyBufferColor;
    public Color[] pcolor; 
    public AudioClip[] jellyClips;
    public AudioClip jellyBufferClip;
    public AudioClip backgroundMusic;
    public MonsterMashLevel[] Levels;

    private MonsterMashLevel currentLevel;

  
    public string currentResultColor = "";
    public int currentResultNumber = 0;
    public string targetResultColor = "";
    public int targetResultNumber = 0;
    Dictionary<(string, string), string> colorMixes = new Dictionary<(string, string), string>();
   
    private Dictionary<string, int> colorToIndex = new Dictionary<string, int>();

 
    void InitializeColorToSpriteMap()
    {

        colorToIndex.Add("Orange",1);
        colorToIndex.Add("Purple", 2);
        colorToIndex.Add("Green", 3);
        colorToIndex.Add("Pink", 4);
        colorToIndex.Add("Light Blue", 5);
        colorToIndex.Add("Light Yellow", 6);
        colorToIndex.Add("Dark Red", 7);
        colorToIndex.Add("Dark Blue",8);
        colorToIndex.Add("Dark Yellow", 9);
        colorToIndex.Add("Grey", 10);
    }

   
    int GetIndexByColor(string color)
    {
        if (colorToIndex.TryGetValue(color, out var index))
        {
            return index;
        }
        else
        {
           
            return 0; 
        }
    }

    void InitializeColorMixes()
    {
        colorMixes.Clear(); 

        
        colorMixes.Add(("Red", "Yellow"), "Orange"); 
        colorMixes.Add(("Blue", "Red"), "Purple");  
        colorMixes.Add(("Blue", "Yellow"), "Green"); 

     
        colorMixes.Add(("Red", "White"), "Pink");
        colorMixes.Add(("Blue", "White"), "Light Blue");
        colorMixes.Add(("White", "Yellow"), "Light Yellow"); 

     
        colorMixes.Add(("Black", "Red"), "Dark Red"); 
        colorMixes.Add(("Black", "Blue"), "Dark Blue"); 
        colorMixes.Add(("Black", "Yellow"), "Dark Yellow");
        colorMixes.Add(("Black", "White"), "Grey");


    }
    public string MixColors(string color1, string color2)
    {
        var colors = new List<string> { color1, color2 };
        colors.Sort();   
        currentPotion.currentColor = pcolor[GetIndexByColor(colorMixes[(colors[0], colors[1])])-1];
        currentPotion.currentSprite = potionSprites[GetIndexByColor(colorMixes[(colors[0], colors[1])]) - 1];
        jellyBufferSprite = jellySprites[GetIndexByColor(colorMixes[(colors[0], colors[1])])];
        currentPotion.GetComponent<SpriteRenderer>().sprite = potionSprites[GetIndexByColor(colorMixes[(colors[0], colors[1])]) - 1];
        jellyBufferColor = pcolor[GetIndexByColor(colorMixes[(colors[0], colors[1])]) - 1];
        return colorMixes[(colors[0], colors[1])];
    }
    private void Awake()
    {
        InitializeColorMixes();
        InitializeColorToSpriteMap();
        Debug.Log(EventSystem.current.currentSelectedGameObject);
        GameManager.currentButton = InfoPanel;
       GameManager.currentItem = Slot1.gameObject;
        DynamicInputManager.isGameMode = true;
        instance = this.gameObject.GetComponent<PotGameManager>();
        GameManager.instance.SwitchBackgroundMusic(backgroundMusic, 2f);
        LoadLevel(GameManager.instance.gameData.MonsterMashLevel);
        Debug.Log("game data level" + GameManager.instance.gameData.MonsterMashLevel);
      
    }

    private void Start()
    {
        GameManager.currentOS = GameManager.MonsterMashOS;
        GameManager.AddOffset();
    }
    private void Update()
    {
//        Debug.Log(EventSystem.current.currentSelectedGameObject);
        if (!checkedFirstSelected)
        {
            if (EventSystem.current.currentSelectedGameObject != null)
            {
                GameManager.currentItem = EventSystem.current.currentSelectedGameObject;
                Debug.Log("初始选择物体"+EventSystem.current.currentSelectedGameObject.name);
            }
            else 
            {
                Debug.Log("NOT DEFINE");
            }
            
            checkedFirstSelected = true;
        }
    }

    private void CopyValue(Colors color,Colors colorPrefab) {
        color.itemTag = colorPrefab.itemTag;
        color.itemSprite = colorPrefab.itemSprite;
        color.itemColor = colorPrefab.itemColor;
        color.MonsterColor = colorPrefab.MonsterColor;
        color.MonsterImage = colorPrefab.MonsterImage;
        color.Anim = colorPrefab.Anim;
        color.gameObject.GetComponent<SpriteRenderer>().sprite = color.itemSprite;
    }
    private void AssignSlot(Colors slot, Colors slotPrefab)
    {
        if (slotPrefab == null)
        {
            slot.GetComponent<SpriteRenderer>().enabled = false;
            slot.GetComponent<GameItems>().enabled = false;
            slot.enabled = false;
        }
        else
        {
            slot.GetComponent<SpriteRenderer>().enabled = true;
            slot.GetComponent<GameItems>().enabled = true;
            slot.enabled = true;

            CopyValue(slot, slotPrefab);
        }
    }
    private void AssignSlots(int levelIndex)
    {
        if (levelIndex > 3)
        {
            levelIndex = 3;
        }
        AssignSlot(Slot1, Levels[levelIndex].slot1);
        AssignSlot(Slot2, Levels[levelIndex].slot2);
        AssignSlot(Slot3, Levels[levelIndex].slot3);
        AssignSlot(Slot4, Levels[levelIndex].slot4);
    }




    public void LoadLevel(int levelIndex) {

        AssignSlots(levelIndex);
        ColorsParent.GetComponent<SetupButtons>().SetUpButtons();
        if (levelIndex == 0) {
            Debug.Log("CurrentLevelIndex is 0,set targetboard to inactive");
            currentLevel = Levels[0];
            targetBoard.SetActive(false);
            TargetMonster.GetComponent<SpriteRenderer>().sprite = currentLevel.levelSprite;
            targetResultColor = currentLevel.levelTargetColor;
            targetResultNumber = currentLevel.levelTargetNumber;
            return;
        }
        if (levelIndex > 3) {
            LoadLevel(3);
            return;
        }
        currentLevel = Levels[levelIndex];
        Debug.Log("CurrentLevelIndex:" + levelIndex+"activate targetvoard");
        targetBoard.SetActive(true);
            TargetMonster.GetComponent<SpriteRenderer>().sprite = currentLevel.levelSprite;
            targetResultColor = currentLevel.levelTargetColor;
            targetResultNumber = currentLevel.levelTargetNumber;
        
 
 
    }
    public void MixedInPot() {
        currentResultColor = MixColors(firstColor, secondColor);
        potAnim.Play("Dark Green");
        
        GameManager.currentItem = pot.gameObject;
        pot.Pointer.SetActive(true);
        
    }
    public void CheckLevelFinished() {
        if (currentLevel.levelIndex == 0)
        {
            GoNextLevel();
            Debug.Log("Tutorial Level Finished");
            return;
        }
        if (currentResultColor == targetResultColor && currentResultNumber == targetResultNumber)
        {
           
            checkmark.SetActive(true);
            checkmark.GetComponent<Animator>().Play("checkMark");
            GoNextLevel();
        }
        else {
            return;
        }

    }
    public void ResetPotGame()
    {
       
        
        isFirstInPot = false;
        isSecondInPot = false;
        GameManager.currentItem = Slot1.gameObject;
        Slot1.Pointer.SetActive(true);
        GameManager.currentButton.GetComponent<InfoPanelUpdate>().GameReset();
        if (GameManager.isTTSOn)
        {
            GameManager.TTCControler.GetComponent<OvertoneManager>().ReadText();
        }
        checkmark.SetActive(false);
        currentResultColor = "";
        Slot1.ResetColor();
        Slot2.ResetColor();
        Slot3.ResetColor();
        Slot4.ResetColor();
        ColorsParent.GetComponent<SetupButtons>().SetUpButtons();
        currentJelly.ReSetJelly();
        MixResult.GetComponent<Image>().sprite = MixDefaultSprite;
        MixElement1.GetComponent<Image>().sprite = MixDefaultSprite;
        MixElement2.GetComponent<Image>().sprite = MixDefaultSprite;
        InfoPanel.GetComponent<InfoPanelUpdate>().UpdateTitle();


    }
    public void GoNextLevel() {
       
        StartCoroutine(MonsterMashGoNextLevel());
    }
    IEnumerator MonsterMashGoNextLevel()
    {
        
        yield return new WaitForSeconds(1.5f);
        fadeScreen.FadeOut();
        yield return new WaitForSeconds(fadeScreen.fadeDuration);
        ResetPotGame();
        LoadLevel(currentLevel.levelIndex + 1);
        GameManager.instance.gameData.MonsterMashLevel = currentLevel.levelIndex;
        GameManager.instance.SaveGameData();
        Debug.Log("Go Next level");
        fadeScreen.FadeIn();
    }

}
