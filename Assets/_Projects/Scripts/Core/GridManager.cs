using System.Collections.Generic;
using UnityEngine;

public class GridManager : MonoBehaviour
{
    public static GridManager instance;
    private HashSet<Vector2Int> validCells;
    private Dictionary<Vector2Int, int> occupiedCells;
    private BoardDataSO boardData;
    public float cellSize => boardData.CellSize;
    public Vector2 cellDistance => boardData.CellDistance;
    
    public HashSet<Vector2Int> ValidCells => validCells;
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
            if (occupiedCells.ContainsKey(vec))
            {
                Debug.Log(vec + " is already occupied");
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
            occupiedCells.Remove(vec);
        }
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
}
