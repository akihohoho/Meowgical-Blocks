using System.Collections.Generic;
using UnityEngine;

// Thông tin 1 cửa mà luật cần biết. Không phụ thuộc scene nên game và Level Tool dùng chung được
public readonly struct RuleDoor
{
    public readonly ColorType Color;
    public readonly Direction Direction;
    public readonly IReadOnlyList<Vector2Int> Cells;
    public readonly bool IsMagic;    // [MỚI] Cửa phép
    public readonly bool IsFrozen;   // [MỚI] Cửa đang bị đóng băng (chưa nhận khối nào)

    public RuleDoor(ColorType color, Direction direction, IReadOnlyList<Vector2Int> cells, bool isMagic = false, bool isFrozen = false)
    {
        Color = color;
        Direction = direction;
        Cells = cells;
        IsMagic = isMagic;
        IsFrozen = isFrozen;
    }
}

// Bàn chơi theo góc nhìn của luật: ô nào thuộc bàn, ô nào đang bị chiếm, ô nào là cửa
public interface IRuleBoard
{
    bool IsInside(Vector2Int cell);
    bool IsOccupied(Vector2Int cell);
    bool TryGetDoor(Vector2Int cell, out RuleDoor door);
}

// Luật di chuyển và thoát cửa của game. PlacementRule (trong game) và bộ giải (trong Level Tool) cùng gọi vào đây
public static class GameRules
{
    // Khối đặt được ở các ô này khi: ô trong bàn thì phải trống, ô ngoài bàn thì phải là cửa nhận khối này
    public static bool CanPlace(List<Vector2Int> blockCells, ColorType color, IRuleBoard board, bool isMagicBlock = false)
    {
        foreach (Vector2Int cell in blockCells)
        {
            if (board.IsInside(cell))
            {
                if (board.IsOccupied(cell)) return false;
            }
            else
            {
                if (!board.TryGetDoor(cell, out RuleDoor door)) return false;
                if (!DoorFitRule.DoorAccept(door, blockCells, color, isMagicBlock)) return false;
            }
        }
        return true;
    }

    // Chỉ cần 1 ô của khối chạm vào cửa là khối thoát
    public static bool TouchesDoor(IEnumerable<Vector2Int> blockCells, IRuleBoard board)
    {
        foreach (Vector2Int cell in blockCells)
        {
            if (board.TryGetDoor(cell, out _)) return true;
        }
        return false;
    }
}
