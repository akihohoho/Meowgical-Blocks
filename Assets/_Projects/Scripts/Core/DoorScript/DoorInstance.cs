using System.Collections.Generic;
using UnityEngine;


public class DoorInstance : MonoBehaviour
{
   private int id;
   private Vector2Int pos;
   [SerializeField] private DoorDataSO doorData;
   [SerializeField] private GameObject doorPref;

   public int ID => id;
   public Vector2Int Pos => pos;

   public void Initialize()
   {
      
   }
}
