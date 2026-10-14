using UnityEngine;

[CreateAssetMenu(fileName = "Door",  menuName = "ScriptableObjects/DoorDataSO")]
public class DoorDataSO: ScriptableObject
{
    [SerializeField]private Vector2Int size;
    [SerializeField]private ColorType color;
    //[SerializeField] private GameObject catPref;
    
    public Vector2Int Size => size;
    public ColorType Color => color;
    //public GameObject CatPref => catPref;
}