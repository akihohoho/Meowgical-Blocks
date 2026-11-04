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
        mergedMesh = BlockMergedMesh.Build(cellRenderer.sprite, dataType.Child, cellSize, cellDistance, ColorPalette.GetColor(dataType.colorType));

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
        block.SetTexture("_MainTex", cellRenderer.sprite.texture);
        block.SetColor("_RendererColor", Color.white);
        block.SetVector("_Flip", Vector4.one);
        meshRenderer.SetPropertyBlock(block);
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