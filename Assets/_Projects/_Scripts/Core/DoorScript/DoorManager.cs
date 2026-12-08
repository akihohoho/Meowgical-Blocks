using System.Collections.Generic;
using UnityEngine;

public class DoorManager : MonoBehaviour
{
    private List<DoorInstance> doorList = new List<DoorInstance>();

    // [MỚI] Danh sách cửa của level (Magnet dùng để tìm cửa cho khối)
    public List<DoorInstance> Doors => doorList;

    public DoorInstance FindDoorAt(Vector2Int pos)
    {
        foreach(DoorInstance door in doorList)
        {
            if (door.Cell.Contains(pos)) return door;
        }

        return null;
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
