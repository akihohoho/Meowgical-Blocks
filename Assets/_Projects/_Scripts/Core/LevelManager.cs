using System;
using System.Collections.Generic;
using UnityEngine;

public class LevelManager : MonoBehaviour
{
    //Test
    [SerializeField] private GameManager _gameManager;
    [SerializeField] private List<LevelData> levels;   // Level dạng asset cũ, chỉ dùng khi không có file JSON nào

    [Header("Level JSON (xuất từ Level Tool)")]
    [SerializeField] private bool useJsonLevels = true;
    [SerializeField] private List<TextAsset> levelFiles;            // Kéo file .json vào đây, hoặc để trống để tự lấy trong Resources
    [SerializeField] private string resourcesFolder = "Levels";    // Assets/.../Resources/Levels/*.json
    private bool levelsReady;
    private int startIndex = 0;
    private int currentIndex = 0;
    private const string SavedLevelKey = "SavedLevelIndex"; 
    public int CurrentLevelNumber => currentIndex + 1;
    // Số level sẽ chơi khi bấm Play (hiện trên nút ở Main menu)
    public int SavedLevelNumber
    {
        get
        {
            int saved = PlayerPrefs.GetInt(SavedLevelKey, 0);
            if (Levels.Count == 0 || saved < 0 || saved >= Levels.Count) saved = 0;
            return saved + 1;
        }
    }
    [SerializeField] private DoorManager doorManager;
    [SerializeField] private bool startFromFirstLevel = true; 
    
    //Tạo Gameobject trống để gom vào và xóa
    [Header("Object Container")]
    [SerializeField] private Transform boardContainer;
    [SerializeField] private Transform blockContainer;
    [SerializeField] private Transform doorContainer;
    //
    [Header("Object Spawner")]
    [SerializeField] private BoardSpawn boardSpawn;
    [SerializeField] private BlockSpawn blockSpawn;
    [SerializeField] private DoorSpawn doorSpawn;
    [SerializeField] private BoardCameraFitter cameraFitter; // Camera tự zoom/canh giữa theo cỡ board
    
    // Awake chỉ chạy 1 lần khi mở game, nếu startFromLV1 là true thì xóa playerplrefs cũ đi
    private void Awake()
    {
        if (startFromFirstLevel) PlayerPrefs.DeleteKey(SavedLevelKey);
    }

    // Đọc level + bắt đầu tính sẵn khung board ngay khi mở game (lúc còn ở menu), không đợi tới lúc bấm Play
    private void Start()
    {
        if (!levelsReady) BuildLevels();
    }

    public void LoadLevelByIndex(int index)
    {
        if (index < 0 || index >= Levels.Count)
        {
            Debug.Log("Hết level");
            return;
        }
        currentIndex = index;
        // Lưu lại level đang chơi, tắt game mở lại vẫn còn
        PlayerPrefs.SetInt(SavedLevelKey, index);
        PlayerPrefs.Save();
        LoadLevel(Levels[index]);
    }

    // Nút Play gọi hàm này để chơi tiếp đúng level đã lưu. Chưa lưu lần nào thì là level đầu
    public void LoadSavedLevel()
    {
        int savedIndex = PlayerPrefs.GetInt(SavedLevelKey, 0);
        if (savedIndex < 0 || savedIndex >= Levels.Count) savedIndex = 0; // Phòng khi danh sách level bị bớt đi
        LoadLevelByIndex(savedIndex);
    }
    // Danh sách level đang chơi. Lần đầu gọi thì đọc hết file JSON, sắp theo levelNumber
    private List<LevelData> Levels
    {
        get
        {
            if (!levelsReady) BuildLevels();
            return levels;
        }
    }

    private void BuildLevels()
    {
        levelsReady = true;
        if (!useJsonLevels) return;

        var files = new List<TextAsset>();
        if (levelFiles != null) foreach (TextAsset f in levelFiles) if (f != null) files.Add(f);
        if (files.Count == 0) files.AddRange(Resources.LoadAll<TextAsset>(resourcesFolder));
        if (files.Count == 0)
        {
            Debug.LogWarning($"[LevelManager] Không có file level JSON nào (levelFiles trống, Resources/{resourcesFolder} trống) - dùng danh sách LevelData cũ");
            return;
        }

        var loaded = new List<LevelData>();
        foreach (TextAsset f in files)
        {
            LevelData level = LevelJson.Load(f);
            if (level != null) loaded.Add(level);
        }
        loaded.Sort((a, b) => a.LevelNumber.CompareTo(b.LevelNumber));
        if (loaded.Count == 0) return;

        levels = loaded;

        // Tính sẵn khung board của mọi level trên luồng phụ, lúc người chơi còn ở menu => bấm vào level không bị khựng
        var shapes = new List<HashSet<Vector2Int>>();
        foreach (LevelData lv in loaded) shapes.Add(ValidCells(lv.BoardData));
        BoardFrameBuilder.Prewarm(shapes);
        Debug.Log($"[LevelManager] Đã nạp {loaded.Count} level từ JSON: " + string.Join(", ", loaded.ConvertAll(l => l.name + " (#" + l.LevelNumber + ")")));
    }

    // Các ô chơi được của 1 bàn (giống GridManager.Initialize)
    private static HashSet<Vector2Int> ValidCells(BoardDataSO board)
    {
        var cells = new HashSet<Vector2Int>();
        for (int x = 0; x < board.BoardSize.x; x++)
            for (int y = 0; y < board.BoardSize.y; y++)
            {
                var c = new Vector2Int(x, y);
                if (board.UnValidCells == null || !board.UnValidCells.Contains(c)) cells.Add(c);
            }
        return cells;
    }

    public void LoadLevel(LevelData levelData)
    {
        doorManager.Clear();
        ClearPreLevel();
        GridManager.instance.Initialize(levelData.BoardData); // SetUp board các cell valid
        boardSpawn.SpawnBoard(levelData, boardContainer);
        blockSpawn.SpawnBlock(levelData, blockContainer);
        doorSpawn.SpawnDoor(levelData, doorContainer);
        if (cameraFitter != null) cameraFitter.Fit();

        _gameManager.StartLevel(levelData);
    }
    
    public void NextLevel()
    {
        LoadLevelByIndex(currentIndex + 1);
    }
    
    public void RestartLevel()
    {
        LoadLevelByIndex(currentIndex);
    }

    private void ClearPreLevel()
    {
        foreach (Transform child in blockContainer)
        {
            child.gameObject.SetActive(false);
            Destroy(child.gameObject);
        }

        foreach (Transform child in doorContainer)
        {
            child.gameObject.SetActive(false);
            Destroy(child.gameObject);
        }

        foreach (Transform child in boardContainer)
        {
            child.gameObject.SetActive(false);
            Destroy(child.gameObject);
        }
    }
    
}
