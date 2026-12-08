using UnityEngine;

public class DoorSpawn : MonoBehaviour
{
    [SerializeField] private GameObject doorPrefab;
    [SerializeField] private DoorManager doorManager;

    public void SpawnDoor(LevelData levelData, Transform container)
    {
        float cellSize = GridManager.instance.cellSize;
        Vector2 cellDistance = GridManager.instance.cellDistance;
        int nextId = 0;
        // Xử lý Load DoorList
        foreach (DoorPlacement doorPlacement in levelData.DoorList)
        {
            // Sinh ra pref door, đặt vào container
            GameObject newObj = Instantiate(doorPrefab, container);
            DoorInstance newDoor = newObj.GetComponent<DoorInstance>();
            Vector2Int newPos = doorPlacement.pos;
            
            newDoor.Initialize(nextId, doorPlacement.doorType, newPos, doorPlacement.direction, cellSize, cellDistance);
            newObj.AddComponent<DoorMechanic>().Setup(doorPlacement, cellSize);   // [MỚI] Cửa phép / cửa băng
            doorManager.Register(newDoor);
            nextId++;
            // Đặt vào đúng vị trí trong world
            newObj.transform.position = GridManager.instance.GridToWorld(doorPlacement.pos);
        }
    }
}