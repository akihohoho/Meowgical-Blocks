using UnityEngine;

public class BoardSpawn : MonoBehaviour
{
    [SerializeField] private GameObject boardPrefab;
    [SerializeField] private Sprite tileA;
    [SerializeField] private Sprite tileB;

    [Header("Khung board theo Figma (vẽ bám theo hình bàn, có lỗ khoét)")]
    [SerializeField] private bool useFrame = true;
    [SerializeField] private Color darkCellColor = new Color32(241, 217, 168, 255); // Ô caro đậm (ô nhạt là nền kem của khung)
    [SerializeField] private int frameSortingOrder = -12;
    private Sprite frameSprite;   // Ảnh khung tạo lúc chạy, xoá khi sang level khác

    public void SpawnBoard(LevelData levelData, Transform container)
    {
        GridManager grid = GridManager.instance;
        bool frame = useFrame;
        if (frame) SpawnFrame(container);

        foreach (Vector2Int cell in grid.ValidCells)
        {
            GameObject boardCell = Instantiate(boardPrefab, container);
            Sprite a = BlockSkin.BoardA != null ? BlockSkin.BoardA : tileA;
            Sprite b = BlockSkin.BoardB != null ? BlockSkin.BoardB : tileB;
            SpriteRenderer sr = boardCell.GetComponent<SpriteRenderer>();
            sr.sprite = (cell.x + cell.y) % 2 == 0 ? a : b;
            boardCell.transform.position = grid.GridToWorld(cell);
            GridVisual.FitToCell(boardCell, grid.cellSize);

            // Có khung: caro như Figma, ô góc trên trái là ô nhạt (lộ nền kem của khung), ô xen kẽ tô màu đậm
            if (frame)
            {
                bool dark = (cell.x + grid.TopRow - cell.y) % 2 != 0;
                if (!dark) { sr.enabled = false; continue; }
                sr.sprite = WhiteSprite;
                sr.color = darkCellColor;
                GridVisual.FitToSize(boardCell, new Vector2(grid.cellSize * grid.cellDistance.x, grid.cellSize * grid.cellDistance.y));
            }
        }
    }

    private static Sprite whiteSprite;
    private static Sprite WhiteSprite => whiteSprite != null ? whiteSprite
        : (whiteSprite = Sprite.Create(Texture2D.whiteTexture, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f), 4f));

    // Khung ôm đúng hình bàn chơi: chỗ khuyết ở mép thì khung chạy vòng theo, lỗ giữa bàn có gờ viền quanh
    private void SpawnFrame(Transform container)
    {
        GridManager grid = GridManager.instance;
        float pitch = grid.cellSize * grid.cellDistance.x;

        // Ảnh khung được BoardFrameBuilder lưu sẵn theo hình bàn, không xoá để Restart dùng lại ngay
        frameSprite = BoardFrameBuilder.Build(grid.ValidCells, pitch, out Vector2 centerCell);

        // Tâm ảnh = tâm khung chữ nhật bao các ô (đổi từ toạ độ ô sang world, nội suy giữa 2 ô góc)
        Vector2Int a = Vector2Int.FloorToInt(centerCell), b = Vector2Int.CeilToInt(centerCell);
        Vector2 center = (grid.GridToWorld(a) + grid.GridToWorld(b)) * 0.5f;

        GameObject go = new GameObject("BoardFrame");
        go.transform.SetParent(container, false);
        go.transform.position = center;
        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = frameSprite;
        sr.sortingOrder = frameSortingOrder;
    }
}
