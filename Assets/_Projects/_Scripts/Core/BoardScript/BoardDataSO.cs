using System.Collections.Generic;
using UnityEngine;
[CreateAssetMenu(fileName = "Board",  menuName = "ScriptableObjects/BoardDataSO")]
public class BoardDataSO : ScriptableObject
{
    [SerializeField]private Vector2Int boardSize;
    [SerializeField]private float cellSize;
    [SerializeField]private Vector2 cellDistance;
    [SerializeField]private List<Vector2Int> unValidCells;
    
    public Vector2Int BoardSize => boardSize;
    public float CellSize => cellSize;
    public List<Vector2Int> UnValidCells => unValidCells;
    public Vector2 CellDistance => cellDistance;

    public void Init(Vector2Int size, float cell, Vector2 distance, List<Vector2Int> blocked)
    {
        boardSize = size;
        cellSize = cell;
        cellDistance = distance;
        unValidCells = blocked;
    }
}
