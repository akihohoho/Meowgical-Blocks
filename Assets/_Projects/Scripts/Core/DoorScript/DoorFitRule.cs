using System.Collections.Generic;
using UnityEngine;

public static class DoorFitRule 
{
    public static bool DoorAccept(DoorInstance door, List<Vector2Int> blockCells, ColorType color)
    {
        if (door.ColorType != color) return false;

        Vector2Int doorRange = GetRange(door.Cell, door.Direction);
        Vector2Int blockRange = GetRange(blockCells, door.Direction);

        // Toàn bộ chiều ngang của block phải nằm gọn trong cửa, không chỉ dài vừa cửa
        return blockRange.x >= doorRange.x && blockRange.y <= doorRange.y;
    }

    // Trả về (min, max) của các ô theo trục dọc theo cửa
    private static Vector2Int GetRange(List<Vector2Int> cell, Direction direction)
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
