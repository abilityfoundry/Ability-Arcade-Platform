using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using Newtonsoft.Json;                       // Requires Newtonsoft.Json

public class OpenBoardUIManager : MonoBehaviour
{
    // ────────────────────────────── Singleton
    public static OpenBoardUIManager instance;

    // ────────────────────────────── Inspector – Category (left)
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

    // ────────────────────────────── Private fields
    private string packagesRootPath;                     // …/StreamingAssets/OpenBoardPackages
    private string currentBoardFolderPath;               // folder that owns the grid board
    private readonly Dictionary<string, OpenBoard> cache = new();

    public readonly List<string> boardStack = new();    // full .obf paths – depth navigation
    private OpenBoard currentGridBoard;
    public int currentPage = 0;                  // page index (0-based)
    private GameObject lastSelectedCategory;             // for return from grid

    // ────────────────────────────── Unity life-cycle
    private void Awake()
    {
        if (instance == null) instance = this;
    }

    private void Start()
    {
        packagesRootPath = Path.Combine(Application.streamingAssetsPath, "OpenBoardPackages");
        if (!Directory.Exists(packagesRootPath))
        {
            Debug.LogError($"[OpenBoardUIManager] Folder not found: {packagesRootPath}");
            return;
        }

        BuildCategoriesFromFolders();
    }

    // ────────────────────────────── Category list generation
    private void BuildCategoriesFromFolders()
    {
        // Clear previous items
        //foreach (Transform c in categoryContainer) Destroy(c.gameObject);

        string[] subDirs = Directory.GetDirectories(packagesRootPath);
        if (subDirs.Length == 0)
        {
            Debug.LogWarning("[OpenBoardUIManager] No sub-folders found.");
            return;
        }

        foreach (string dir in subDirs)
        {
            string manifestPath = Path.Combine(dir, "manifest.json");
            if (!File.Exists(manifestPath)) continue;

            var manifest = JsonConvert.DeserializeObject<OpenBoardManifest>(File.ReadAllText(manifestPath));
            string rootObf = Path.Combine(dir, manifest.root);
            if (!File.Exists(rootObf)) continue;

            // Pre-parse root board for name & image
            var rootBoard = JsonConvert.DeserializeObject<OpenBoard>(File.ReadAllText(rootObf));

            // Instantiate prefab
            GameObject go = Instantiate(categoryPrefab, categoryContainer);
            CategoryButton cb = go.GetComponent<CategoryButton>();
            go.name = "Cat_" + rootBoard.name;
            cb.Label = rootBoard.name;
            cb.FolderPath = dir;
            cb.RootObfFullPath = rootObf;

            // Optional icon: first button’s image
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
        }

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
        if (ch == null) continue;                       // 已经真正被销毁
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
        if (boardStack.Count > 1)         // go up one level
        {
            boardStack.RemoveAt(boardStack.Count - 1);
            currentPage = 0;
            ShowBoardPaged(boardStack[^1], setFocus:false);
            return;
        }
        
        //GameManager.instance.SetCurrentButton(null); 
        // Return to category list
        foreach (Transform c in gridContainer) Destroy(c.gameObject);
        if (prevPageButton) prevPageButton.SetActive(false);
        if (nextPageButton) nextPageButton.SetActive(false);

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

    // 1. 隐藏动态网格
    gridContainer.gameObject.SetActive(false);
    if (prevPageButton) prevPageButton.SetActive(false);
    if (nextPageButton) nextPageButton.SetActive(false);

    // 2. 关闭之前的静态面板
    if (_currentStatic) _currentStatic.SetActive(false);

    // 3. 打开新的静态面板（**仅作为预览，不动 currentButton**）
    panelRoot.SetActive(true);
    _currentStatic = panelRoot;
}

// ───────────────────────────────────────────── ENTER
public void EnterStaticPanel(GameObject panelRoot)
{
    if (!panelRoot) return;

  
    PreviewStaticPanel(panelRoot);

   
    panelRoot.GetComponent<SetupButtons>()?.SetUpButtons();

    Transform first = GetFirstActiveChild(panelRoot);
    if (first)
    {
        GameManager.instance.SetCurrentButton(first.gameObject);
        EventSystem.current.SetSelectedGameObject(first.gameObject);
        first.GetComponent<BaseButton>()?.Highlighted();
    }
}


public void HideStaticPanel()
{
    if (!_currentStatic) return;

    _currentStatic.SetActive(false);
    _currentStatic = null;

    
    gridContainer.gameObject.SetActive(true);
    if (prevPageButton) prevPageButton.SetActive(currentPage > 0);
    if (nextPageButton) nextPageButton.SetActive(true);   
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

}
