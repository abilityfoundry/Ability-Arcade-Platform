using System.Collections;
using System.Collections.Generic;
using DG.Tweening.Core.Easing;
using UnityEngine;
using UnityEngine.EventSystems;
public class PotGameManager : MonoBehaviour
{

    public static PotGameManager potGameManager;
    public GameObject InfoPanel;
    public Animator potAnim;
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
    public Sprite jellyBufferSprite;
    public AnimationClip jellyBufferMonster;
    public Color jellyBufferColor;
    public Color[] pcolor;
    public AudioClip[] jellyClips;
    public AudioClip jellyBufferClip;
    public AudioClip backgroundMusic;
    string[] baseColors = new string[] { "Red", "Yellow", "Blue", "Green" };
    string[] resultColors = new string[] { "Brown", "Light Green", "Cyan", "Orange", "Purple", "Dark Green" };

    Dictionary<(string, string), string> colorMixes = new Dictionary<(string, string), string>();

    void InitializeColorMixes()
    {
        colorMixes.Add(("Green", "Red"), "Brown");
        colorMixes.Add(("Green", "Yellow"), "Light Green");
        colorMixes.Add(("Blue", "Green"), "Cyan");       // 修改为正确顺序
        colorMixes.Add(("Red", "Yellow"), "Orange");
        colorMixes.Add(("Blue", "Red"), "Purple");       // 修改为正确顺序
        colorMixes.Add(("Blue", "Yellow"), "Dark Green"); // 确认顺序正确
        Debug.Log("初始化颜色混合");                                                 // 注意：没有添加相同颜色的组合，因为它们不会产生新颜色
    }

    public string MixColors(string color1, string color2)
    {
        var colors = new List<string> { color1, color2 };
        colors.Sort(); // 确保顺序一致
        switch (colorMixes[(colors[0], colors[1])]) {
            case "Brown":
                currentPotion.currentColor = pcolor[0];
                currentPotion.currentSprite = potionSprites[0];
                currentPotion.GetComponent<MeshRenderer>().material = potionMaterial[0];
                jellyBufferMonster = jellyMonster[1];
                jellyBufferSprite = jellySprites[1];
                jellyBufferColor = pcolor[0];
                break;
            case "Light Green":
                currentPotion.currentColor = pcolor[1];
                currentPotion.currentSprite = potionSprites[1];
                currentPotion.GetComponent<MeshRenderer>().material = potionMaterial[1];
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
                break;
            case "Orange":
                currentPotion.currentColor = pcolor[3];
                currentPotion.currentSprite = potionSprites[3];
                currentPotion.GetComponent<MeshRenderer>().material = potionMaterial[3];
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
                jellyBufferColor = pcolor[4];
                break;
            case "Dark Green":
                currentPotion.currentColor = pcolor[5];
                currentPotion.currentSprite = potionSprites[5];
                currentPotion.GetComponent<MeshRenderer>().material = potionMaterial[5];
                jellyBufferMonster = jellyMonster[6];
                jellyBufferSprite = jellySprites[6];
                jellyBufferColor = pcolor[5];
                break;

        }
        
        return colorMixes[(colors[0], colors[1])];
    }
    private void Awake()
    {
        Debug.Log(EventSystem.current.currentSelectedGameObject);
        GameManager.currentButton = InfoPanel;
        GameManager.currentItem = Green.gameObject;
        DynamicInputManager.isGameMode = true;
        potGameManager = this.gameObject.GetComponent<PotGameManager>();
        GameManager.instance.SwitchBackgroundMusic(backgroundMusic, 2f);
        
        
        InitializeColorMixes();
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

    public void MixedInPot() {
        potAnim.Play(MixColors(firstColor, secondColor));
        GameManager.currentItem = pot.gameObject;
        pot.Pointer.SetActive(true);
        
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
     
        Green.ResetHerb();
        Yellow.ResetHerb();
        Blue.ResetHerb();
        Red.ResetHerb();
        InfoPanel.GetComponent<InfoPanelUpdate>().UpdateTitle();


    }


}
