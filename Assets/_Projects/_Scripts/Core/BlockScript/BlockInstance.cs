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
    [SerializeField] private float edgeInset = 0.035f; // Thu mép ngoài block vào (theo cỡ ô) để 2 block cạnh nhau có khe hở như Figma (Figma: 1.65px / ô 47.4px)
    private Mesh mergedMesh;
    
    public static event Action OnLifted;
    public static event Action<Vector2> OnMoved;

    [Header("Hiệu ứng nhấc block")]
    [SerializeField] private float liftScale = 1.08f;  // Block phình to bao nhiêu khi đang được kéo
    [SerializeField] private float liftTime = 0.1f;
    [SerializeField] private float outlineWidth = 0.05f;       // Độ dày viền khi được chọn, tính theo cỡ ô
    [SerializeField] private Color outlineColor = Color.white;
    [SerializeField] private int liftSortingBoost = 50;        // Block đang kéo được vẽ trên các block khác
    private Coroutine liftRoutine;
    private GameObject outline;
    private Mesh outlineMesh;
    private Renderer[] renderers;
    private int[] baseOrders;

    // [MỚI] Màu hiện tại của khối. Thường = màu trong data, riêng Layer đổi sang màu lớp trong sau khi lớp ngoài thoát
    private ColorType currentColor;
    private float cellSize;
    private Vector2 cellDistance;
    private SpriteRenderer cellTemplate;   // Ô mẫu (ẩn) để lấy material/thứ tự vẽ khi dựng lại hình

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
    }

    // [MỚI] Đổi màu khối đang có trên bàn (dùng cho Layer): xoá hình cũ rồi dựng lại bằng màu mới
    public void Recolor(ColorType newColor)
    {
        currentColor = newColor;
        if (cellTemplate == null) return;

        foreach (string part in new[] { "MergedVisual", "Outline", "Paw" })
        {
            Transform old = transform.Find(part);
            if (old != null) Destroy(old.gameObject);
        }
        if (mergedMesh != null) Destroy(mergedMesh);
        if (outlineMesh != null) Destroy(outlineMesh);

        renderers = null;   // Danh sách renderer cũ không còn đúng, lần sau tự lấy lại
        CreateMergedVisual(cellTemplate, cellSize, cellDistance);
    }

    private void CreateMergedVisual(SpriteRenderer cellRenderer, float cellSize, Vector2 cellDistance)
    {
        // Ô nhỏ lại nhưng giữ nguyên khoảng cách tâm các ô: mép ngoài lùi vào, chỗ 2 ô cùng block vẫn liền
        float pitchX = cellSize * cellDistance.x, pitchY = cellSize * cellDistance.y;
        cellSize *= 1f - edgeInset * 2f;
        cellDistance = new Vector2(pitchX / cellSize, pitchY / cellSize);

        Sprite skin = BlockSkin.Block(currentColor);
        Sprite tile = skin != null ? skin : cellRenderer.sprite;
        if (skin != null)
        {
            mergedMesh = BlockMergedMesh.Build(tile, dataType.Child, cellSize, cellDistance, Color.white, new Vector2(0.5f, 0.5f));
        }
        else
        {
            mergedMesh = BlockMergedMesh.Build(tile, dataType.Child, cellSize, cellDistance, ColorPalette.GetColor(currentColor));
        }

        GameObject visual = new GameObject("MergedVisual");
        visual.layer = gameObject.layer;
        visual.transform.SetParent(transform, false);
        visual.AddComponent<MeshFilter>().sharedMesh = mergedMesh;

        MeshRenderer meshRenderer = visual.AddComponent<MeshRenderer>();
        meshRenderer.sharedMaterial = cellRenderer.sharedMaterial;
        meshRenderer.sortingLayerID = cellRenderer.sortingLayerID;
        meshRenderer.sortingOrder = cellRenderer.sortingOrder;

        // Material sprite lấy texture và màu từ SpriteRenderer, mesh phải tự truyền vào
        MaterialPropertyBlock block = new MaterialPropertyBlock();
        block.SetTexture("_MainTex", tile.texture);
        block.SetColor("_RendererColor", Color.white);
        block.SetVector("_Flip", Vector4.one);
        meshRenderer.SetPropertyBlock(block);

        if (skin != null) AddPaw(cellRenderer, cellSize, cellDistance);
        CreateOutline(meshRenderer, cellSize, cellDistance);
    }

    // Viền sáng phía sau block, chỉ hiện khi block đang được kéo.
    // Dựng lại đúng hình block bằng BlockMergedMesh (bo góc như block) nhưng to hơn một chút và tô trắng,
    // đặt sau lưng block nên chỉ lộ ra một đường viền mảnh ôm sát hình block
    private void CreateOutline(MeshRenderer sortingFrom, float cellSize, Vector2 cellDistance)
    {
        // Ô to hơn (thêm outlineWidth mỗi bên) nhưng tâm các ô giữ nguyên chỗ cũ:
        // giữ tích cellSize * cellDistance không đổi
        float bigSize = cellSize * (1f + outlineWidth * 2f);
        Vector2 bigDistance = cellDistance * (cellSize / bigSize);

        Sprite shape = ProceduralSprites.RoundedRect;
        outlineMesh = BlockMergedMesh.Build(shape, dataType.Child, bigSize, bigDistance, outlineColor, new Vector2(0.5f, 0.5f));
        outlineMesh.name = "BlockOutline";

        outline = new GameObject("Outline");
        outline.layer = gameObject.layer;
        outline.transform.SetParent(transform, false);
        outline.AddComponent<MeshFilter>().sharedMesh = outlineMesh;

        var renderer = outline.AddComponent<MeshRenderer>();
        renderer.sharedMaterial = sortingFrom.sharedMaterial;
        renderer.sortingLayerID = sortingFrom.sortingLayerID;
        renderer.sortingOrder = sortingFrom.sortingOrder - 1;   // Vẽ sau lưng block

        var block = new MaterialPropertyBlock();
        block.SetTexture("_MainTex", shape.texture);   // Hình bo góc màu trắng, màu viền lấy từ vertex color
        block.SetColor("_RendererColor", Color.white);
        block.SetVector("_Flip", Vector4.one);
        renderer.SetPropertyBlock(block);

        outline.SetActive(false);
    }

    // Đổi thứ tự vẽ của mọi phần hình block (mesh, dấu chân, viền).
    // Block đang kéo được đẩy lên trên để phình to ra không bị block khác đè lên
    private void SetSortingBoost(int boost)
    {
        if (renderers == null)
        {
            renderers = GetComponentsInChildren<Renderer>(true);
            baseOrders = new int[renderers.Length];
            for (int i = 0; i < renderers.Length; i++) baseOrders[i] = renderers[i].sortingOrder;
        }
        for (int i = 0; i < renderers.Length; i++) renderers[i].sortingOrder = baseOrders[i] + boost;
    }

    // 1 dấu chân mèo / block, đặt ở ô gần tâm block nhất (khối chữ L vẫn nằm trên block)
    private void AddPaw(SpriteRenderer sortingFrom, float cellSize, Vector2 cellDistance)
    {
        Sprite paw = BlockSkin.Paw(currentColor);
        if (paw == null || dataType.Child.Count == 0) return;

        Vector2 center = Vector2.zero;
        foreach (Vector2Int c in dataType.Child) center += (Vector2)c;
        center /= dataType.Child.Count;

        Vector2Int best = dataType.Child[0];
        foreach (Vector2Int c in dataType.Child)
        {
            if (((Vector2)c - center).sqrMagnitude < ((Vector2)best - center).sqrMagnitude) best = c;
        }

        Vector3 pos = new Vector3(best.x * cellSize * cellDistance.x, best.y * cellSize * cellDistance.y, 0);
        float size = cellSize * 0.42f;
        BlockSkin.AddChild(transform, "Paw", paw, pos, new Vector2(size, size), 0f, sortingFrom, 1);
    }

    private void OnDestroy()
    {
        if (mergedMesh != null) Destroy(mergedMesh);
        if (outlineMesh != null) Destroy(outlineMesh);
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
        transform.position = worldPos;
    }

    // Nhấc lên: phình nhẹ để người chơi thấy rõ block nào đang được kéo. Thả xuống: về kích thước cũ
    public void SetLifted(bool lifted)
    {
        CancelLift();
        if (outline != null) outline.SetActive(lifted);
        SetSortingBoost(lifted ? liftSortingBoost : 0);
        liftRoutine = StartCoroutine(ScaleTo(lifted ? liftScale : 1f));
        if (lifted) OnLifted?.Invoke();
    }

    // Dừng hiệu ứng nhấc ngay tại chỗ (dùng khi block vào cửa, để BlockEaterEffects thu nhỏ tiếp từ kích thước hiện tại)
    public void CancelLift()
    {
        if (liftRoutine != null) StopCoroutine(liftRoutine);
        liftRoutine = null;
    }

    // Block vào cửa: tắt viền chọn
    public void HideOutline()
    {
        if (outline != null) outline.SetActive(false);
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