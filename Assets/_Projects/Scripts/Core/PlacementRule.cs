using System.Collections.Generic;
using UnityEngine;

public class PlacementRule : MonoBehaviour
{
    [SerializeField] private DoorManager _doorManager;
    
    public bool CanPlace(BlockInstance selectedBlock, Vector2Int pos)
    {
        List<Vector2Int> blockCells = selectedBlock.GetOccupiedCells(pos);
        foreach(Vector2Int cell in blockCells)
        {
            if (GridManager.instance.IsInsideTheBoard(cell))
            {
                if (GridManager.instance.IsOccupied(cell)) return false;
            }
            else
            {
                DoorInstance doorInstance = _doorManager.FindDoorAt(cell);
                if (doorInstance == null) return false;
                if (!DoorFitRule.DoorAccept(doorInstance, blockCells, selectedBlock.ColorType)) return false;
            }
        }
        return true;
    }

    public bool IsInDoor(BlockInstance block)
    {
        foreach (Vector2Int blockCells in block.GetOccupiedCells(block.Pos))
        {
            if (_doorManager.FindDoorAt(blockCells) != null) return true;
        }

        return false;
    }
}
