using System.Collections.Generic;
using UnityEngine;

public static class DoorFitRule 
{
    public static bool DoorAccept(DoorInstance door, List<Vector2Int> blockCells, ColorType color)
    {
        if (door.ColorType != color) return false;

        int doorLength = GetLength(door.Cell, door.Direction);
        int blockLength = GetLength(blockCells, door.Direction);

        return doorLength >= blockLength;
    }

    private static int GetLength(List<Vector2Int> cell, Direction direction)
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

        return max - min + 1;
    }
}
