using System.Collections.Generic;
using UnityEngine;

public class DragController : MonoBehaviour
{
    [SerializeField]private InputHandler inputHandler;
    [SerializeField] private PlacementRule placementRule;
    private BlockInstance selectedBlock;
    private Vector2Int dragOffset;
    private Vector2Int targetCell;
    

    private void OnEnable()
    {
        inputHandler.OnHold += HandleHold;
        inputHandler.OnRelease += HandleRelease;
        inputHandler.OnPress += HandlePress;
    }

    private void OnDisable()
    {
        inputHandler.OnHold -= HandleHold;
        inputHandler.OnRelease -= HandleRelease;
        inputHandler.OnPress -= HandlePress;
    }

    private void HandlePress(Vector2 pos)
    {
        Collider2D hit = Physics2D.OverlapPoint(pos);
        if (hit == null)
        {
            selectedBlock = null;
            return;
        }
        selectedBlock = hit.GetComponentInParent<BlockInstance>();

        if (selectedBlock == null) return;
        
        Vector2Int fingerPos = GridManager.instance.WorldToGrid(pos);
        dragOffset = selectedBlock.Pos - fingerPos;
        targetCell = selectedBlock.Pos;
        GridManager.instance.UnregisterOccupiedCell(selectedBlock.ID, selectedBlock.GetOccupiedCells(targetCell));
        
        //Debug.Log("Block này có ID là: " + selectedBlock.ID);
        //Debug.Log("Vị trí chạm: " + fingerPos + " Độ lệch" + dragOffset);
    }

    private void HandleRelease(Vector2 pos)
    {
        if (selectedBlock == null) return;
        GridManager.instance.RegisterOccupiedCell(selectedBlock.ID, selectedBlock.GetOccupiedCells(selectedBlock.Pos));
        //Debug.Log("Thả block " + selectedBlock.ID + " tại ô " + targetCell);
        selectedBlock = null;
    }

    private void HandleHold(Vector2 pos)
    {
        if (selectedBlock == null) return; 
        
        Vector2Int fingerCell = GridManager.instance.WorldToGrid(pos);
        Vector2Int newTarget = fingerCell + dragOffset;

        if (newTarget == targetCell) return;
        targetCell = newTarget;
        MoveTowardsTarget();
        //Debug.Log("Ô đích là: " + targetCell);
    }

    private void MoveTowardsTarget()
    {
        HorizontalStep();
        VerticalStep();
        selectedBlock.MoveBlock(GridManager.instance.GridToWorld(selectedBlock.Pos));

        if (placementRule.IsInDoor(selectedBlock))
        {
            selectedBlock.GetComponent<BlockEaterEffects>().Play();
            selectedBlock = null;
        }
    }
    // Xem xem là step liền kề có bị occupied hay chưa? (Áp dụng khi drag Block)
    public bool CheckStep(Vector2Int step)
    {
        Vector2Int newStep = selectedBlock.Pos + step;

        if (!placementRule.CanPlace(selectedBlock, newStep)) return false;
        
        selectedBlock.SetGridPos(newStep);
        return true;
    }

    private void HorizontalStep()
    {
        while (targetCell.x != selectedBlock.Pos.x)
        {
            int direction = targetCell.x > selectedBlock.Pos.x ? 1 : -1;
            if (!CheckStep(new Vector2Int(direction, 0))) break;
        }
    }
    private void VerticalStep()
    {
        while (targetCell.y != selectedBlock.Pos.y)
        {
            int direction = targetCell.y > selectedBlock.Pos.y ? 1 : -1;
            if (!CheckStep(new Vector2Int(0, direction))) break;
        }
    }
}
