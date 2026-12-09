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

    // [HIỆU ỨNG] Chống spam dấu X: chỉ khi người chơi CỐ Ý đẩy khối vào cửa sai màu (giữ đẩy liên tục
    // wrongDoorHold giây) thì mèo mới lắc đầu. Lướt ngang qua / trượt tay chạm cửa sẽ không có phản ứng.
    [SerializeField] private float wrongDoorHold = 0.3f;
    private DoorInstance pushingDoor;   // Cửa sai đang bị đẩy vào (null = không đẩy cửa nào)
    private float pushStart;
    private bool wrongShown;            // Lần đẩy này đã hiện X rồi
    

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
            mechanic.DenyTap();   // Nảy + rung + ổ khoá lắc: báo là không kéo được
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
        ClearPush();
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
        DoorInstance before = pushingDoor;
        blockedByDoor = null;
        MoveTowardsTarget();
        // Ngón tay đã đổi hướng / không còn đẩy vào cửa sai đó nữa => huỷ đếm giờ
        if (blockedByDoor != before) ClearPush();
        if (blockedByDoor != null && pushingDoor == null)
        {
            pushingDoor = blockedByDoor;
            pushStart = Time.time;
        }
        //Debug.Log("Ô đích là: " + targetCell);
    }

    private DoorInstance blockedByDoor;   // Cửa sai chặn khối trong lần di chuyển vừa rồi

    // Đếm giờ đẩy cửa sai: đủ lâu mới cho mèo lắc đầu (1 lần mỗi lần đẩy)
    private void Update()
    {
        if (pushingDoor == null || wrongShown || selectedBlock == null) return;
        if (Time.time - pushStart < wrongDoorHold) return;
        wrongShown = true;
        DoorFeel feel = pushingDoor.GetComponent<DoorFeel>();
        if (feel != null) feel.Wrong();
        Sfx.Play(SfxType.WrongDoor, pushingDoor.transform.position);   // Tiếng "không" cùng lúc mèo lắc đầu, lệch trái/phải theo cửa
    }

    private void ClearPush()
    {
        pushingDoor = null;
        wrongShown = false;
    }

    private void MoveTowardsTarget()
    {
        // [MỚI] Arrow: khối chỉ đi theo trục được phép
        MoveAxis axis = MoveAxis.Free;
        BlockMechanic mechanic = selectedBlock.GetComponent<BlockMechanic>();
        if (mechanic != null) axis = mechanic.ArrowAxis;

        // [HIỆU ỨNG] Kéo theo trục bị cấm: huy hiệu trục lắc, khối không đi theo trục đó
        if (mechanic != null && axis != MoveAxis.Free)
        {
            bool wrongAxis = axis == MoveAxis.Vertical ? targetCell.x != selectedBlock.Pos.x : targetCell.y != selectedBlock.Pos.y;
            if (wrongAxis) mechanic.WiggleAxis();
        }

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
        ClearPush();   // Đã vào cửa đúng: không được hiện X nữa

        // Tìm cửa NGAY lúc khối còn đứng ở ô cửa. Khối Layer lùi về bàn rồi mới tìm thì không thấy cửa,
        // vỏ lớp ngoài chỉ tan tại chỗ và mèo ở cửa không ăn
        DoorInstance door = BlockEaterEffects.FindDoor(block);

        BlockMechanic mechanic = block.GetComponent<BlockMechanic>();
        if (mechanic != null && mechanic.HasLayer)
        {
            block.SetGridPos(lastBoardPos);
            block.MoveBlock(GridManager.instance.GridToWorld(lastBoardPos));
            GridManager.instance.RegisterOccupiedCell(block.ID, block.GetOccupiedCells(lastBoardPos));
            block.SetLifted(false);
        }
        MechanicManager.Instance.ExitBlock(block, door);
    }
    // Xem xem là step liền kề có bị occupied hay chưa? (Áp dụng khi drag Block)
    public bool CheckStep(Vector2Int step)
    {
        Vector2Int newStep = selectedBlock.Pos + step;

        if (!placementRule.CanPlace(selectedBlock, newStep))
        {
            OnBlocked?.Invoke(GridManager.instance.GridToWorld(selectedBlock.Pos));
            PlayBlockedFeel(step, newStep);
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

    // [HIỆU ỨNG] Bị chặn: block bẹp + nảy lại; block bị va thì rung.
    // Chỗ chặn là cửa SAI (khác màu / đóng băng / không phải cửa phép) thì ghi nhớ, Update quyết định có lắc đầu không
    private void PlayBlockedFeel(Vector2Int step, Vector2Int newStep)
    {
        if (selectedBlock.Feel != null) selectedBlock.Feel.Bump(step);

        // Khối bị va vào: rung nhẹ (Figma "Va chạm": block kia rung)
        foreach (Vector2Int c in selectedBlock.GetOccupiedCells(newStep))
        {
            BlockInstance other = BlockAtCell(c);
            if (other != null && other != selectedBlock && other.Feel != null) { other.Feel.Shake(); break; }
        }

        DoorManager doors = FindAnyObjectByType<DoorManager>();
        if (doors == null) return;
        foreach (Vector2Int c in selectedBlock.GetOccupiedCells(newStep))
        {
            DoorInstance door = doors.FindDoorAt(c);
            if (door == null) continue;
            if (IsWrongDoor(door, selectedBlock)) blockedByDoor = door;
            return;
        }
    }

    // Cửa này có phải "cửa sai" với khối không (khác màu, đang đóng băng, khối phép mà cửa thường)
    private static bool IsWrongDoor(DoorInstance door, BlockInstance block)
    {
        if (door.ColorType != block.ColorType) return true;
        DoorMechanic dm = door.GetComponent<DoorMechanic>();
        if (dm != null && dm.IsFrozen) return true;
        BlockMechanic bm = block.GetComponent<BlockMechanic>();
        return bm != null && bm.IsMagic && (dm == null || !dm.IsMagic);
    }

    // Khối đang nằm ở ô c (null nếu trống)
    private static BlockInstance BlockAtCell(Vector2Int c)
    {
        Collider2D hit = Physics2D.OverlapPoint(GridManager.instance.GridToWorld(c));
        return hit != null ? hit.GetComponentInParent<BlockInstance>() : null;
    }
}
