using System;
using System.Collections.Generic;
using UnityEngine;

public class DragController : MonoBehaviour
{
    [SerializeField]private InputHandler inputHandler;
    [SerializeField] private PlacementRule placementRule;
    [SerializeField] private BoosterManager boosterManager;   // [MỚI] Magnet / Wand đang chờ chọn khối thì chạm để dùng booster
    private BlockInstance selectedBlock;
    private Vector2Int lastBoardPos;   // [MỚI] Ô trên bàn ngay trước bước đi vào cửa (Layer lùi về đây)
    private Vector2Int dragOffset;
    private Vector2Int targetCell;
    
    public static event Action<Vector2> OnBlocked;
    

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
        // [MỚI] Đang dùng Magnet / Wand: lần chạm này để chọn mục tiêu, không kéo khối
        if (boosterManager != null && boosterManager.TryUseOnTap(pos))
        {
            selectedBlock = null;
            return;
        }

        Collider2D hit = Physics2D.OverlapPoint(pos);
        if (hit == null)
        {
            selectedBlock = null;
            return;
        }
        selectedBlock = hit.GetComponentInParent<BlockInstance>();

        if (selectedBlock == null) return;

        // [MỚI] Ice / Lock: khối đang đóng băng hoặc bị khoá thì không kéo được
        BlockMechanic mechanic = selectedBlock.GetComponent<BlockMechanic>();
        if (mechanic != null && !mechanic.CanMove)
        {
            OnBlocked?.Invoke(selectedBlock.transform.position);
            selectedBlock = null;
            return;
        }
        
        Vector2Int fingerPos = GridManager.instance.WorldToGrid(pos);
        dragOffset = selectedBlock.Pos - fingerPos;
        targetCell = selectedBlock.Pos;
        GridManager.instance.UnregisterOccupiedCell(selectedBlock.ID, selectedBlock.GetOccupiedCells(targetCell));
        selectedBlock.SetLifted(true);

        //Debug.Log("Block này có ID là: " + selectedBlock.ID);
        //Debug.Log("Vị trí chạm: " + fingerPos + " Độ lệch" + dragOffset);
    }

    private void HandleRelease(Vector2 pos)
    {
        if (selectedBlock == null) return;
        GridManager.instance.RegisterOccupiedCell(selectedBlock.ID, selectedBlock.GetOccupiedCells(selectedBlock.Pos));
        selectedBlock.SetLifted(false);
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
        // [MỚI] Arrow: khối chỉ đi theo trục được phép
        MoveAxis axis = MoveAxis.Free;
        BlockMechanic mechanic = selectedBlock.GetComponent<BlockMechanic>();
        if (mechanic != null) axis = mechanic.ArrowAxis;

        if (axis != MoveAxis.Vertical) HorizontalStep();
        if (axis != MoveAxis.Horizontal) VerticalStep();
        selectedBlock.MoveBlock(GridManager.instance.GridToWorld(selectedBlock.Pos));

        if (placementRule.IsInDoor(selectedBlock)) ExitThroughDoor();
    }

    // [MỚI] Khối vừa chạm cửa. Khối Layer: lùi về ô trên bàn và ở lại (chỉ lớp ngoài đi qua cửa).
    // Việc còn lại (biến mất, đếm số lần thoát, chìa...) do MechanicManager làm
    private void ExitThroughDoor()
    {
        BlockInstance block = selectedBlock;
        selectedBlock = null;

        BlockMechanic mechanic = block.GetComponent<BlockMechanic>();
        if (mechanic != null && mechanic.HasLayer)
        {
            block.SetGridPos(lastBoardPos);
            block.MoveBlock(GridManager.instance.GridToWorld(lastBoardPos));
            GridManager.instance.RegisterOccupiedCell(block.ID, block.GetOccupiedCells(lastBoardPos));
            block.SetLifted(false);
        }
        MechanicManager.Instance.ExitBlock(block);
    }
    // Xem xem là step liền kề có bị occupied hay chưa? (Áp dụng khi drag Block)
    public bool CheckStep(Vector2Int step)
    {
        Vector2Int newStep = selectedBlock.Pos + step;

        if (!placementRule.CanPlace(selectedBlock, newStep))
        {
            OnBlocked?.Invoke(GridManager.instance.GridToWorld(selectedBlock.Pos));
            return false;
        }

        lastBoardPos = selectedBlock.Pos;   // [MỚI] Nhớ ô trước khi bước (bước vào cửa là bước cuối)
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
