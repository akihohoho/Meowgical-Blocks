using UnityEngine;

[System.Serializable]
public class BlockPlacement // Class này dùng để gán vị trí ban đầu (initial setup) không thay đổi dùng để restart hoặc loadd
{
    public BlockDataSO  blockType;
    public Vector2Int pos;
}
