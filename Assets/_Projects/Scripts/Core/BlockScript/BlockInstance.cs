using System;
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
    private Mesh mergedMesh;
    public static event Action OnMoved;

    public int ID => id;
    public Vector2Int Pos => pos;
    public ColorType ColorType => dataType.colorType;  
    
    public void Initialize(int id, BlockDataSO blockData, Vector2Int startPos, float cellSize, Vector2 cellDistance)
    {
        this.id = id;
        this.dataType = blockData;
        this.pos = startPos;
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

        if (cellRenderer != null) CreateMergedVisual(cellRenderer, cellSize, cellDistance);
    }

    private void CreateMergedVisual(SpriteRenderer cellRenderer, float cellSize, Vector2 cellDistance)
    {
        Sprite skin = BlockSkin.Block(dataType.colorType);
        Sprite tile = skin != null ? skin : cellRenderer.sprite;
        if (skin != null)
        {
            mergedMesh = BlockMergedMesh.Build(tile, dataType.Child, cellSize, cellDistance, Color.white, new Vector2(0.5f, 0.5f));
        }
        else
        {
            mergedMesh = BlockMergedMesh.Build(tile, dataType.Child, cellSize, cellDistance, ColorPalette.GetColor(dataType.colorType));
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
    }

    // 1 dấu chân mèo / block, đặt ở ô gần tâm block nhất (khối chữ L vẫn nằm trên block)
    private void AddPaw(SpriteRenderer sortingFrom, float cellSize, Vector2 cellDistance)
    {
        Sprite paw = BlockSkin.Paw(dataType.colorType);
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
        OnMoved?.Invoke();
    }

    public void MoveBlock(Vector2 worldPos)
    {
        transform.position = worldPos;
    }
}