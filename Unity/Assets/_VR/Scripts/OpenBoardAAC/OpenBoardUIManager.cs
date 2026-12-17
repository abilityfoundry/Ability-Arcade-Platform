using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using Newtonsoft.Json;                       
using System.Collections;

public class OpenBoardUIManager : MonoBehaviour
{
    
    public static OpenBoardUIManager instance;

   
    [Header("Category Panel (Left)")]
    [Tooltip("Parent for instantiated category prefabs")]
    public Transform categoryContainer;
    [Tooltip("Prefab that already has <CategoryButton> + <BaseButton> + Image + Text")]
    public GameObject categoryPrefab;

    // ────────────────────────────── Inspector – Grid (right)
    [Header("Grid Panel (Right)")]
    [Tooltip("Parent for instantiated option prefabs")]
    public Transform gridContainer;
    [Tooltip("Prefab that already has <OptionButton> + <BaseButton> + Image + Text")]
    public GameObject optionPrefab;

    // ────────────────────────────── Inspector – Paging
    [Header("Grid Paging")]
    [Min(1)] public int visibleRows = 3;   // rows per page
    [Min(1)] public int visibleColumns = 3;   // columns per page
    public GameObject prevPageButton;
    public GameObject nextPageButton;
    [Header("Optional – Static preview slot")]
    public GameObject staticPreviewRoot;
    private GameObject _currentStatic;

    // ────────────────────────────── Public – fallback for LookAtCheck
    [HideInInspector] public BaseButton defaultFallbackBtn;
    [Header("Setting Panel Navigation")]
    public GameObject settingButton;  // Assign SettingButton to restore focus when returning from the settings panel
    public GameObject backButton;     // Assign BackButton to clear its highlight

    // ────────────────────────────── Private fields
    private string packagesRootPath;                     // …/StreamingAssets/OpenBoardPackages
    private string currentBoardFolderPath;               // folder that owns the grid board
    private readonly Dictionary<string, OpenBoard> cache = new();

    public readonly List<string> boardStack = new();    // full .obf paths – depth navigation
    private OpenBoard currentGridBoard;
    public int currentPage = 0;                  // page index (0-based)
    private GameObject lastSelectedCategory;             // for return from grid

    // ────────────────────────────── Send
    private OpenBoardSendButton sendButton;
    private AACTextManager aacTextManager;

    /// <summary>True while a static panel such as Grid Settings covers the grid.</summary>
    public bool ShowingStaticPanel => _currentStatic != null;

    /// <summary>
    /// Makes the Send button from the Back button, mirrored to the panel's
    /// other top corner, so every Home scene gets the same one. It joins the
    /// grid's navigation ring after Back while it is shown.
    /// </summary>
    private void CreateSendButton()
    {
        if (backButton == null) return;
        aacTextManager = GameObject.Find("TopInfo").GetComponent<AACTextManager>();
        var back = backButton.GetComponent<OpenBoardBackButton>();

        GameObject go = Instantiate(backButton, backButton.transform.parent);
        go.name = "RightPanelSendButton";
        DestroyImmediate(go.GetComponent<OpenBoardBackButton>());
        sendButton = go.AddComponent<OpenBoardSendButton>();
        sendButton.tag = "Send";
        sendButton.txt = go.GetComponentInChildren<TMPro.TextMeshProUGUI>(true);
        if (back != null)
        {
            sendButton.normalBg = back.normalBg;
            sendButton.highlightedBg = back.highlightedBg;
            if (back.bgImage != null)
            {
                Transform bg = go.transform.Find(back.bgImage.gameObject.name);
                sendButton.bgImage = bg != null ? bg.GetComponent<Image>() : null;
            }
        }
        if (sendButton.bgImage == null) sendButton.bgImage = go.GetComponentInChildren<Image>(true);
        sendButton.DeHighlighted();

        var from = (RectTransform)backButton.transform;
        var to = (RectTransform)go.transform;
        to.anchorMin = new Vector2(1f - from.anchorMax.x, from.anchorMin.y);
        to.anchorMax = new Vector2(1f - from.anchorMin.x, from.anchorMax.y);
        to.pivot = new Vector2(1f - from.pivot.x, from.pivot.y);
        to.anchoredPosition = new Vector2(-from.anchoredPosition.x, from.anchoredPosition.y);

        // "Could not send. Try again" is longer than "<Back": the label and its
        // highlight grow leftwards from the corner and stay on one line.
        if (sendButton.txt != null)
        {
            sendButton.txt.horizontalAlignment = TMPro.HorizontalAlignmentOptions.Right;
            sendButton.txt.textWrappingMode = TMPro.TextWrappingModes.NoWrap;
            foreach (RectTransform part in new[] { sendButton.txt.rectTransform, sendButton.bgImage != null ? sendButton.bgImage.rectTransform : null })
            {
                if (part == null || part == to) continue;
                float extra = part.sizeDelta.x * 2f;
                part.sizeDelta = new Vector2(part.sizeDelta.x + extra, part.sizeDelta.y);
                part.anchoredPosition = new Vector2(part.anchoredPosition.x - extra / 2f, part.anchoredPosition.y);
            }
        }

        go.SetActive(false);
        SetupButtons ring = gridContainer.GetComponent<SetupButtons>();
        if (ring != null && !ring.SuffixButtons.Contains(go.transform))
        {
            int at = ring.SuffixButtons.IndexOf(backButton.transform);
            ring.SuffixButtons.Insert(at < 0 ? ring.SuffixButtons.Count : at + 1, go.transform);
        }
    }

    private void Update()
    {
        if (sendButton == null) return;
        bool show = sendButton.Sending ||
                    (!ShowingStaticPanel && !string.IsNullOrWhiteSpace(aacTextManager.Sentence));
        if (sendButton.gameObject.activeSelf != show)
        {
            if (!show && GameManager.currentButton == sendButton.gameObject)
            {
                sendButton.DeHighlighted();
                SetCurrentAndHighlight(backButton);
            }
            sendButton.gameObject.SetActive(show);
            if (!ShowingStaticPanel) gridContainer.GetComponent<SetupButtons>()?.SetUpButtons();
        }
        if (show) sendButton.Refresh();
    }

    /// <summary>After a request is sent: the category's first board, first word focused.</summary>
    public void ShowCategoryRoot()
    {
        if (boardStack.Count == 0) return;
        if (GameManager.currentButton != null)
            GameManager.currentButton.GetComponent<BaseButton>()?.DeHighlighted();
        boardStack.RemoveRange(1, boardStack.Count - 1);
        currentPage = 0;
        ShowBoardPaged(boardStack[0], setFocus: true);
    }

    // ────────────────────────────── Unity life-cycle
    private void Awake()
    {
        if (instance == null) instance = this;
 
        // Ensure OpenBoardInitCopier has initialized
        if (OpenBoardPath.PackagesRoot == null)
        {
            // Initialize manually if OpenBoardInitCopier is absent
            #if UNITY_ANDROID && !UNITY_EDITOR
                OpenBoardPath.PackagesRoot = Path.Combine(Application.persistentDataPath, "OpenBoardPackages");
            #else
                OpenBoardPath.PackagesRoot = Path.Combine(Application.streamingAssetsPath, "OpenBoardPackages");
            #endif
            Debug.LogWarning("[OpenBoardUIManager] OpenBoardInitCopier not found, manually setting PackagesRoot");
        }

        packagesRootPath = OpenBoardPath.PackagesRoot;

#if UNITY_EDITOR  
        if (!Directory.Exists(packagesRootPath))
            packagesRootPath = Path.Combine(Application.streamingAssetsPath, "OpenBoardPackages");
#endif

    }

    private void Start()
    {
        CreateSendButton();
        Debug.Log($"[OpenBoardUIManager] Starting with packagesRootPath: {packagesRootPath}");
        
        // Wait for OpenBoardInitCopier to finish initializing
        StartCoroutine(WaitForInitialization());
    }

    private IEnumerator WaitForInitialization()
    {
        Debug.Log("[OpenBoardUIManager] Waiting for OpenBoardInitCopier to complete...");
        
        // Wait for OpenBoardInitCopier to finish initializing
        int maxWaitTime = 100; // Wait up to 10 seconds
        int waitCount = 0;
        
        while (!OpenBoardInitCopier.IsInitialized && waitCount < maxWaitTime)
        {
            yield return new WaitForSeconds(0.1f);
            waitCount++;
        }
        
        if (!OpenBoardInitCopier.IsInitialized)
        {
            Debug.LogError("[OpenBoardUIManager] OpenBoardInitCopier failed to initialize within timeout");
            // Use the fallback path
            #if UNITY_ANDROID && !UNITY_EDITOR
                packagesRootPath = Path.Combine(Application.persistentDataPath, "OpenBoardPackages");
            #else
                packagesRootPath = Path.Combine(Application.streamingAssetsPath, "OpenBoardPackages");
            #endif
        }
        else
        {
            packagesRootPath = OpenBoardPath.PackagesRoot;
            Debug.Log($"[OpenBoardUIManager] OpenBoardInitCopier completed, using path: {packagesRootPath}");
        }
        
        // Continue the existing initialization logic
        if (!Directory.Exists(packagesRootPath))
        {
            Debug.LogError($"[OpenBoardUIManager] Folder not found: {packagesRootPath}");
            
            // Try the fallback path
            string backupPath = Path.Combine(Application.streamingAssetsPath, "OpenBoardPackages");
            if (Directory.Exists(backupPath))
            {
                Debug.LogWarning($"[OpenBoardUIManager] Using backup path: {backupPath}");
                packagesRootPath = backupPath;
            }
            else
            {
                Debug.LogError($"[OpenBoardUIManager] Backup path also not found: {backupPath}");
                yield break;
            }
        }

        Debug.Log($"[OpenBoardUIManager] Building categories from: {packagesRootPath}");
        BuildCategoriesFromFolders();
    }

    // ────────────────────────────── Category list generation
    private void BuildCategoriesFromFolders()
    {
        Debug.Log($"[OpenBoardUIManager] BuildCategoriesFromFolders called for path: {packagesRootPath}");
        
        // Clear previous items
        //foreach (Transform c in categoryContainer) Destroy(c.gameObject);

        if (!Directory.Exists(packagesRootPath))
        {
            Debug.LogError($"[OpenBoardUIManager] PackagesRootPath does not exist: {packagesRootPath}");
            return;
        }

        string[] subDirs = Directory.GetDirectories(packagesRootPath);
        Debug.Log($"[OpenBoardUIManager] Found {subDirs.Length} subdirectories");
        
        if (subDirs.Length == 0)
        {
            Debug.LogWarning("[OpenBoardUIManager] No sub-folders found.");
            return;
        }

        int processedCategories = 0;
        foreach (string dir in subDirs)
        {
            Debug.Log($"[OpenBoardUIManager] Processing directory: {dir}");
            
            string manifestPath = Path.Combine(dir, "manifest.json");
            if (!File.Exists(manifestPath))
            {
                Debug.LogWarning($"[OpenBoardUIManager] No manifest.json found in: {dir}");
                continue;
            }

            try
            {
                var manifest = JsonConvert.DeserializeObject<OpenBoardManifest>(File.ReadAllText(manifestPath));
                string rootObf = Path.Combine(dir, manifest.root);
                
                if (!File.Exists(rootObf))
                {
                    Debug.LogWarning($"[OpenBoardUIManager] Root OBF not found: {rootObf}");
                    continue;
                }

                // Pre-parse root board for name & image
                var rootBoard = JsonConvert.DeserializeObject<OpenBoard>(File.ReadAllText(rootObf));
                Debug.Log($"[OpenBoardUIManager] Successfully loaded board: {rootBoard.name}");

                // Instantiate prefab
                GameObject go = Instantiate(categoryPrefab, categoryContainer);
                CategoryButton cb = go.GetComponent<CategoryButton>();
                go.name = "Cat_" + rootBoard.name;
                cb.Label = rootBoard.name;
                cb.FolderPath = dir;
                cb.RootObfFullPath = rootObf;

                // Optional icon: first button's image
                if (rootBoard.buttons.Count > 0)
                {
                    string imgId = rootBoard.buttons[0].image_id;
                    var img = rootBoard.images.Find(i => i.id == imgId);
                    if (img != null && !string.IsNullOrEmpty(img.path))
                        cb.ImagePath = Path.Combine(dir, img.path);
                }

                cb.RefreshVisual();

                // Store first category as fallback for LookAtCheck
                if (defaultFallbackBtn == null) defaultFallbackBtn = cb.GetComponent<BaseButton>();
                
                processedCategories++;
            }
            catch (System.Exception e)
            {
                Debug.LogError($"[OpenBoardUIManager] Error processing directory {dir}: {e.Message}");
            }
        }

        Debug.Log($"[OpenBoardUIManager] Successfully processed {processedCategories} categories");

        // Link buttons in a circular list
        SetupButtons linker = categoryContainer.GetComponent<SetupButtons>();
        if (linker) linker.SetUpButtons();
        if (categoryContainer.childCount > 0)
        {
            CategoryButton firstCat =
                categoryContainer.GetChild(0).GetComponent<CategoryButton>();
            PreviewCategory(firstCat);
            defaultFallbackBtn = firstCat.GetComponent<BaseButton>();
        }
    }

    // ────────────────────────────── Category → Grid
    /// <summary>Called by <see cref="CategoryButton"/>.</summary>
    // ───────────────────────── Category → Grid
 

    public void CommitPreview(CategoryButton catBtn)
{
   
    boardStack.Clear();
    boardStack.Add(catBtn.RootObfFullPath);
    currentBoardFolderPath = catBtn.FolderPath;
    currentPage = 0;
    ShowBoardPaged(catBtn.RootObfFullPath, setFocus:true); 
    lastSelectedCategory = catBtn.gameObject;
}


public void PreviewCategory(CategoryButton catBtn)
{
    currentBoardFolderPath = catBtn.FolderPath;
    currentPage = 0;
    ShowBoardPaged(catBtn.RootObfFullPath,setFocus:false);    
}

    public void ShowBoardPaged(string obfFullPath, bool setFocus = true)
    {
        // Cache load
        if (!cache.ContainsKey(obfFullPath))
        {
            var board = JsonConvert.DeserializeObject<OpenBoard>(File.ReadAllText(obfFullPath));
            cache[obfFullPath] = board;
        }
        currentGridBoard = cache[obfFullPath];
        
        // Adjust grid cell size before creating buttons
        AdjustGridCellSize();
        
        // Clear previous grid
        foreach (Transform c in gridContainer) Destroy(c.gameObject);
       

        // Flatten button order (row-major)
        List<string> flatOrder = new();
        for (int r = 0; r < currentGridBoard.grid.rows; r++)
            for (int c = 0; c < currentGridBoard.grid.columns; c++)
            {
                string id = (r < currentGridBoard.grid.order.Count &&
                             c < currentGridBoard.grid.order[r].Count)
                           ? currentGridBoard.grid.order[r][c]
                           : null;
                if (!string.IsNullOrEmpty(id) && id != "null") flatOrder.Add(id);
            }

        int slotsPerPage = visibleRows * visibleColumns;
        int totalPages = Mathf.CeilToInt(flatOrder.Count / (float)slotsPerPage);
        currentPage = Mathf.Clamp(currentPage, 0, Mathf.Max(0, totalPages - 1));

        SetupPageButtons(totalPages, obfFullPath);

        int start = currentPage * slotsPerPage;
        int end = Mathf.Min(start + slotsPerPage, flatOrder.Count);
         GameObject firstNewButton = null;
       
        for (int idx = start; idx < end; idx++)
        {
            string btnId = flatOrder[idx];
            OpenBoardButton data = currentGridBoard.buttons.Find(b => b.id == btnId);
            if (data == null)
            {
                Instantiate(new GameObject("MissingBtn"), gridContainer);
                continue;
            }

            GameObject go = Instantiate(optionPrefab, gridContainer);
            go.name = "Opt_" + data.label;
            OptionButton ob = go.GetComponent<OptionButton>();
             if (firstNewButton == null) firstNewButton = go;
            ob.Label = data.label;
            ob.ChildObfPath = (data.load_board != null && !string.IsNullOrEmpty(data.load_board.path))
                              ? Path.Combine(currentBoardFolderPath, data.load_board.path)
                              : null;

            var img = currentGridBoard.images.Find(i => i.id == data.image_id);
            ob.ImagePath = (img != null && !string.IsNullOrEmpty(img.path))
                           ? Path.Combine(currentBoardFolderPath, img.path)
                           : null;

            // Add image path debug information
            if (ob.ImagePath != null)
            {
                Debug.Log($"[Grid] Image path for \"{ob.Label}\": {ob.ImagePath}");
                Debug.Log($"[Grid] Current board folder: {currentBoardFolderPath}");
                Debug.Log($"[Grid] Image ID: {data.image_id}, Image path from data: {img?.path}");
            }
            else
            {
                Debug.Log($"[Grid] No image for \"{ob.Label}\" (image_id: {data.image_id})");
            }

            Debug.Log($"[Grid] Created option \"{ob.Label}\"  ChildObf={ob.ChildObfPath}");

            ob.RefreshVisual();
        if (setFocus && firstNewButton != null)
             SetCurrentAndHighlight(firstNewButton);
        }
        // Fill remaining slots with placeholders to keep GridLayout tidy
        int cellsNow = gridContainer.childCount;
        while (cellsNow < slotsPerPage)
        {
            Instantiate(new GameObject("Empty"), gridContainer);
            cellsNow++;
        }

        // Relink circular navigation
        SetupButtons linker = gridContainer.GetComponent<SetupButtons>();
        if (linker) linker.SetUpButtons();
    }

    private void SetupPageButtons(int totalPages, string obfPath)
    {
        if (prevPageButton)
        {
            prevPageButton.SetActive(currentPage > 0);
            Button b = prevPageButton.GetComponent<Button>();
            b.onClick.RemoveAllListeners();
            b.onClick.AddListener(() =>
            {
                currentPage--;
                ShowBoardPaged(obfPath);
                
            });
        }

        if (nextPageButton)
        {
            nextPageButton.SetActive(currentPage < totalPages - 1);
            Button b = nextPageButton.GetComponent<Button>();
            b.onClick.RemoveAllListeners();
            b.onClick.AddListener(() =>
            {
                currentPage++;
                ShowBoardPaged(obfPath);
               
            });
        }
    }

    // ────────────────────────────── Focus helpers
    // OpenBoardUIManager.cs
    private void FocusFirstGridButton()
{
    foreach (Transform ch in gridContainer)
    {
        if (ch == null) continue;                       // Already destroyed
        var opt = ch.GetComponent<OptionButton>();
        if (opt != null && ch.gameObject.activeInHierarchy)
        {
            SetCurrentAndHighlight(ch.gameObject);
            return;
        }
    }
}
private void SetCurrentAndHighlight(GameObject go)
{
    GameManager.instance.SetCurrentButton(go);
    UnityEngine.EventSystems.EventSystem.current.SetSelectedGameObject(go);
    var bb = go.GetComponent<BaseButton>();
    if (bb) bb.Highlighted();
}


   
    public void EnterChildBoard(string childObfFullPath)
    {
        if (File.Exists(childObfFullPath))
        {
            boardStack.Add(childObfFullPath);
            currentPage = 0;
            ShowBoardPaged(childObfFullPath);
           
            gridContainer.GetComponent<SetupButtons>()?.SetUpButtons();
        }
        else
        {
            Debug.LogWarning($"[OpenBoardUIManager] Child board not found: {childObfFullPath}");
        }
    }
   
    // ────────────────────────────── Back button inside grid
    public void OnBackPressed()
    {
       
        if (_currentStatic != null)
        {
            HideStaticPanel();
           
          
          
            if (settingButton != null)
            {
                GameManager.instance.SetCurrentButton(settingButton);
                EventSystem.current.SetSelectedGameObject(settingButton);
                settingButton.GetComponent<BaseButton>()?.Highlighted();
            }
            return;
        }

        if (boardStack.Count > 1)         // go up one level
        {
            boardStack.RemoveAt(boardStack.Count - 1);
            currentPage = 0;
            ShowBoardPaged(boardStack[^1], setFocus:false);
            backButton.GetComponent<OpenBoardBackButton>()?.Highlighted();// Keep the Back Button highlighted
            return;
        }
        
        //GameManager.instance.SetCurrentButton(null); 
        // Return to category list
        foreach (Transform c in gridContainer) Destroy(c.gameObject);
        if (prevPageButton) prevPageButton.SetActive(false);
        if (nextPageButton) nextPageButton.SetActive(false);

        // Clear the Back Button highlight because currentButton returns to the category on the left
        if (backButton != null)
        {
            backButton.GetComponent<OpenBoardBackButton>()?.DeHighlighted();
        }

        if (lastSelectedCategory)
        {
            GameManager.instance.SetCurrentButton(lastSelectedCategory);
            EventSystem.current.SetSelectedGameObject(lastSelectedCategory);
            lastSelectedCategory.GetComponent<BaseButton>().Highlighted();
        }
    }
    public void NextPage()
{
    if (currentGridBoard == null) return;
    int slots = visibleRows * visibleColumns;
    int maxPage = Mathf.CeilToInt(currentGridBoard.buttons.Count / (float)slots) - 1;
    if (currentPage < maxPage)
    {
        currentPage++;
        ShowBoardPaged(boardStack[^1], setFocus:false);
    }
}

public void PrevPage()
{
        if (currentPage > 0)
        {
            currentPage--;
            ShowBoardPaged(boardStack[^1], setFocus:false);
            
        
    }
}
/// <summary>
/// Shows a prefab–based static panel (e.g. Grid-Setting panel) and hides the
/// dynamic Option-grid. Pass the *root* GameObject of the panel you want.
/// </summary>
public void PreviewStaticPanel(GameObject panelRoot)
{
    if (!panelRoot) return;

    // 1. Hide the dynamic grid
    gridContainer.gameObject.SetActive(false);
    if (prevPageButton) prevPageButton.SetActive(false);
    if (nextPageButton) nextPageButton.SetActive(false);

    // 2. Close the previous static panel
    if (_currentStatic) _currentStatic.SetActive(false);

    // 3. Open the new static panel (preview only; leave currentButton unchanged)
    panelRoot.SetActive(true);
    _currentStatic = panelRoot;
}

// ───────────────────────────────────────────── ENTER
public void EnterStaticPanel(GameObject panelRoot)
{
    if (!panelRoot) return;

    PreviewStaticPanel(panelRoot);

    // Reset navigation links for buttons in the settings panel
    panelRoot.GetComponent<SetupButtons>()?.SetUpButtons();

    // Reset Back Button navigation links to point to buttons in the settings panel
    if (backButton != null)
    {
        var backButtonComponent = backButton.GetComponent<BaseButton>();
        if (backButtonComponent != null)
        {
            // Find the first and last buttons in the settings panel
            var firstButton = GetFirstActiveChild(panelRoot);
            var lastButton = GetLastActiveChild(panelRoot);
            
            if (firstButton != null && lastButton != null)
            {
                // Fix navigation link setup - LastButton should point to last button, NextButton to first button
                backButtonComponent.LastButton = lastButton.gameObject;   // LastButton points to last button
                backButtonComponent.NextButton = firstButton.gameObject;  // NextButton points to first button
                
                // Also update settings panel navigation links to reach the Back Button
                var firstBaseButton = firstButton.GetComponent<BaseButton>();
                var lastBaseButton = lastButton.GetComponent<BaseButton>();
                
                if (firstBaseButton != null)
                {
                    firstBaseButton.LastButton = backButton;
                }
                if (lastBaseButton != null)
                {
                    lastBaseButton.NextButton = backButton;
                }
            }
        }
    }

    Transform first = GetFirstActiveChild(panelRoot);
    if (first)
    {
        GameManager.instance.SetCurrentButton(first.gameObject);
        EventSystem.current.SetSelectedGameObject(first.gameObject);
        first.GetComponent<BaseButton>()?.Highlighted();
    }
}
 public void SetGrid(int rows, int columns)
    {
        // Prevent race conditions from rapid consecutive calls
        if (isGridChanging)
        {
            Debug.LogWarning("[OpenBoardUIManager] Grid change already in progress, ignoring request");
            return;
        }
        
        isGridChanging = true;
        
        try
        {
            // 1. Update the paging parameters
            visibleRows = Mathf.Max(1, rows);
            visibleColumns = Mathf.Max(1, columns);
            
            Debug.Log($"[OpenBoardUIManager] Changing grid to {visibleRows}x{visibleColumns}");
            
            // 2. Adjust grid cell size to fill the container properly
            AdjustGridCellSize();
            
            // 3. If there's a current board, refresh it with new grid settings
            if (boardStack.Count > 0)
            {
                // Use delayed refresh to ensure UI updates complete
                StartCoroutine(DelayedRefreshBoard());
            }
        }
        finally
        {
            // Always reset the flag in finally block to prevent deadlock
            StartCoroutine(ResetGridChangingFlag());
        }
    }
    
    private System.Collections.IEnumerator DelayedRefreshBoard()
    {
        yield return new WaitForEndOfFrame();
        ShowBoardPaged(boardStack[boardStack.Count - 1], setFocus: false);
    }
    
    private System.Collections.IEnumerator ResetGridChangingFlag()
    {
        yield return new WaitForSeconds(0.1f);
        isGridChanging = false;
    }
    
    // Add a flag to prevent duplicate calls
    private bool isGridChanging = false;

    /// <summary>
    /// Adjusts the grid cell size based on the current visibleRows and visibleColumns
    /// to ensure buttons fill the container properly
    /// </summary>
    private void AdjustGridCellSize()
    {
        if (gridContainer == null) return;
        
        GridLayoutGroup gridLayout = gridContainer.GetComponent<GridLayoutGroup>();
        if (gridLayout == null) return;
        
        int totalSlots = visibleRows * visibleColumns;
        Vector2 cellSize;
        
        // Calculate cell size based on total slots (similar to AACLoader logic)
        switch (totalSlots)
        {
            case 2:
                cellSize = new Vector2(3.3f, 3f);
                break;
            case 4:
                cellSize = new Vector2(3.3f, 1.8f);
                break;
            case 6:
                cellSize = new Vector2(2.2f, 1.8f);
                break;
            case 9:
            default:
                cellSize = new Vector2(2.2f, 1.1f);
                break;
        }
        
        gridLayout.cellSize = cellSize;
        
        // Also adjust the grid layout constraints
        gridLayout.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
        gridLayout.constraintCount = visibleColumns;
    }

public void HideStaticPanel()
{
    if (!_currentStatic) return;

    _currentStatic.SetActive(false);
    _currentStatic = null;

    // Restore the grid UI
    gridContainer.gameObject.SetActive(true);
    if (prevPageButton) prevPageButton.SetActive(currentPage > 0);
    if (nextPageButton) nextPageButton.SetActive(true);
    
    // Reset Back Button navigation links to point to grid buttons
    if (backButton != null)
    {
        var backButtonComponent = backButton.GetComponent<BaseButton>();
        if (backButtonComponent != null)
        {
            // Find the first and last grid buttons
            var firstGridButton = GetFirstActiveGridButton();
            var lastGridButton = GetLastActiveGridButton();
            
            if (firstGridButton != null && lastGridButton != null)
            {
                // Fix navigation link setup - LastButton should point to last button, NextButton to first button
                backButtonComponent.LastButton = lastGridButton;   // LastButton points to last button
                backButtonComponent.NextButton = firstGridButton;  // NextButton points to first button
                
                // Also update grid button navigation links to reach the Back Button
                var firstBaseButton = firstGridButton.GetComponent<BaseButton>();
                var lastBaseButton = lastGridButton.GetComponent<BaseButton>();
                
                if (firstBaseButton != null)
                {
                    firstBaseButton.LastButton = backButton;
                }
                if (lastBaseButton != null)
                {
                    lastBaseButton.NextButton = backButton;
                }
            }
        }
    }
}
private Transform GetFirstActiveChild(GameObject root)
{
    foreach (Transform ch in root.transform)
    {
        if (ch.gameObject.activeSelf)
        {
            if (ch.GetComponent<BaseButton>()) return ch;
            Transform sub = GetFirstActiveChild(ch.gameObject);
            if (sub) return sub;
        }
    }
    return null;
}

private Transform GetLastActiveChild(GameObject root)
{
    Transform lastActiveChild = null;
    foreach (Transform ch in root.transform)
    {
        if (ch.gameObject.activeSelf)
        {
            if (ch.GetComponent<BaseButton>())
            {
                lastActiveChild = ch;
            }
            Transform sub = GetLastActiveChild(ch.gameObject);
            if (sub)
            {
                lastActiveChild = sub;
            }
        }
    }
    return lastActiveChild;
}

private GameObject GetFirstActiveGridButton()
{
    foreach (Transform ch in gridContainer)
    {
        if (ch == null) continue;
        var opt = ch.GetComponent<OptionButton>();
        if (opt != null && ch.gameObject.activeInHierarchy)
        {
            return ch.gameObject;
        }
    }
    return null;
}

private GameObject GetLastActiveGridButton()
{
    GameObject lastButton = null;
    foreach (Transform ch in gridContainer)
    {
        if (ch == null) continue;
        var opt = ch.GetComponent<OptionButton>();
        if (opt != null && ch.gameObject.activeInHierarchy)
        {
            lastButton = ch.gameObject;
        }
    }
    return lastButton;
}

}
