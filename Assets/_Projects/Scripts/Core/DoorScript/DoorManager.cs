using System.Collections.Generic;
using UnityEngine;

public class DoorManager : MonoBehaviour
{
    private List<DoorInstance> doorList = new List<DoorInstance>();

    public DoorInstance FindDoorAt(Vector2Int pos)
    {
        foreach(DoorInstance door in doorList)
        {
            if (door.Cell.Contains(pos)) return door;
        }

        return null;
    }
    public bool CanEnterDoor(Vector2Int cell, ColorType color)
    {
        DoorInstance doorIns = FindDoorAt(cell);
        if (doorIns == null) return false;
        return color == doorIns.ColorType;
    }
    public void Register(DoorInstance door)
    {
        doorList.Add(door);
    }

    public void Clear()
    {
        doorList.Clear();
    }
}
