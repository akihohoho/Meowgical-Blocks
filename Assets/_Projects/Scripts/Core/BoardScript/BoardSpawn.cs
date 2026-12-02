using UnityEngine;

public class BoardSpawn : MonoBehaviour
{
    [SerializeField] private GameObject boardPrefab;
    [SerializeField] private Sprite tileA;
    [SerializeField] private Sprite tileB;
    
    public void SpawnBoard(LevelData levelData, Transform container)
    {
        foreach (Vector2Int cell in GridManager.instance.ValidCells)
        {
            GameObject boardCell = Instantiate(boardPrefab, container);
            // Xem lại
            Sprite a = BlockSkin.BoardA != null ? BlockSkin.BoardA : tileA;
            Sprite b = BlockSkin.BoardB != null ? BlockSkin.BoardB : tileB;
            boardCell.GetComponent<SpriteRenderer>().sprite = (cell.x + cell.y) % 2 == 0 ? a : b;
            boardCell.transform.position = GridManager.instance.GridToWorld(cell);
            GridVisual.FitToCell(boardCell, GridManager.instance.cellSize);
        }
    }
}
