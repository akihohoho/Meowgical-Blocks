using UnityEngine;

public class DoorSpawn : MonoBehaviour
{
    [SerializeField] private GameObject doorPrefab;

    public void SpawnDoor(LevelData levelData, Transform container)
    {
        // Xử lý Load DoorList
        foreach (DoorPlacement doorPlacement in levelData.DoorList)
        {
            // Sinh ra pref door, đặt vào container
            GameObject newObj = Instantiate(doorPrefab, container);

            // Đặt vào đúng vị trí trong world
            newObj.transform.position = GridManager.instance.GridToWorld(doorPlacement.pos);
        }
    }
}
