using System.Collections.Generic;
using UnityEngine;

public static class DoorFitRule
{
    // [SỬA] Nhận RuleDoor thay vì DoorInstance để Level Tool dùng được cùng luật này mà không cần scene
    public static bool DoorAccept(RuleDoor door, List<Vector2Int> blockCells, ColorType color, bool isMagicBlock = false)
    {
        if (door.Color != color) return false;
        if (door.IsFrozen) return false;                    // [MỚI] Ice: cửa đang đóng băng thì không nhận khối
        if (isMagicBlock && !door.IsMagic) return false;    // [MỚI] Magic: khối phép chỉ đi qua cửa phép

        Vector2Int doorRange = GetRange(door.Cells, door.Direction);
        Vector2Int blockRange = GetRange(blockCells, door.Direction);

        // Toàn bộ chiều ngang của block phải nằm gọn trong cửa, không chỉ dài vừa cửa
        return blockRange.x >= doorRange.x && blockRange.y <= doorRange.y;
    }

    // Giữ cách gọi cũ cho code đang dùng DoorInstance
    public static bool DoorAccept(DoorInstance door, List<Vector2Int> blockCells, ColorType color)
    {
        return DoorAccept(new RuleDoor(door.ColorType, door.Direction, door.Cell), blockCells, color);
    }

    // Trả về (min, max) của các ô theo trục dọc theo cửa
    private static Vector2Int GetRange(IEnumerable<Vector2Int> cell, Direction direction)
    {
        int min = 999;
        int max = -999;

        foreach (Vector2Int cells in cell)
        {
            int vec = cells.y;
            if (direction == Direction.Down || direction == Direction.Up) vec = cells.x;

            if (vec < min) min = vec;
            if (vec > max) max = vec;
        }

        return new Vector2Int(min, max);
    }
}
