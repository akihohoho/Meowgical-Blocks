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

    [Header("Hình cửa (số đo theo Figma, tính theo cỡ ô)")]
    [SerializeField] private float barThickness = 0.55f; // Độ dày thanh cửa (gồm cả viền kem)
    [SerializeField] private float gapToGrid = 0.015f;   // Khe hở từ mép lưới tới mép trong thanh cửa
    [SerializeField] private float earSpread = 0.214f;   // Tai cách tâm cửa bao nhiêu phần chiều dài cửa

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
    
    // Tạo hình cửa theo Figma: thanh bo góc có viền kem (9-slice theo chiều dài), 2 tai mèo phía ngoài, 2 mắt ở giữa.
    // Ảnh thanh cửa vẽ nằm ngang, mặt trên hướng ra ngoài; cửa trái/phải/dưới thì xoay ảnh cho mặt trên quay ra ngoài bàn
    private void BuildVisual(float cellSize, Vector2 cellDistance)
    {
        GameObject door = Instantiate(doorPref, transform);

        bool horizontal = direction == Direction.Up || direction == Direction.Down;
        Vector2 pitch = new Vector2(cellSize * cellDistance.x, cellSize * cellDistance.y);
        float length = horizontal ? doorData.Size.x * pitch.x : doorData.Size.y * pitch.y;
        float thick = barThickness * cellSize;

        // Tâm cửa: giữa các ô cửa theo chiều dài; theo chiều ngang dịch vào để mép trong cách lưới gapToGrid ô
        Vector3 center = new Vector3(
            (doorData.Size.x - 1) * 0.5f * pitch.x,
            (doorData.Size.y - 1) * 0.5f * pitch.y, 0);
        Vector3 outward = Outward(direction);
        center -= outward * cellSize * (0.5f - gapToGrid - barThickness * 0.5f);
        door.transform.localPosition = center;

        Sprite skin = BlockSkin.Door(doorData.Color);
        SpriteRenderer sr = door.GetComponent<SpriteRenderer>();
        if (skin != null && sr != null)
        {
            ApplySkin(door, sr, skin, center, length, thick);
            return;
        }

        // Không có ảnh skin: hình chữ nhật tô màu như cũ
        GridVisual.FitToSize(door, horizontal ? new Vector2(length, thick) : new Vector2(thick, length));
        ColorPalette.ApplyColor(door, doorData.Color);
    }

    private static Vector3 Outward(Direction dir)
    {
        switch (dir)
        {
            case Direction.Up: return Vector3.up;
            case Direction.Down: return Vector3.down;
            case Direction.Left: return Vector3.left;
            default: return Vector3.right;
        }
    }

    private static float Angle(Direction dir)
    {
        switch (dir)
        {
            case Direction.Down: return 180f;
            case Direction.Left: return 90f;
            case Direction.Right: return -90f;
            default: return 0f;
        }
    }

    private void ApplySkin(GameObject door, SpriteRenderer sr, Sprite skin, Vector3 center, float length, float thick)
    {
        // Phóng đều để chiều cao ảnh = độ dày cửa, rồi kéo dài phần giữa (9-slice) cho đủ chiều dài
        float k = thick / skin.bounds.size.y;
        float angle = Angle(direction);
        sr.sprite = skin;
        sr.color = Color.white;
        sr.drawMode = SpriteDrawMode.Sliced;
        door.transform.localRotation = Quaternion.Euler(0, 0, angle);
        door.transform.localScale = new Vector3(k, k, 1f);
        sr.size = new Vector2(length / k, skin.bounds.size.y);

        Vector3 outward = Outward(direction);
        Vector3 along = (direction == Direction.Up || direction == Direction.Down) ? Vector3.right : Vector3.up;

        // Tai: số đo lấy từ Figma (tai rộng 0.6, cao 0.48 độ dày cửa, nhô ra khỏi mép ngoài, nằm sau thanh cửa)
        Sprite ear = BlockSkin.Ear(doorData.Color);
        if (ear != null)
        {
            Vector2 earSize = new Vector2(thick * 0.6f, thick * 0.48f);
            Vector3 earBase = center + outward * (thick * 0.5f + thick * 0.046f);
            float offset = length * earSpread;
            BlockSkin.AddChild(transform, "EarA", ear, earBase + along * offset, earSize, angle, sr, -1);
            BlockSkin.AddChild(transform, "EarB", ear, earBase - along * offset, earSize, angle, sr, -1);
        }

        // 2 mắt nhỏ ở giữa thanh
        Sprite dot = BlockSkin.Dot;
        if (dot != null)
        {
            float d = thick * 0.14f, gap = thick * 0.147f;
            BlockSkin.AddChild(transform, "EyeA", dot, center + along * gap, new Vector2(d, d), 0f, sr, 1);
            BlockSkin.AddChild(transform, "EyeB", dot, center - along * gap, new Vector2(d, d), 0f, sr, 1);
        }
    }
}
