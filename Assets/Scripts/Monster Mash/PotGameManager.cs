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
    public GameObject targetBoard,TargetMonster,checkmark;
    
    public GameObject MixElement1, MixElement2, MixResult;
    public Animator potAnim;
    public FadeScreenManager fadeScreen;
    bool checkedFirstSelected = false;
    public static bool isFirstInPot;
    public static bool isSecondInPot;
    public static string firstColor,secondColor;
    public Herb Green, Red, Blue, Yellow;
    public Potion currentPotion;
    public Jelly currentJelly;
    public Pot pot;
    public Book book;
    public Sprite[] potionSprites;
    public Material[] potionMaterial;
    public AnimationClip[] jellyMonster;
    public Sprite[] jellySprites;
    public Sprite MixDefaultSprite;
    public Sprite jellyBufferSprite;
    public AnimationClip jellyBufferMonster;
    public Color jellyBufferColor;
    public Color[] pcolor; 
    public AudioClip[] jellyClips;
    public AudioClip jellyBufferClip;
    public AudioClip backgroundMusic;
    public MonsterMashLevel[] Levels;

    private MonsterMashLevel currentLevel;

    string[] baseColors = new string[] { "Red", "Yellow", "Blue", "Green" };
    string[] resultColors = new string[] { "Brown", "Light Green", "Cyan", "Orange", "Purple", "Dark Green" };
    public string currentResultColor = "";
    public int currentResultNumber = 0;
    public string targetResultColor = "";
    public int targetResultNumber = 0;
    Dictionary<(string, string), string> colorMixes = new Dictionary<(string, string), string>();

    void InitializeColorMixes()
    {
        colorMixes.Add(("Green", "Red"), "Brown");
        colorMixes.Add(("Green", "Yellow"), "Light Green");
        colorMixes.Add(("Blue", "Green"), "Cyan");       
        colorMixes.Add(("Red", "Yellow"), "Orange");
        colorMixes.Add(("Blue", "Red"), "Purple");       
        colorMixes.Add(("Blue", "Yellow"), "Dark Green"); 
        Debug.Log("Initializing color combinations");                                                 
    }

    public string MixColors(string color1, string color2)
    {
        var colors = new List<string> { color1, color2 };
        colors.Sort();
        switch (colorMixes[(colors[0], colors[1])]) {
            case "Brown":
                currentPotion.currentColor = pcolor[0];
                currentPotion.currentSprite = potionSprites[0];
                currentPotion.GetComponent<MeshRenderer>().material = potionMaterial[0];
                jellyBufferMonster = jellyMonster[1];
                jellyBufferSprite = jellySprites[1];
               // MixResult.GetComponent<Image>().sprite = jellySprites[1];
                jellyBufferColor = pcolor[0];
                break;
            case "Light Green":
                currentPotion.currentColor = pcolor[1];
                currentPotion.currentSprite = potionSprites[1];
                currentPotion.GetComponent<MeshRenderer>().material = potionMaterial[1];
              //  MixResult.GetComponent<Image>().sprite = jellySprites[2];
                jellyBufferMonster = jellyMonster[2];
                jellyBufferSprite = jellySprites[2];
                jellyBufferColor = pcolor[1];
                break;
            case "Cyan":
                currentPotion.currentColor = pcolor[2];
                currentPotion.currentSprite = potionSprites[2];
                currentPotion.GetComponent<MeshRenderer>().material = potionMaterial[2];
                jellyBufferMonster = jellyMonster[3];
                jellyBufferSprite = jellySprites[3];
                jellyBufferColor = pcolor[2];
               // MixResult.GetComponent<Image>().sprite = jellySprites[3];
                break;
            case "Orange":
                currentPotion.currentColor = pcolor[3];
                currentPotion.currentSprite = potionSprites[3];
                currentPotion.GetComponent<MeshRenderer>().material = potionMaterial[3];
               // MixResult.GetComponent<Image>().sprite = jellySprites[4];
                jellyBufferMonster = jellyMonster[4];
                jellyBufferSprite = jellySprites[4];
                jellyBufferColor = pcolor[3];
                break;
            case "Purple":
                currentPotion.currentColor = pcolor[4];
                currentPotion.currentSprite = potionSprites[4];
                currentPotion.GetComponent<MeshRenderer>().material = potionMaterial[4];
                jellyBufferMonster = jellyMonster[5];
                jellyBufferSprite = jellySprites[5];
               // MixResult.GetComponent<Image>().sprite = jellySprites[5];
                jellyBufferColor = pcolor[4];
                break;
            case "Dark Green":
                currentPotion.currentColor = pcolor[5];
                currentPotion.currentSprite = potionSprites[5];
                currentPotion.GetComponent<MeshRenderer>().material = potionMaterial[5];
                jellyBufferMonster = jellyMonster[6];
                jellyBufferSprite = jellySprites[6];
                //MixResult.GetComponent<Image>().sprite = jellySprites[6];
                jellyBufferColor = pcolor[5];
                break;

        }
        
        return colorMixes[(colors[0], colors[1])];
    }
    private void Awake()
    {
        InitializeColorMixes();
        Debug.Log(EventSystem.current.currentSelectedGameObject);
        GameManager.currentButton = InfoPanel;
        GameManager.currentItem = Green.gameObject;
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
    public void LoadLevel(int levelIndex) {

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
        potAnim.Play(currentResultColor);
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
        GameManager.currentItem = Green.gameObject;
        Green.Pointer.SetActive(true);
        GameManager.currentButton.GetComponent<InfoPanelUpdate>().GameReset();
        if (GameManager.isTTSOn)
        {
            GameManager.TTCControler.GetComponent<OvertoneManager>().ReadText();
        }
        checkmark.SetActive(false);
        currentResultColor = "";
        Green.ResetHerb();
        Yellow.ResetHerb();
        Blue.ResetHerb();
        Red.ResetHerb();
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
