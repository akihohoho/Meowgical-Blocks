using System.Collections.Generic;
using UnityEngine;
[CreateAssetMenu(fileName = "Block", menuName = "ScriptableObjects/BlockDataSO")]
public class BlockDataSO : ScriptableObject
{
    [SerializeField]private ColorType color;
    [SerializeField]private List<Vector2Int> child;
    
    public ColorType colorType => color;
    
    public List<Vector2Int> Child => child;

    public void Init(ColorType colorType, List<Vector2Int> cells)
    {
        color = colorType;
        child = cells;
    }
}
