using System;
using System.Collections.Generic;
using UnityEngine;

public class LevelManager : MonoBehaviour
{
    //Test
    [SerializeField] private LevelData levelTest;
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

    private void Start()
    {
        if (levelTest != null)
        {
            LoadLevel(levelTest);
        }
        else
        {
            Debug.Log("LevelManager: chưa gán levelTest trong Inspector");
        }
    }

    public void LoadLevel(LevelData levelData)
    {
        doorManager.Clear();
        ClearPreLevel();
        GridManager.instance.Initialize(levelData.BoardData); // SetUp board các cell valid
        boardSpawn.SpawnBoard(levelData, boardContainer);
        blockSpawn.SpawnBlock(levelData, blockContainer);
        doorSpawn.SpawnDoor(levelData, doorContainer);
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
