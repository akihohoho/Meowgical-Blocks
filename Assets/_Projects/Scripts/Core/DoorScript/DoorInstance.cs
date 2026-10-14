using System.Collections.Generic;
using UnityEngine;

public class DoorInstance : MonoBehaviour
{
    private int id;
    private Vector2Int pos;                                 
    [SerializeField] private DoorDataSO doorData;
    [SerializeField] private GameObject doorPref;
    private List<Vector2Int> cell = new List<Vector2Int>();  

    public int ID => id;
    public Vector2Int Pos => pos;
    public List<Vector2Int> Cell => cell;
    public DoorDataSO DoorData => doorData;
    public ColorType ColorType => doorData.Color;         

    public void Initialize(int id, DoorDataSO doorDataSo, Vector2Int pos, float cellSize, Vector2 cellDistance)
    {
        this.id = id;
        this.doorData = doorDataSo;
        this.pos = pos;

        GetDoorCells();
        BuildVisual(cellSize, cellDistance);
    }

    // Ghi nhớ các ô lưới thật mà cửa chiếm
    public void GetDoorCells()
    {
        cell.Clear();  
        for (int i = 0; i < doorData.Size.x; i++)
        {
            for (int j = 0; j < doorData.Size.y; j++)
            {
                cell.Add(pos + new Vector2Int(i, j));
            }
        }
    }

    // Tạo đúng 1 hình, đặt giữa các ô của cửa và phóng to cho vừa kích thước cửa
    private void BuildVisual(float cellSize, Vector2 cellDistance)
    {
        GameObject door = Instantiate(doorPref, transform);
        door.transform.localPosition = new Vector3(
            (doorData.Size.x - 1) * 0.5f * cellSize * cellDistance.x,
            (doorData.Size.y - 1) * 0.5f * cellSize * cellDistance.y,
            0);

        Vector2 doorWorldSize = new Vector2(doorData.Size.x * cellSize, doorData.Size.y * cellSize);
        GridVisual.FitToSize(door, doorWorldSize);

        ColorPalette.ApplyColor(door, doorData.Color);
    }
}