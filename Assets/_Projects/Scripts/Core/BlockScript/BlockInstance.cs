using System.Collections.Generic;
using UnityEngine;

public class BlockInstance : MonoBehaviour // Dùng để cập nhật vị trí liên tục để add và remove trong occupied cells
{
    private int id;
    private Vector2Int pos;
    [SerializeField] private BlockDataSO dataType;
    [SerializeField] private GameObject cellPrefab;
    [SerializeField] private bool isActive;

    public int ID => id;
    public Vector2Int Pos => pos;
    
    public void Initialize(int id, BlockDataSO blockData, Vector2Int startPos) // Dùng để setup thông tin ban đầu
    {
        this.id = id;
        this.dataType = blockData;
        this.pos = startPos;
        isActive = true;

        // [FIX nhỏ] Lấy size/distance 1 lần ngoài vòng lặp + sửa dấu ";" bị rớt dòng
        float size = GridManager.instance.cellSize;
        Vector2 distance = GridManager.instance.cellDistance;

        foreach (Vector2Int offset in dataType.Child)
        {
            GameObject cell =  Instantiate(cellPrefab, transform);
            cell.transform.localPosition = new Vector3(
                offset.x * size * distance.x,
                offset.y * size * distance.y, 0);

            GridVisual.FitToCell(cell, size);
            ColorPalette.ApplyColor(cell, dataType.colorType); // [FIX #6] Tô màu cell theo ColorType của block
        }
    }
    
    public List<Vector2Int> GetOccupiedCells() => GetOccupiedCells(pos);

    public List<Vector2Int> GetOccupiedCells(Vector2Int startPos)
    {
        List<Vector2Int> result =  new List<Vector2Int>();

        foreach (Vector2Int cell in dataType.Child)
        {
            result.Add(startPos + cell);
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