using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public enum BoosterType { Hourglass, Magnet, Shuffle, Wand }

// 1 ô booster ở dưới màn chơi (nối trong Inspector, hoặc chạy Tools > Meowgical > Setup Boosters)
[Serializable]
public class BoosterSlot
{
    public BoosterType type;
    public int unlockLevel = 1;        // Từ level này trở đi mới dùng được
    public Button button;
    public Image icon;
    public Sprite openSprite;          // Hình khi đã mở khoá
    public GameObject countBadge;      // Huy hiệu đỏ hiện số lượt
    public TMP_Text countText;
    public GameObject lockTag;         // Nhãn "Lv.N" khi còn khoá
    public TMP_Text lockText;
}

// Booster:
//  - Hourglass : cộng thêm giây vào đồng hồ
//  - Magnet    : chạm 1 khối => khối đó bay vào cửa cùng màu vừa với nó (bỏ qua vật cản)
//  - Shuffle   : xếp lại ngẫu nhiên các khối kéo được
//  - Wand      : chạm 1 khối => xoá băng, khoá, mũi tên, lớp; chạm 1 cửa băng => phá băng
// Số lượt lưu trong PlayerPrefs. Lần đầu mở khoá được tặng freeUsesOnUnlock lượt.
public class BoosterManager : MonoBehaviour
{
    [SerializeField] private GameManager gameManager;
    [SerializeField] private LevelManager levelManager;
    [SerializeField] private DoorManager doorManager;

    [Header("Ô booster")]
    [SerializeField] private List<BoosterSlot> slots = new List<BoosterSlot>();
    [SerializeField] private Sprite lockedSprite;                  // Hình booster còn khoá (ổ khoá xám)

    [Header("Cài đặt")]
    [SerializeField] private int freeUsesOnUnlock = 2;
    [SerializeField] private float hourglassSeconds = 30f;
    [SerializeField] private Color waitingColor = new Color(1f, 0.85f, 0.4f);   // Màu nút khi đang chờ chọn khối

    private BoosterSlot waiting;   // Magnet / Wand đang chờ người chơi chạm mục tiêu (null = không chờ)

    private void Awake()
    {
        foreach (BoosterSlot slot in slots)
        {
            BoosterSlot s = slot;   // Biến riêng cho từng nút (tránh lỗi closure trong vòng lặp)
            if (s.button != null) s.button.onClick.AddListener(() => OnBoosterClicked(s));
        }
    }

    private void OnEnable() => gameManager.OnLevelStart += RefreshSlots;
    private void OnDisable() => gameManager.OnLevelStart -= RefreshSlots;

    // ================= Giao diện =================

    // Mỗi level mới: kiểm tra mở khoá, tặng lượt miễn phí, cập nhật hình
    private void RefreshSlots()
    {
        CancelWaiting();
        int level = levelManager.CurrentLevelNumber;
        foreach (BoosterSlot slot in slots)
        {
            bool unlocked = level >= slot.unlockLevel;
            if (unlocked && PlayerPrefs.GetInt("BoosterGiven_" + slot.type, 0) == 0)
            {
                PlayerPrefs.SetInt("BoosterGiven_" + slot.type, 1);
                SetCount(slot.type, GetCount(slot.type) + freeUsesOnUnlock);
            }
            UpdateSlotUI(slot);
        }
    }

    private void UpdateSlotUI(BoosterSlot slot)
    {
        bool unlocked = levelManager.CurrentLevelNumber >= slot.unlockLevel;
        int count = GetCount(slot.type);

        if (slot.icon != null)
        {
            slot.icon.sprite = unlocked ? slot.openSprite : lockedSprite;
            slot.icon.color = unlocked && count == 0 ? new Color(1f, 1f, 1f, 0.5f) : Color.white;   // Hết lượt: mờ đi
        }
        if (slot.countBadge != null) slot.countBadge.SetActive(unlocked);
        if (slot.countText != null)
        {
            slot.countText.gameObject.SetActive(unlocked);
            slot.countText.text = count.ToString();
        }
        if (slot.lockTag != null) slot.lockTag.SetActive(!unlocked);
        if (slot.lockText != null)
        {
            slot.lockText.gameObject.SetActive(!unlocked);
            slot.lockText.text = "Lv." + slot.unlockLevel;
        }
    }

    // ================= Bấm nút =================

    private void OnBoosterClicked(BoosterSlot slot)
    {
        if (!gameManager.IsPlaying) return;
        if (levelManager.CurrentLevelNumber < slot.unlockLevel) return;   // Còn khoá
        if (GetCount(slot.type) <= 0) return;                             // Hết lượt (sau này: hiện popup mua nhanh)

        switch (slot.type)
        {
            case BoosterType.Hourglass:
                gameManager.AddTime(hourglassSeconds);
                Spend(slot);
                break;

            case BoosterType.Shuffle:
                if (ShuffleBlocks()) Spend(slot);
                break;

            case BoosterType.Magnet:
            case BoosterType.Wand:
                // Bấm lần 1: chờ chạm mục tiêu. Bấm lại cùng nút: huỷ
                if (waiting == slot) CancelWaiting();
                else StartWaiting(slot);
                break;
        }
    }

    // DragController gọi khi người chơi chạm bàn. Trả về true nếu lần chạm này dùng cho booster
    public bool TryUseOnTap(Vector2 worldPos)
    {
        if (waiting == null) return false;

        // Chạm chỗ không có khối/cửa (hoặc chạm lại nút booster để huỷ): bỏ qua, vẫn giữ chế độ chờ
        bool hitDoor = doorManager.FindDoorAt(GridManager.instance.WorldToGrid(worldPos)) != null;
        if (BlockAt(worldPos) == null && !(waiting.type == BoosterType.Wand && hitDoor)) return false;

        BoosterSlot slot = waiting;
        bool used = slot.type == BoosterType.Magnet ? UseMagnet(worldPos) : UseWand(worldPos);
        if (used) Spend(slot);
        CancelWaiting();   // Đã chọn mục tiêu (dùng được hay không) thì thoát chế độ chờ
        return true;
    }

    private void StartWaiting(BoosterSlot slot)
    {
        CancelWaiting();
        waiting = slot;
        if (slot.icon != null) slot.icon.color = waitingColor;
    }

    private void CancelWaiting()
    {
        if (waiting != null) UpdateSlotUI(waiting);
        waiting = null;
    }

    private void Spend(BoosterSlot slot)
    {
        SetCount(slot.type, GetCount(slot.type) - 1);
        UpdateSlotUI(slot);
    }

    private static int GetCount(BoosterType type) => PlayerPrefs.GetInt("Booster_" + type, 0);
    private static void SetCount(BoosterType type, int value) => PlayerPrefs.SetInt("Booster_" + type, Mathf.Max(0, value));

    // ================= Magnet =================

    // Khối được chạm (không băng, không khoá) bay vào cửa cùng màu vừa với nó
    private bool UseMagnet(Vector2 worldPos)
    {
        BlockInstance block = BlockAt(worldPos);
        if (block == null) return false;

        BlockMechanic mechanic = block.GetComponent<BlockMechanic>();
        if (mechanic != null && !mechanic.CanMove) return false;
        if (FindDoorFor(block) == null) return false;

        // Khối thường rời bàn: trả lại các ô nó đang chiếm. Khối Layer ở lại bàn nên giữ nguyên
        if (mechanic == null || !mechanic.HasLayer)
        {
            GridManager.instance.UnregisterOccupiedCell(block.ID, block.GetOccupiedCells());
        }
        MechanicManager.Instance.ExitBlock(block);
        return true;
    }

    // Cửa cùng màu, không đóng băng, đúng luật phép, và đủ rộng cho khối
    private DoorInstance FindDoorFor(BlockInstance block)
    {
        BlockMechanic mechanic = block.GetComponent<BlockMechanic>();
        bool isMagicBlock = mechanic != null && mechanic.IsMagic;

        foreach (DoorInstance door in doorManager.Doors)
        {
            if (door.ColorType != block.ColorType) continue;
            DoorMechanic doorMechanic = door.GetComponent<DoorMechanic>();
            if (doorMechanic != null && doorMechanic.IsFrozen) continue;
            if (isMagicBlock && (doorMechanic == null || !doorMechanic.IsMagic)) continue;

            // Cửa trên/dưới so bề ngang khối, cửa trái/phải so bề cao khối
            bool horizontalDoor = door.Direction == Direction.Up || door.Direction == Direction.Down;
            if (BlockSpan(block, horizontalDoor) <= door.Cell.Count) return door;
        }
        return null;
    }

    // Khối rộng (horizontal = true) hoặc cao bao nhiêu ô
    private static int BlockSpan(BlockInstance block, bool horizontal)
    {
        int min = int.MaxValue, max = int.MinValue;
        foreach (Vector2Int c in block.Shape)
        {
            int v = horizontal ? c.x : c.y;
            min = Mathf.Min(min, v);
            max = Mathf.Max(max, v);
        }
        return max - min + 1;
    }

    // ================= Wand =================

    // Chạm khối: xoá cơ chế của khối. Chạm cửa: phá băng cửa
    private bool UseWand(Vector2 worldPos)
    {
        BlockInstance block = BlockAt(worldPos);
        if (block != null)
        {
            BlockMechanic mechanic = block.GetComponent<BlockMechanic>();
            return mechanic != null && mechanic.RemoveMechanics();
        }

        Vector2Int cell = GridManager.instance.WorldToGrid(worldPos);
        DoorInstance door = doorManager.FindDoorAt(cell);
        if (door == null) return false;
        DoorMechanic doorMechanic = door.GetComponent<DoorMechanic>();
        return doorMechanic != null && doorMechanic.RemoveIce();
    }

    // ================= Shuffle =================

    // Xếp lại ngẫu nhiên mọi khối kéo được vào chỗ trống trên bàn.
    // Khối băng / khoá giữ nguyên chỗ. Xếp không được thì trả mọi khối về chỗ cũ
    private bool ShuffleBlocks()
    {
        var blocks = new List<BlockInstance>();
        foreach (BlockInstance b in FindObjectsByType<BlockInstance>(FindObjectsSortMode.None))
        {
            BlockMechanic m = b.GetComponent<BlockMechanic>();
            Collider2D col = b.GetComponentInChildren<Collider2D>();
            bool beingEaten = col != null && !col.enabled;   // Khối đang thu nhỏ vào cửa
            if (!beingEaten && (m == null || m.CanMove)) blocks.Add(b);
        }
        if (blocks.Count < 2) return false;

        // Nhấc hết các khối ra khỏi bàn, nhớ chỗ cũ
        var oldPos = new Dictionary<BlockInstance, Vector2Int>();
        foreach (BlockInstance b in blocks)
        {
            oldPos[b] = b.Pos;
            GridManager.instance.UnregisterOccupiedCell(b.ID, b.GetOccupiedCells());
        }

        // Trộn thứ tự rồi đặt từng khối vào 1 chỗ trống ngẫu nhiên
        Shuffle(blocks);
        var placed = new List<BlockInstance>();
        foreach (BlockInstance b in blocks)
        {
            List<Vector2Int> spots = FreeSpots(b);
            if (spots.Count == 0) break;
            Vector2Int spot = spots[UnityEngine.Random.Range(0, spots.Count)];
            GridManager.instance.RegisterOccupiedCell(b.ID, b.GetOccupiedCells(spot));
            b.SetGridPos(spot);
            placed.Add(b);
        }

        // Không đủ chỗ cho mọi khối: trả hết về chỗ cũ
        if (placed.Count < blocks.Count)
        {
            foreach (BlockInstance b in placed) GridManager.instance.UnregisterOccupiedCell(b.ID, b.GetOccupiedCells());
            foreach (BlockInstance b in blocks)
            {
                b.SetGridPos(oldPos[b]);
                GridManager.instance.RegisterOccupiedCell(b.ID, b.GetOccupiedCells());
            }
            return false;
        }

        foreach (BlockInstance b in blocks) b.MoveBlock(GridManager.instance.GridToWorld(b.Pos));
        return true;
    }

    // Các vị trí đặt được khối b: mọi ô của khối nằm trong bàn và đang trống
    private static List<Vector2Int> FreeSpots(BlockInstance b)
    {
        var spots = new List<Vector2Int>();
        foreach (Vector2Int origin in GridManager.instance.ValidCells)
        {
            bool ok = true;
            foreach (Vector2Int c in b.GetOccupiedCells(origin))
            {
                if (!GridManager.instance.IsInsideTheBoard(c) || GridManager.instance.IsOccupied(c)) { ok = false; break; }
            }
            if (ok) spots.Add(origin);
        }
        return spots;
    }

    private static void Shuffle<T>(List<T> list)
    {
        for (int i = list.Count - 1; i > 0; i--)
        {
            int j = UnityEngine.Random.Range(0, i + 1);
            (list[i], list[j]) = (list[j], list[i]);
        }
    }

    // Khối nằm dưới điểm chạm (null nếu không có)
    private static BlockInstance BlockAt(Vector2 worldPos)
    {
        Collider2D hit = Physics2D.OverlapPoint(worldPos);
        return hit != null ? hit.GetComponentInParent<BlockInstance>() : null;
    }
}
