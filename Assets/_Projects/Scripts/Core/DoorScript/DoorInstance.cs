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

        Sprite skin = BlockSkin.Door(doorData.Color);
        SpriteRenderer sr = door.GetComponent<SpriteRenderer>();
        if (skin != null && sr != null)
        {
            ApplySkin(door, sr, skin, new Vector2(width, height));
            return;
        }

        GridVisual.FitToSize(door, new Vector2(width, height));
        ColorPalette.ApplyColor(door, doorData.Color);
    }

    // Cửa theo Figma: thanh bo góc (9-slice, kéo dài không méo), 2 tai mèo hướng ra ngoài, 2 mắt ở giữa.
    // Kích thước thanh giữ nguyên như cũ (width x height), tai chỉ là hình trang trí.
    private void ApplySkin(GameObject door, SpriteRenderer sr, Sprite skin, Vector2 size)
    {
        float thickness = Mathf.Min(size.x, size.y);
        float k = thickness / skin.bounds.size.x; // phóng đều để góc bo tỉ lệ với độ dày cửa

        sr.sprite = skin;
        sr.color = Color.white;
        sr.drawMode = SpriteDrawMode.Sliced;
        door.transform.localScale = new Vector3(k, k, 1f);
        sr.size = new Vector2(size.x / k, size.y / k);

        bool horizontal = size.x >= size.y;
        Vector3 along = horizontal ? Vector3.right : Vector3.up;   // trục dài của cửa
        float length = horizontal ? size.x : size.y;
        Vector3 center = door.transform.localPosition;

        // Hướng ra ngoài bàn chơi
        Vector3 outward = Vector3.zero;
        float angle = 0f;
        switch (direction)
        {
            case Direction.Up: outward = Vector3.up; angle = 0f; break;
            case Direction.Down: outward = Vector3.down; angle = 180f; break;
            case Direction.Left: outward = Vector3.left; angle = 90f; break;
            case Direction.Right: outward = Vector3.right; angle = -90f; break;
        }

        Sprite ear = BlockSkin.Ear(doorData.Color);
        if (ear != null && outward != Vector3.zero)
        {
            float earW = thickness * 0.9f, earH = thickness * 0.55f;
            float offset = Mathf.Clamp(length * 0.25f, earW * 0.6f, length * 0.5f - earW * 0.5f);
            Vector3 basePos = center + outward * (thickness * 0.5f + earH * 0.5f - thickness * 0.12f);
            BlockSkin.AddChild(transform, "EarA", ear, basePos + along * offset, new Vector2(earW, earH), angle, sr, -1);
            BlockSkin.AddChild(transform, "EarB", ear, basePos - along * offset, new Vector2(earW, earH), angle, sr, -1);
        }

        Sprite dot = BlockSkin.Dot;
        if (dot != null)
        {
            float d = thickness * 0.16f, gap = thickness * 0.15f;
            BlockSkin.AddChild(transform, "EyeA", dot, center + along * gap, new Vector2(d, d), 0f, sr, 1);
            BlockSkin.AddChild(transform, "EyeB", dot, center - along * gap, new Vector2(d, d), 0f, sr, 1);
        }
    }
}