using System;
using System.Collections.Generic;
using UnityEngine;

public class LevelManager : MonoBehaviour
{
    
    //Test
    [SerializeField] private LevelData levelTest;
    
    //Tạo Gameobject trống để gom vào và xóa
    [Header("Object Container")]
    [SerializeField] private Transform boardContainer;
    [SerializeField] private Transform blockContainer;
    [SerializeField] private Transform doorContainer;
    //
    [Header("Object Spawner")]
    [SerializeField] private BoardSpawn boardSpawn;
    [SerializeField] private BlockSpawn  blockSpawn;
    [SerializeField] private DoorSpawn doorSpawn;

    // [FIX #2] Tự load level test khi vào game
    // Gọi ở Start (không phải Awake) để chắc chắn GridManager.instance đã được gán trong Awake của nó
    private void Start()
    {
        if (levelTest != null)
        {
            LoadLevel(levelTest);
        }
        else
        {
            Debug.LogWarning("LevelManager: chưa gán levelTest trong Inspector");
        }
    }

    public void LoadLevel(LevelData levelData)
    {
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
