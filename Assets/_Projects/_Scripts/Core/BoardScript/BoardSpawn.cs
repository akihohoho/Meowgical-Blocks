using UnityEngine;

public class BoardSpawn : MonoBehaviour
{
    [SerializeField] private GameObject boardPrefab;
    [SerializeField] private Sprite tileA;
    [SerializeField] private Sprite tileB;

    [Header("Khung board theo Figma (vẽ bám theo hình bàn, có lỗ khoét)")]
    [SerializeField] private bool useFrame = true;
    [SerializeField] private int frameSortingOrder = -12;
    private Sprite frameSprite;   // Ảnh sàn + khung, BoardArt giữ lại để Restart dùng ngay

    public void SpawnBoard(LevelData levelData, Transform container)
    {
        GridManager grid = GridManager.instance;
        bool frame = useFrame;
        if (frame)
        {
            // Sàn caro + khung vẽ chung trong 1 ảnh (BoardArt), không cần sinh từng ô nữa
            SpawnFrame(container);
            return;
        }

        foreach (Vector2Int cell in grid.ValidCells)
        {
            GameObject boardCell = Instantiate(boardPrefab, container);
            Sprite a = BlockSkin.BoardA != null ? BlockSkin.BoardA : tileA;
            Sprite b = BlockSkin.BoardB != null ? BlockSkin.BoardB : tileB;
            SpriteRenderer sr = boardCell.GetComponent<SpriteRenderer>();
            sr.sprite = (cell.x + cell.y) % 2 == 0 ? a : b;
            boardCell.transform.position = grid.GridToWorld(cell);
            GridVisual.FitToCell(boardCell, grid.cellSize);
        }
    }

    // Sàn + khung ôm đúng hình bàn chơi (chỗ khuyết ở mép thì khung chạy vòng theo), vẽ bằng BoardArt theo Figma
    private void SpawnFrame(Transform container)
    {
        GridManager grid = GridManager.instance;
        float pitchX = grid.cellSize * grid.cellDistance.x;
        float pitchY = grid.cellSize * grid.cellDistance.y;

        // Ô góc trên trái là ô nhạt, các ô xen kẽ tô màu caro đậm
        int darkParity = (grid.TopRow + 1) % 2;
        frameSprite = BoardArt.Get(grid.ValidCells, darkParity, pitchX);

        GameObject go = new GameObject("BoardFrame");
        go.transform.SetParent(container, false);
        go.transform.position = grid.GridToWorld(Vector2Int.zero);   // gốc ảnh = tâm ô (0,0)
        go.transform.localScale = new Vector3(1f, pitchY / pitchX, 1f);
        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = frameSprite;
        sr.sortingOrder = frameSortingOrder;
    }
}
