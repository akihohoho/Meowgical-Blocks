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
    [SerializeField] private DoorManager doorManager;
    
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
    
    public void LoadLevelByIndex(int index)
    {
        if (index < 0 || index >= levels.Count)
        {
            Debug.Log("Hết level");
            return;
        }
        currentIndex = index;
        LoadLevel(levels[index]);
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
