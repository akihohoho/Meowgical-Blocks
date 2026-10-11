using UnityEngine;

public class BoardSpawn : MonoBehaviour
{
    [SerializeField] private GameObject boardPrefab;

    public void SpawnBoard(LevelData levelData, Transform container)
    {
        foreach (Vector2Int cell in GridManager.instance.ValidCells)
        {
            GameObject boardCell = Instantiate(boardPrefab, container);
            boardCell.transform.position = GridManager.instance.GridToWorld(cell);
            GridVisual.FitToCell(boardCell, GridManager.instance.cellSize);
        }
    }
}
