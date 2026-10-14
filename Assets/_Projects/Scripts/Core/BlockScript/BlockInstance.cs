using System.Collections.Generic;
using UnityEngine;

public class BlockInstance : MonoBehaviour
{
    private int id;
    private Vector2Int pos;
    [SerializeField] private BlockDataSO dataType;
    [SerializeField] private GameObject cellPrefab;
    [SerializeField] private bool isActive;

    public int ID => id;
    public Vector2Int Pos => pos;
    public ColorType ColorType => dataType.colorType;  
    
    public void Initialize(int id, BlockDataSO blockData, Vector2Int startPos, float cellSize, Vector2 cellDistance)
    {
        this.id = id;
        this.dataType = blockData;
        this.pos = startPos;
        isActive = true;

        foreach (Vector2Int offset in dataType.Child)
        {
            GameObject cell = Instantiate(cellPrefab, transform);
            cell.transform.localPosition = new Vector3(
                offset.x * cellSize * cellDistance.x,
                offset.y * cellSize * cellDistance.y, 0);

            GridVisual.FitToCell(cell, cellSize);
            ColorPalette.ApplyColor(cell, dataType.colorType);
        }
    }

    public List<Vector2Int> GetOccupiedCells() => GetOccupiedCells(pos);

    public List<Vector2Int> GetOccupiedCells(Vector2Int startPos)
    {
        List<Vector2Int> result = new List<Vector2Int>();
        foreach (Vector2Int offset in dataType.Child)
        {
            result.Add(startPos + offset);
        }
        return result;
    }

    public void Deactivate()
    {
        isActive = false;
        gameObject.SetActive(false);
    }

    public void SetGridPos(Vector2Int newPos)
    {
        pos = newPos;
    }

    public void MoveBlock(Vector2 worldPos)
    {
        transform.position = worldPos;
    }
}