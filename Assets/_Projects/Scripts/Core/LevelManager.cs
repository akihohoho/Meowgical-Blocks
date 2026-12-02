using System;
using System.Collections.Generic;
using UnityEngine;

public class LevelManager : MonoBehaviour
{
    //Test
    [SerializeField] private GameManager _gameManager;
    [SerializeField] private List<LevelData> levels; 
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
            if (levels == null || saved < 0 || saved >= levels.Count) saved = 0;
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
    
    // Awake chỉ chạy 1 lần khi mở game, nếu startFromLV1 là true thì xóa playerplrefs cũ đi
    private void Awake()
    {
        if (startFromFirstLevel) PlayerPrefs.DeleteKey(SavedLevelKey);
    }

    public void LoadLevelByIndex(int index)
    {
        if (index < 0 || index >= levels.Count)
        {
            Debug.Log("Hết level");
            return;
        }
        currentIndex = index;
        // Lưu lại level đang chơi, tắt game mở lại vẫn còn
        PlayerPrefs.SetInt(SavedLevelKey, index);
        PlayerPrefs.Save();
        LoadLevel(levels[index]);
    }

    // Nút Play gọi hàm này để chơi tiếp đúng level đã lưu. Chưa lưu lần nào thì là level đầu
    public void LoadSavedLevel()
    {
        int savedIndex = PlayerPrefs.GetInt(SavedLevelKey, 0);
        if (savedIndex < 0 || savedIndex >= levels.Count) savedIndex = 0; // Phòng khi danh sách level bị bớt đi
        LoadLevelByIndex(savedIndex);
    }
    public void LoadLevel(LevelData levelData)
    {
        doorManager.Clear();
        ClearPreLevel();
        GridManager.instance.Initialize(levelData.BoardData); // SetUp board các cell valid
        boardSpawn.SpawnBoard(levelData, boardContainer);
        blockSpawn.SpawnBlock(levelData, blockContainer);
        doorSpawn.SpawnDoor(levelData, doorContainer);
        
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
            Destroy(child.gameObject);
        }

        foreach (Transform child in doorContainer)
        {
            Destroy(child.gameObject);
        }

        foreach (Transform child in boardContainer)
        {
            Destroy(child.gameObject);
        }
    }
    
}
