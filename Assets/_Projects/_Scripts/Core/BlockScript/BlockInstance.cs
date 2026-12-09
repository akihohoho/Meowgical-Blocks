using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class BlockInstance : MonoBehaviour
{
    private int id;
    private Vector2Int pos;
    [SerializeField] private BlockDataSO dataType;
    [SerializeField] private GameObject cellPrefab;
    [SerializeField] private bool isActive;
    [SerializeField] private bool mergeCells = true; // Bật: các ô hiển thị thành 1 khối liền. Tắt: từng ô riêng như cũ
    
    public static event Action OnLifted;
    public static event Action<Vector2> OnMoved;

    [Header("Hiệu ứng nhấc block")]
    [SerializeField] private float liftScale = 1.08f;  // Block phình to bao nhiêu khi đang được kéo
    [SerializeField] private float liftTime = 0.1f;
    [SerializeField] private int liftSortingBoost = 50;        // Block đang kéo được vẽ trên các block khác
    private Coroutine liftRoutine;
    private Renderer[] renderers;
    private int[] baseOrders;

    // [MỚI] Màu hiện tại của khối. Thường = màu trong data, riêng Layer đổi sang màu lớp trong sau khi lớp ngoài thoát
    private ColorType currentColor;
    private float cellSize;
    private Vector2 cellDistance;
    private SpriteRenderer cellTemplate;   // Ô mẫu (ẩn) để lấy material/thứ tự vẽ khi dựng lại hình
    private BlockFeel feel;                // Hiệu ứng cảm giác (có thể null nếu không có hình)
    public BlockFeel Feel => feel;

    public int ID => id;
    public Vector2Int Pos => pos;
    public ColorType ColorType => currentColor;
    public List<Vector2Int> Shape => dataType.Child;   // [MỚI] Các ô của khối (toạ độ tương đối)
    public float CellSize => cellSize;
    public Vector2 CellDistance => cellDistance;
    
    public void Initialize(int id, BlockDataSO blockData, Vector2Int startPos, float cellSize, Vector2 cellDistance)
    {
        this.id = id;
        this.dataType = blockData;
        this.pos = startPos;
        this.currentColor = blockData.colorType;
        this.cellSize = cellSize;
        this.cellDistance = cellDistance;
        isActive = true;
        SpriteRenderer cellRenderer = null;

        foreach (Vector2Int offset in dataType.Child)
        {
            GameObject cell = Instantiate(cellPrefab, transform);
            cell.transform.localPosition = new Vector3(
                offset.x * cellSize * cellDistance.x,
                offset.y * cellSize * cellDistance.y, 0);

            GridVisual.FitToCell(cell, cellSize);
            ColorPalette.ApplyColor(cell, dataType.colorType);

            // Các ô chỉ giữ collider để kéo thả, hình ảnh chuyển sang mesh liền bên dưới
            if (mergeCells)
            {
                cellRenderer = cell.GetComponent<SpriteRenderer>();
                cellRenderer.enabled = false;
            }
        }

        cellTemplate = cellRenderer;
        if (cellRenderer != null) CreateMergedVisual(cellRenderer, cellSize, cellDistance);

        // Hiệu ứng nhấc/kéo/thả/va chạm/vào cửa (Effects/BlockFeel)
        SpriteRenderer art = transform.Find("MergedVisual")?.GetComponent<SpriteRenderer>();
        if (art != null)
        {
            feel = gameObject.AddComponent<BlockFeel>();
            feel.Init(cellSize * cellDistance.x, art.sprite, art);
        }
    }

    // [MỚI] Đổi màu khối đang có trên bàn (dùng cho Layer): xoá hình cũ rồi dựng lại bằng màu mới
    public void Recolor(ColorType newColor)
    {
        currentColor = newColor;
        if (cellTemplate == null) return;

        foreach (string part in new[] { "MergedVisual", "Paw" })
        {
            Transform old = transform.Find(part);
            if (old != null) Destroy(old.gameObject);
        }

        renderers = null;   // Danh sách renderer cũ không còn đúng, lần sau tự lấy lại
        CreateMergedVisual(cellTemplate, cellSize, cellDistance);
    }

    private void CreateMergedVisual(SpriteRenderer cellRenderer, float cellSize, Vector2 cellDistance)
    {
        // Hình block vẽ bằng BlockArt theo Figma: 1 ảnh cho cả block, khe/bo góc tính theo 1 ô lưới
        float pitchX = cellSize * cellDistance.x, pitchY = cellSize * cellDistance.y;
        Sprite art = BlockArt.Get(dataType.Child, currentColor, pitchX);

        GameObject visual = new GameObject("MergedVisual");
        visual.layer = gameObject.layer;
        visual.transform.SetParent(transform, false);
        visual.transform.localScale = new Vector3(1f, pitchY / pitchX, 1f); // ô không vuông thì kéo theo chiều dọc

        SpriteRenderer sr = visual.AddComponent<SpriteRenderer>();
        sr.sprite = art;
        sr.sharedMaterial = cellRenderer.sharedMaterial;
        sr.sortingLayerID = cellRenderer.sortingLayerID;
        sr.sortingOrder = cellRenderer.sortingOrder;

        // Dấu chân mèo: object con của block, cỡ 0.32 ô, đặt theo BlockArt.IconCenter, luôn dựng đứng
        Vector2 icon = BlockArt.IconCenter(dataType.Child);
        float pawSize = 0.32f * pitchX;
        BlockSkin.AddChild(transform, "Paw", BlockArt.Paw(currentColor), new Vector3(icon.x * pitchX, icon.y * pitchY, 0f),
            new Vector2(pawSize, pawSize), 0f, sr, 1);

    }

    // Booster đang chờ chọn khối: khối chọn được nổi lên trên lớp nền tối (boost thật lớn) và thở nhịp nhàng
    public void SetHighlight(bool on, int boost)
    {
        SetSortingBoost(on ? boost : 0);
        if (feel != null) feel.SetHighlight(on);
    }

    // Đổi thứ tự vẽ của mọi phần hình block (hình khối và dấu chân).
    // Block đang kéo được đẩy lên trên để phình to ra không bị block khác đè lên
    private void SetSortingBoost(int boost)
    {
        if (renderers == null)
        {
            renderers = GetComponentsInChildren<Renderer>(true);
            baseOrders = new int[renderers.Length];
            for (int i = 0; i < renderers.Length; i++) baseOrders[i] = renderers[i].sortingOrder;
        }
        for (int i = 0; i < renderers.Length; i++)
        {
            if (renderers[i] != null) renderers[i].sortingOrder = baseOrders[i] + boost;   // Hạt lấp lánh tự huỷ => có thể null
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
        OnMoved?.Invoke(GridManager.instance.GridToWorld(newPos));
    }

    public void MoveBlock(Vector2 worldPos)
    {
        if (feel != null) { feel.SetTarget(worldPos); return; }   // Trượt mượt tới ô mới
        transform.position = worldPos;
    }

    // Nhấc lên: phình nhẹ để người chơi thấy rõ block nào đang được kéo. Thả xuống: về kích thước cũ
    public void SetLifted(bool lifted)
    {
        CancelLift();
        SetSortingBoost(lifted ? liftSortingBoost : 0);
        if (feel != null) feel.Lift(lifted);   // Nhấc: to + cao + bóng đổ. Thả: bẹp-giãn + bụi
        else liftRoutine = StartCoroutine(ScaleTo(lifted ? liftScale : 1f));
        if (lifted) OnLifted?.Invoke();
    }

    // Dừng hiệu ứng nhấc ngay tại chỗ (dùng khi block vào cửa, để BlockEaterEffects thu nhỏ tiếp từ kích thước hiện tại)
    public void CancelLift()
    {
        if (liftRoutine != null) StopCoroutine(liftRoutine);
        liftRoutine = null;
    }

    private IEnumerator ScaleTo(float target)
    {
        Vector3 start = transform.localScale;
        Vector3 end = Vector3.one * target;
        for (float t = 0f; t < liftTime; t += Time.deltaTime)
        {
            transform.localScale = Vector3.LerpUnclamped(start, end, Ease.OutBack(t / liftTime));
            yield return null;
        }
        transform.localScale = end;
        liftRoutine = null;
    }
}