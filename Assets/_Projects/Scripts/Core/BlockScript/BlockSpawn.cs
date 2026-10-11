using UnityEngine;

public class BlockSpawn : MonoBehaviour
{
    [SerializeField] private GameObject blockPrefab;

    public void SpawnBlock(LevelData levelData, Transform container)
    {
        int nextId = 0;
        // Xử lý Load BlockList
        foreach (BlockPlacement blockPlacement in levelData.BlockList)
        {
            // Sinh ra pref block, đặt vào container
            GameObject newObj = Instantiate(blockPrefab, container);
            BlockInstance newBlock = newObj.GetComponent<BlockInstance>();
            Vector2Int newPos = blockPlacement.pos;
            
            // Setup ID và position
            newBlock.Initialize(nextId, blockPlacement.blockType, newPos);
            nextId++;
            
            // Đặt vào đúng vị trí trong world
            newBlock.transform.position = GridManager.instance.GridToWorld(newPos);
            
            // Đăng ký cells trên GridManager
            GridManager.instance.RegisterOccupiedCell(nextId - 1, newBlock.GetOccupiedCells(newPos));

        }
    }
}
