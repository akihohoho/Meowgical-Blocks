using UnityEngine;

public class BlockSpawn : MonoBehaviour
{
    [SerializeField] private GameObject blockPrefab;

    public void SpawnBlock(LevelData levelData, Transform container)
    {
        float cellSize = GridManager.instance.cellSize;
        Vector2 cellDistance = GridManager.instance.cellDistance;
        int nextId = 0;
        // Xử lý Load BlockList
        foreach (BlockPlacement blockPlacement in levelData.BlockList)
        {
            // Sinh ra pref block, đặt vào container
            GameObject newObj = Instantiate(blockPrefab, container);
            BlockInstance newBlock = newObj.GetComponent<BlockInstance>();
            Vector2Int newPos = blockPlacement.pos;
            
            // Setup ID và position
            int id = nextId++;
            newBlock.Initialize(id, blockPlacement.blockType, newPos, cellSize, cellDistance);

            // [MỚI] Gắn cơ chế (Arrow, Magic, Layer, Ice, Key, Lock) theo dữ liệu level
            newObj.AddComponent<BlockMechanic>().Setup(blockPlacement);

            // Đặt vào đúng vị trí trong world
            newBlock.transform.position = GridManager.instance.GridToWorld(newPos);

            // Đăng ký cells trên GridManager
            GridManager.instance.RegisterOccupiedCell(id, newBlock.GetOccupiedCells(newPos));

        }
    }
}
