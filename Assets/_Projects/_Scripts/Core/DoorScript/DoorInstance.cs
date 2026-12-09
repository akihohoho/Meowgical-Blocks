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
    private Vector3 mouthLocal;
    private float openingLength;

    [Header("Hình cửa (vẽ bằng DoorArt theo Figma)")]
    [SerializeField] private float gapToFloor = 0.03f;   // Khe giữa mép sàn và viền kem của cửa (theo ô)

    public int ID => id;
    public Vector2Int Pos => pos;
    public List<Vector2Int> Cell => cell;

    public DoorDataSO DoorData => doorData;
    public ColorType ColorType => doorData.Color;
    public Direction Direction => direction;
    public Vector3 ExitNormal => Outward(direction);
    public Vector3 MouthPosition => transform.TransformPoint(mouthLocal);
    public float OpeningLength => openingLength;
    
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
    // Hình cửa theo Figma (DoorArt): thanh viên thuốc + 2 tai mèo, nằm sát ngay ngoài mép sàn, trên khung tím.
    // Ảnh vẽ nằm ngang, tai hướng lên; cửa trái/phải/dưới thì xoay cho tai quay ra ngoài bàn.
    private void BuildVisual(float cellSize, Vector2 cellDistance)
    {
        bool horizontal = direction == Direction.Up || direction == Direction.Down;
        Vector2 pitch = new Vector2(cellSize * cellDistance.x, cellSize * cellDistance.y);
        float pitchAlong = horizontal ? pitch.x : pitch.y;      // 1 ô theo chiều dài cửa
        float pitchAcross = horizontal ? pitch.y : pitch.x;     // 1 ô theo chiều ngang cửa
        int cells = horizontal ? doorData.Size.x : doorData.Size.y;

        // Tâm các ô cửa (các ô cửa nằm ngay ngoài bàn). Mép lưới giữa bàn và cửa cách tâm đó nửa ô về phía trong
        Vector3 outward = Outward(direction);
        Vector3 center = new Vector3((doorData.Size.x - 1) * 0.5f * pitch.x, (doorData.Size.y - 1) * 0.5f * pitch.y, 0);
        float fromGrid = BlockArt.Gap * 0.5f + gapToFloor + DoorArt.Thickness * 0.5f;   // tâm thanh cách mép lưới (theo ô)
        center -= outward * (0.5f - fromGrid) * pitchAcross;
        mouthLocal = center - outward * (DoorArt.Thickness * pitchAlong * 0.5f);
        openingLength = DoorArt.Length(cells) * pitchAlong;

        // "Cat" = điểm xoay ở tâm cửa, chứa thanh cửa + 2 mắt => lắc đầu / nảy cả con mèo (DoorFeel)
        var cat = new GameObject("Cat").transform;
        cat.gameObject.layer = gameObject.layer;
        cat.SetParent(transform, false);
        cat.localPosition = center;

        GameObject door = Instantiate(doorPref, cat);
        door.transform.localPosition = Vector3.zero;
        door.transform.localRotation = Quaternion.Euler(0, 0, Angle(direction));
        door.transform.localScale = Vector3.one;
        SpriteRenderer sr = door.GetComponent<SpriteRenderer>();
        sr.drawMode = SpriteDrawMode.Simple;
        sr.color = Color.white;
        sr.sprite = DoorArt.Get(doorData.Color, cells, pitchAlong);

        // 2 mắt chấm ở giữa thanh (object riêng để chớp mắt, cửa phép thì ẩn đi thay bằng ngôi sao)
        Vector3 along = horizontal ? Vector3.right : Vector3.up;
        float eye = DoorArt.EyeRadius * 2f * pitchAlong;
        float gap = DoorArt.EyeGap * pitchAlong;
        AddEye(cat, "EyeA", along * gap, eye, sr);
        AddEye(cat, "EyeB", -along * gap, eye, sr);

        gameObject.AddComponent<DoorFeel>().Init(cat, pitchAlong, sr);
    }

    private void AddEye(Transform parent, string name, Vector3 localPos, float size, SpriteRenderer bar)
    {
        Sprite dot = MechanicVisual.Circle;
        SpriteRenderer eye = BlockSkin.AddChild(parent, name, dot, localPos, new Vector2(size, size), 0f, bar, 1);
        eye.color = DoorArt.EyeColor;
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
}
