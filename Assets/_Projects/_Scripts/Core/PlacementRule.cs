using System.Collections.Generic;
using UnityEngine;

public class PlacementRule : MonoBehaviour
{
    [SerializeField] private DoorManager _doorManager;

    // [SỬA] Luật nằm trong GameRules (dùng chung với Level Tool). Lớp này chỉ nối luật với scene
    private class SceneBoard : IRuleBoard
    {
        private readonly DoorManager doorManager;

        public SceneBoard(DoorManager doorManager)
        {
            this.doorManager = doorManager;
        }

        public bool IsInside(Vector2Int cell) => GridManager.instance.IsInsideTheBoard(cell);

        public bool IsOccupied(Vector2Int cell) => GridManager.instance.IsOccupied(cell);

        public bool TryGetDoor(Vector2Int cell, out RuleDoor door)
        {
            DoorInstance instance = doorManager.FindDoorAt(cell);
            if (instance == null)
            {
                door = default;
                return false;
            }
            // [MỚI] Gửi kèm trạng thái cơ chế của cửa (phép, đóng băng) cho luật
            DoorMechanic mechanic = instance.GetComponent<DoorMechanic>();
            bool isMagic = mechanic != null && mechanic.IsMagic;
            bool isFrozen = mechanic != null && mechanic.IsFrozen;
            door = new RuleDoor(instance.ColorType, instance.Direction, instance.Cell, isMagic, isFrozen);
            return true;
        }
    }

    private SceneBoard sceneBoard;
    private SceneBoard Board => sceneBoard ??= new SceneBoard(_doorManager);

    public bool CanPlace(BlockInstance selectedBlock, Vector2Int pos)
    {
        List<Vector2Int> blockCells = selectedBlock.GetOccupiedCells(pos);
        BlockMechanic mechanic = selectedBlock.GetComponent<BlockMechanic>();
        bool isMagic = mechanic != null && mechanic.IsMagic;   // [MỚI] Khối phép
        return GameRules.CanPlace(blockCells, selectedBlock.ColorType, Board, isMagic);
    }

    public bool IsInDoor(BlockInstance block)
    {
        return GameRules.TouchesDoor(block.GetOccupiedCells(block.Pos), Board);
    }
}
