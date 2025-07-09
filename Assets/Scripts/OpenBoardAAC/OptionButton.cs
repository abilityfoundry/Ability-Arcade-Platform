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

        // Icon (optional) - Use coroutine async loading to avoid race conditions
        if (img && !string.IsNullOrEmpty(ImagePath))
        {
            StartCoroutine(LoadImageSafely());
        }
        else if (img)
        {
            img.enabled = false;
        }

        // Rename GO for hierarchy clarity
        gameObject.name = Label;
    }

    /// <summary>
    /// Safely load image with retry mechanism and race condition protection
    /// </summary>
    private System.Collections.IEnumerator LoadImageSafely()
    {
        const int maxRetries = 3;
        const float retryDelay = 0.1f;
        
        for (int attempt = 0; attempt < maxRetries; attempt++)
        {
            // Validate components are still valid (prevent loading if button is being destroyed)
            if (img == null || this == null || gameObject == null)
            {
                yield break;
            }

            bool shouldRetry = false;
            bool shouldBreak = false;
            
            try
            {
                string validImagePath = FindValidImagePath(ImagePath);
                
                if (string.IsNullOrEmpty(validImagePath))
                {
                    if (attempt == maxRetries - 1) // Last attempt failed
                    {
                        Debug.LogWarning($"[OptionButton] Image path not found after {maxRetries} attempts: {ImagePath}");
                        img.enabled = false;
                    }
                    else
                    {
                        shouldRetry = true;
                    }
                }
                else
                {
                    // Load image data
                    byte[] imageData = File.ReadAllBytes(validImagePath);
                    
                    // Validate component still exists before creating texture
                    if (img == null || this == null)
                    {
                        shouldBreak = true;
                    }
                    else
                    {
                        // Create and apply texture
                        Texture2D texture = new Texture2D(2, 2);
                        if (texture.LoadImage(imageData))
                        {
                            // Clean up previous texture to prevent memory leaks
                            if (img.sprite != null && img.sprite.texture != null)
                            {
                                DestroyImmediate(img.sprite.texture);
                            }
                            
                            img.sprite = Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height), Vector2.one * 0.5f);
                            img.enabled = true;
                            img.preserveAspect = true;
                            shouldBreak = true; // Success, exit retry loop
                        }
                        else
                        {
                            DestroyImmediate(texture);
                            shouldRetry = true;
                        }
                    }
                }
            }
            catch (System.Exception ex)
            {
                Debug.LogWarning($"[OptionButton] Error loading image (attempt {attempt + 1}/{maxRetries}): {ex.Message}");
                shouldRetry = true;
            }
            
            if (shouldBreak) break;
            if (shouldRetry && attempt < maxRetries - 1)
            {
                yield return new WaitForSeconds(retryDelay * (attempt + 1)); // Exponential backoff
            }
        }
    }

    /// <summary>
    /// 尝试加载图片文件，返回加载结果
    /// </summary>
    private (bool success, bool shouldRetry, Texture2D texture) TryLoadImageFile(string imagePath)
    {
        try
        {
            // 双重检查文件存在性
            if (!File.Exists(imagePath))
            {
                return (false, true, null); // 文件不存在，可以重试
            }

            byte[] bytes = File.ReadAllBytes(imagePath);
            
            // 验证数据
            if (bytes == null || bytes.Length == 0)
            {
                Debug.LogError($"[OptionButton] Image file is empty: {imagePath}");
                return (false, false, null); // 文件为空，不需要重试
            }

            // 创建纹理
            var tex = new Texture2D(2, 2);
            bool loadSuccess = tex.LoadImage(bytes);
            
            if (loadSuccess && tex.width > 0 && tex.height > 0)
            {
                return (true, false, tex); // 成功
            }
            else
            {
                Debug.LogError($"[OptionButton] Failed to create texture from image: {imagePath}");
                Destroy(tex);
                return (false, false, null); // 纹理创建失败，不需要重试
            }
        }
        catch (System.IO.IOException ioEx)
        {
            Debug.LogWarning($"[OptionButton] IO Exception loading image {imagePath}: {ioEx.Message}");
            return (false, true, null); // IO异常，可以重试
        }
        catch (System.Exception ex)
        {
            Debug.LogError($"[OptionButton] Unexpected exception loading image {imagePath}: {ex.Message}");
            return (false, false, null); // 其他异常，不重试
        }
    }

    /// <summary>
    /// 查找有效的图片路径，包含路径修正逻辑
    /// </summary>
    private string FindValidImagePath(string originalPath)
    {
        if (string.IsNullOrEmpty(originalPath))
            return null;

        // 首先检查原始路径
        if (File.Exists(originalPath))
            return originalPath;

        // 尝试不同的路径格式
        string[] possiblePaths = {
            originalPath,
            originalPath.Replace(Application.persistentDataPath, Application.streamingAssetsPath),
            originalPath.Replace(Application.streamingAssetsPath, Application.persistentDataPath),
            // 添加更多路径修正选项
            Path.Combine(Application.streamingAssetsPath, Path.GetFileName(originalPath)),
            Path.Combine(Application.persistentDataPath, Path.GetFileName(originalPath))
        };
        
        foreach (string path in possiblePaths)
        {
            try
            {
                if (!string.IsNullOrEmpty(path) && File.Exists(path))
                {
                    Debug.LogWarning($"[OptionButton] Found image at alternative path: {path}");
                    return path;
                }
            }
            catch (System.Exception ex)
            {
                Debug.LogWarning($"[OptionButton] Exception checking path {path}: {ex.Message}");
                continue;
            }
        }
        
        return null; // 所有路径都无效
    }
}
