using System;
using System.Collections.Generic;
using UnityEngine;

public class GridManager : MonoBehaviour
{
    public static GridManager instance;
    private HashSet<Vector2Int> validCells;
    private Dictionary<Vector2Int, int> occupiedCells;
    private BoardDataSO boardData;
    private List<DoorInstance> doors;
    public float cellSize => boardData.CellSize;
    public Vector2 cellDistance => boardData.CellDistance;

    public HashSet<Vector2Int> ValidCells => validCells;
    public List<DoorInstance> Doors => doors; 
    private void Awake()
    {
        if (instance != null && instance != this)
        {
            Destroy(gameObject);
            return;
        }
        else
        {
            instance = this;
        }
    }

    public void Initialize(BoardDataSO boardData)
    {
        this.boardData = boardData;
        validCells = new HashSet<Vector2Int>();
        occupiedCells = new Dictionary<Vector2Int, int>();
        doors = new List<DoorInstance>(); // [FIX #5] Reset door mỗi lần load level

        for (int x = 0; x < boardData.BoardSize.x; x++)
        {
            for (int y = 0; y < boardData.BoardSize.y; y++)
            {
                Vector2Int cell = new Vector2Int(x, y);
                if (!boardData.UnValidCells.Contains(cell))
                {
                    validCells.Add(cell);
                }
            }
        }
    }

    public bool IsInsideTheBoard(Vector2Int pos)
    {
        return validCells.Contains(pos);
    }

    public bool IsOccupied(Vector2Int pos)
    {
        return occupiedCells.ContainsKey(pos);
    }
    public void RegisterOccupiedCell(int blockID, List<Vector2Int> occupiedCell)
    {
        foreach (Vector2Int vec in occupiedCell)
        {
            // Kiểm tra cell có nằm trong board không (ngoài board hoặc thuộc UnValidCells)
            if (!IsInsideTheBoard(vec))
            {
                Debug.LogWarning($"Block {blockID}: cell {vec} is outside the board / invalid cell");
                continue;
            }

            if (occupiedCells.TryGetValue(vec, out int owner))
            {
                // Log rõ cell đang bị block nào chiếm, dùng LogWarning để dễ thấy trong Console
                Debug.LogWarning($"Block {blockID}: cell {vec} is already occupied by block {owner}");
            }
            else
            {
                occupiedCells.Add(vec, blockID);
            }
        }
    }

    public void UnregisterOccupiedCell(int blockID, List<Vector2Int> occupiedCell)
    {
        foreach (Vector2Int vec in occupiedCell)
        {
            if (occupiedCells.TryGetValue(vec, out int owner) && owner == blockID)
            {
                occupiedCells.Remove(vec);
            }
        }
    }

    // [FIX #5] Quản lý danh sách door để sau này check block thoát qua cửa
    public void RegisterDoor(DoorInstance door)
    {
        doors.Add(door);
    }

    public Vector2 GridToWorld(Vector2Int pos)
    {
        float cellsize = boardData.CellSize;
        Vector2 worldPos = Vector2.zero;
        Vector2 offsetPos = Vector2.zero;

        //Tìm tọa độ tâm của board
        offsetPos.x = (boardData.BoardSize.x - 1) * 0.5f;
        offsetPos.y = (boardData.BoardSize.y - 1) * 0.5f;
        
        //Tìm tọa độ tâm của pos cần thiết
        worldPos.x = (pos.x - offsetPos.x) * cellsize * cellDistance.x;
        worldPos.y = (pos.y - offsetPos.y) * cellsize * cellDistance.y;
        
        return worldPos;
    }

    public Vector2Int WorldToGrid(Vector2 pos)
    {
        Vector2Int gridPos = Vector2Int.zero;
        Vector2 offsetPos = Vector2.zero;
        
        //Tìm tọa độ tâm của board
        offsetPos.x = (boardData.BoardSize.x - 1) * 0.5f;
        offsetPos.y = (boardData.BoardSize.y - 1) * 0.5f;

        gridPos.x = (int)Math.Round((pos.x / (cellSize * cellDistance.x)) + offsetPos.x);
        gridPos.y = (int)Math.Round((pos.y / (cellSize * cellDistance.y)) + offsetPos.y);

        return gridPos;
    }
}
