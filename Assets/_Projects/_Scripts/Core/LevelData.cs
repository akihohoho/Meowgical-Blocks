using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "LevelData", menuName = "Scriptable Objects/LevelData")]
public class LevelData : ScriptableObject
{
    [SerializeField] private int levelNumber;
    [SerializeField] private float timeLimit;
    [SerializeField] private LevelDifficulty difficulty;
    [SerializeField] private BoardDataSO  boardData;
    [SerializeField] private List<BlockPlacement> blockList;
    [SerializeField] private List<DoorPlacement> doorList;
    
    public List<BlockPlacement> BlockList => blockList;
    public List<DoorPlacement> DoorList => doorList;   
    public int LevelNumber => levelNumber;
    public float TimeLimit => timeLimit;
    public LevelDifficulty Difficulty => difficulty;
    public BoardDataSO BoardData => boardData;

    // Dựng level lúc chạy game (đọc từ file JSON của Level Tool), không cần tạo file asset
    public void Init(int number, float time, LevelDifficulty diff, BoardDataSO board,
        List<BlockPlacement> blocks, List<DoorPlacement> doors)
    {
        levelNumber = number;
        timeLimit = time;
        difficulty = diff;
        boardData = board;
        blockList = blocks;
        doorList = doors;
    }
}