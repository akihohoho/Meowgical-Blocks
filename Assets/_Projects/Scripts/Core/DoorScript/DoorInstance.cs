using System.Collections.Generic;
using UnityEngine;

public class DoorInstance : MonoBehaviour
{
    private int id;
    private Vector2Int pos;
    private Direction direction;
    [SerializeField] private DoorDataSO doorData;
    [SerializeField] private GameObject doorPref;
    [SerializeField] private GameObject catPref;
    private List<Vector2Int> cell = new List<Vector2Int>();  

    public int ID => id;
    public Vector2Int Pos => pos;
    public List<Vector2Int> Cell => cell;

    public DoorDataSO DoorData => doorData;
    public ColorType ColorType => doorData.Color;
    public Direction Direction => direction;
    
    public void Initialize(int id, DoorDataSO doorDataSo, Vector2Int pos, Direction direction, float cellSize, Vector2 cellDistance)
    {
        this.id = id;
        this.doorData = doorDataSo;
        this.pos = pos;
        this.direction = direction;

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

        float width = doorData.Size.x * cellSize;
        float height = doorData.Size.y * cellSize;

        if (direction == Direction.Down || direction == Direction.Up)
        {
            height *= 0.5f;
        }
        else width *= 0.5f;

        float x = (doorData.Size.x - 1) * 0.5f * cellSize * cellDistance.x;
        float y = (doorData.Size.y - 1) * 0.5f * cellSize * cellDistance.y;

        float shift = cellSize * 0.25f;
        if (direction == Direction.Right) x -= shift;
        if (direction == Direction.Left) x += shift;
        if (direction == Direction.Up) y -= shift;
        if (direction == Direction.Down) y += shift;

        door.transform.localPosition = new Vector3(x, y, 0);
        GridVisual.FitToSize(door, new Vector2(width, height));
        ColorPalette.ApplyColor(door, doorData.Color);
    }
}