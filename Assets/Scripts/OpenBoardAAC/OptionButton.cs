using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using System.IO;

/// <summary>
/// Button placed in the right-hand grid.  May either:
///  • lead to a deeper board (if <see cref="ChildObfPath"/> is set)
///  • act as a leaf that writes <see cref="Label"/> / <see cref="Action"/> to the AAC buffer.
/// </summary>
[RequireComponent(typeof(Button))]
public class OptionButton : BaseButton
{
    /* -------- Data injected by OpenBoardUIManager -------- */
    [Header("Assigned at runtime")]
    public string Label;
    public string ImagePath;
    public string ChildObfPath;   // null / empty ⇒ leaf
    public string Action;         // text or command for leaves

    /* -------- Visuals -------- */
    [Header("Visuals")]
    public Color normalBgColor        = new Color32(100,  80, 200, 255);
    public Color highlightedBgColor   = new Color32( 80, 230, 255, 255);
    public Color normalTextColor      = Color.white;
    public Color highlightedTextColor = Color.white;

    /* -------- cached refs -------- */
    private OpenBoardUIManager uiManager;
    private Button             uiButton;
     public AACTextManager aacTextManager;
    /* ===================================================================== */
    private void Awake()
    {   
        aacTextManager = GameObject.Find("TopInfo").GetComponent<AACTextManager>();
         if (this.transform.Find("HoldIndicator"))
        {
            HoldIndicator = this.transform.Find("HoldIndicator").gameObject;
        }

        if (HoldIndicator)
        {
            progressCircle = HoldIndicator.GetComponent<Image>();
        }

        // Assign parent and initial positions
        if (ButtonParent == null)
        {
            ButtonParent = this.transform.parent.gameObject;
        }
        uiManager = FindObjectOfType<OpenBoardUIManager>();
        uiButton  = GetComponent<Button>();

       
    }

    /* ===================================================================== */
    public override void Highlighted()
    {
        if (bgImage) bgImage.color = highlightedBgColor;
        if (txt)     txt.color     = highlightedTextColor;
    }

    public override void DeHighlighted()
    {
        if (bgImage) bgImage.color = normalBgColor;
        if (txt)     txt.color     = normalTextColor;
    }

    public override void GoNext()  { base.GoNext(); }
    public override void GoLast()  { base.GoLast(); }

    /// <summary>
    /// Executed after the HoldIndicator's tick animation (or an editor click).
    /// </summary>
    public override void GoConfirm()
    {


        // Branch: deeper board vs. leaf node
        if (!string.IsNullOrEmpty(ChildObfPath))
        {
            DeHighlighted();
            aacTextManager.AddToSelection(Label);
            uiManager.EnterChildBoard(ChildObfPath);
        }
        else
        {
            aacTextManager.UpdateOption(Label);
            aacTextManager.AddToSelection(Label);
            aacTextManager.SendSelection();
            // AACTextManager.Instance.AppendText(Label);
        }
    }

    /* -------- Called by OpenBoardUIManager after field injection -------- */
    public void RefreshVisual()
    {
        // Text
        if (txt) txt.text = Label;

        // Background
        if (bgImage) bgImage.color = normalBgColor;

        // Icon (optional)
        if (img && !string.IsNullOrEmpty(ImagePath))
        {
            // 添加平台特定的调试信息
            Debug.Log($"[OptionButton] Platform: {(Application.platform == RuntimePlatform.Android ? "Android" : "Other")}");
            Debug.Log($"[OptionButton] ImagePath: {ImagePath}");
            Debug.Log($"[OptionButton] Application.streamingAssetsPath: {Application.streamingAssetsPath}");
            Debug.Log($"[OptionButton] Application.persistentDataPath: {Application.persistentDataPath}");
            
            // 检查文件是否存在
            if (!File.Exists(ImagePath))
            {
                Debug.LogWarning($"[OptionButton] Image file not found: {ImagePath}");
                
                // 尝试不同的路径格式
                string[] possiblePaths = {
                    ImagePath,
                    ImagePath.Replace(Application.persistentDataPath, Application.streamingAssetsPath),
                    ImagePath.Replace(Application.streamingAssetsPath, Application.persistentDataPath)
                };
                
                foreach (string path in possiblePaths)
                {
                    if (File.Exists(path))
                    {
                        Debug.LogWarning($"[OptionButton] Found image at alternative path: {path}");
                        ImagePath = path;
                        break;
                    }
                }
                
                if (!File.Exists(ImagePath))
                {
                    Debug.LogError($"[OptionButton] Image not found at any path");
                    img.enabled = false;
                    return;
                }
            }
            else
            {
                Debug.Log($"[OptionButton] Image file exists: {ImagePath}");
            }

            // 检查文件格式
            string extension = Path.GetExtension(ImagePath).ToLower();
            if (extension == ".svg")
            {
                Debug.LogWarning($"[OptionButton] SVG format not supported on Quest 3: {ImagePath}");
                img.enabled = false;
            }
            else if (extension == ".png" || extension == ".jpg" || extension == ".jpeg")
            {
                try
                {
                    var bytes = File.ReadAllBytes(ImagePath);
                    Debug.Log($"[OptionButton] File size: {bytes.Length} bytes");
                    
                    if (bytes.Length == 0)
                    {
                        Debug.LogError($"[OptionButton] Image file is empty: {ImagePath}");
                        img.enabled = false;
                    }
                    else
                    {
                        var tex = new Texture2D(2, 2);
                        bool loadSuccess = tex.LoadImage(bytes);
                        
                        if (loadSuccess && tex.width > 0 && tex.height > 0)
                        {
                            img.sprite = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height),
                                        new Vector2(0.5f, 0.5f));
                            img.enabled = true;
                            img.preserveAspect = true;
                            Debug.Log($"[OptionButton] Successfully loaded image: {ImagePath} ({tex.width}x{tex.height})");
                        }
                        else
                        {
                            Debug.LogError($"[OptionButton] Failed to load image: {ImagePath}");
                            img.enabled = false;
                        }
                    }
                }
                catch (System.Exception e)
                {
                    Debug.LogError($"[OptionButton] Exception loading image {ImagePath}: {e.Message}");
                    img.enabled = false;
                }
            }
            else
            {
                Debug.LogWarning($"[OptionButton] Unsupported image format: {extension} for {ImagePath}");
                img.enabled = false;
            }
        }
        else if (img)
        {
            img.enabled = false;
        }

        // Rename GO for hierarchy clarity
        gameObject.name = Label;
    }
}
