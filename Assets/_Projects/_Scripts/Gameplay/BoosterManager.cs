using DG.Tweening;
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
//  - Hourglass : đóng băng đồng hồ vài giây (không trừ giờ)
//  - Magnet    : chạm 1 khối => khối đó bay vào cửa cùng màu vừa với nó (bỏ qua vật cản)
//  - Shuffle   : xếp lại ngẫu nhiên các khối kéo được
//  - Wand      : chạm 1 khối => xoá băng, khoá, mũi tên, lớp; chạm 1 cửa băng => phá băng
// Số lượt lưu trong PlayerPrefs. Lần đầu mở khoá được tặng 2 lượt.
public class BoosterManager : MonoBehaviour
{
    public const int ShuffleUnlockLevel = 7;

    [SerializeField] private GameManager gameManager;
    [SerializeField] private LevelManager levelManager;
    [SerializeField] private DoorManager doorManager;

    [Header("Ô booster")]
    [SerializeField] private List<BoosterSlot> slots = new List<BoosterSlot>();
    [SerializeField] private Sprite lockedSprite;                  // Hình booster còn khoá (ổ khoá xám)

    [Header("Cài đặt")]
    private const int FreeUsesOnUnlock = 2;
    [SerializeField] private float hourglassSeconds = 10f;   // Đóng băng đồng hồ bao nhiêu giây
    [SerializeField] private Color waitingColor = new Color(1f, 0.85f, 0.4f);   // Màu nút khi đang chờ chọn khối

    private BoosterSlot waiting;   // Magnet / Wand đang chờ người chơi chạm mục tiêu (null = không chờ)
    private readonly List<BlockInstance> targetBlocks = new List<BlockInstance>();   // Khối chọn được (đang sáng)
    private readonly List<DoorInstance> targetDoors = new List<DoorInstance>();      // Cửa chọn được (Wand: cửa băng)

    // Hướng dẫn booster mới mở khoá: bắt người chơi bấm đúng booster này 1 lần
    private BoosterSlot tutorial;
    private GameObject tutorialDim;
    private GameObject targetHint;
    private Canvas raisedCanvas;   // Canvas tạm gắn vào nút booster để nó nổi trên lớp tối
    private bool createdCanvas;    // Canvas đó do mình thêm (thì mới gỡ)
    private Vector3 tutorialScale; // Scale gốc của nút (để trả lại sau khi nhấp nháy)
    private int levelSession;

    private void Awake()
    {
        foreach (BoosterSlot slot in slots)
        {
            // Upgrade older scenes configured to introduce Shuffle on the more crowded Level 6.
            if (slot.type == BoosterType.Shuffle && slot.unlockLevel == 6)
                slot.unlockLevel = ShuffleUnlockLevel;
            BoosterSlot s = slot;   // Biến riêng cho từng nút (tránh lỗi closure trong vòng lặp)
            if (s.button != null) s.button.onClick.AddListener(() => OnBoosterClicked(s));
        }
    }

    private void OnEnable()
    {
        gameManager.OnLevelStart += RefreshSlots;
        gameManager.OnGameEnd += HandleGameEnd;
        gameManager.OnLevelStop += HandleLevelStop;
    }

    private void OnDisable()
    {
        gameManager.OnLevelStart -= RefreshSlots;
        gameManager.OnGameEnd -= HandleGameEnd;
        gameManager.OnLevelStop -= HandleLevelStop;
        HandleLevelStop();
    }

    private void HandleGameEnd(bool win) => HandleLevelStop();
    private void HandleLevelStop()
    {
        levelSession++;
        DOTween.Kill(this);
        CancelWaiting();
        EndTutorial();
    }

    // ================= Giao diện =================

    // Mỗi level mới: kiểm tra mở khoá, tặng lượt miễn phí, cập nhật hình.
    // Booster vừa mở khoá lần đầu: tặng 2 lượt + hiện màn hình "Booster mới" rồi hướng dẫn dùng ngay trong level này
    private void RefreshSlots()
    {
        HandleLevelStop();
        int level = levelManager.CurrentLevelNumber;
        BoosterSlot toPractice = null;
        bool granted = false;
        foreach (BoosterSlot slot in slots)
        {
            bool unlocked = level >= slot.unlockLevel;
            if (unlocked && PlayerPrefs.GetInt("BoosterGiven_" + slot.type, 0) == 0)
            {
                PlayerPrefs.SetInt("BoosterGiven_" + slot.type, 1);
                SetCount(slot.type, GetCount(slot.type) + FreeUsesOnUnlock);
                granted = true;
            }
            else if (unlocked && !Practiced(slot) && GetCount(slot.type) < FreeUsesOnUnlock)
            {
                // Save cũ có thể đã đánh dấu nhận quà nhưng cấp thiếu lượt.
                SetCount(slot.type, FreeUsesOnUnlock);
                granted = true;
            }
            if (unlocked && slot.button != null && GetCount(slot.type) > 0 && !TutorialHandled(slot) &&
                (slot.type != BoosterType.Shuffle || GetShuffleBlocks().Count >= 2) &&
                (toPractice == null || slot.unlockLevel > toPractice.unlockLevel))
                toPractice = slot;
            UpdateSlotUI(slot);
        }
        if (granted) PlayerPrefs.Save();
        // Chờ màn mở đầu level (bàn + khối rơi) xong rồi mới hiện
        if (toPractice != null && !Level1Tutorial.NeedsIntro(level))
        {
            int session = levelSession;
            DOVirtual.DelayedCall(1.2f, () => ShowUnlockScreen(toPractice, session), false).SetTarget(this);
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
            slot.countText.text = count > 0 ? count.ToString() : "+";   // Hết lượt: hiện dấu + (bấm để mua)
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
        Transform buttonT = slot.button != null ? slot.button.transform : null;
        if (tutorial != null && slot != tutorial)   // Đang hướng dẫn: chỉ bấm được booster đang hướng dẫn
        {
            BoosterFeel.Deny(buttonT);
            Toast.Show("Finish the " + tutorial.type + " first!");
            return;
        }
        bool locked = levelManager.CurrentLevelNumber < slot.unlockLevel;
        if (locked)
        {
            BoosterFeel.Deny(buttonT);
            Toast.Show("Unlocks at Level " + slot.unlockLevel);
            return;
        }
        if (GetCount(slot.type) <= 0)
        {
            CancelWaiting();
            AskToBuy(slot);   // Hết lượt (dấu +): hỏi mua bằng xu
            return;
        }
        BoosterFeel.ButtonPress(buttonT);
        if (tutorial == slot) EndTutorialOverlay();   // Đã bấm đúng nút: gỡ lớp tối của UI

        switch (slot.type)
        {
            case BoosterType.Hourglass:
                gameManager.FreezeTime(hourglassSeconds);
                if (slot.icon != null) BoosterFeel.HourglassFlip(slot.icon.transform);
                Spend(slot);
                EndTutorial();
                break;

            case BoosterType.Shuffle:
                if (ShuffleBlocks()) { Spend(slot); Sfx.Play(SfxType.BoosterShuffle); }
                else BoosterFeel.Deny(buttonT);   // ShuffleBlocks đã hiện lý do
                EndTutorial();
                break;

            case BoosterType.Magnet:
            case BoosterType.Wand:
                // Bấm lần 1: bàn tối lại, chỉ sáng các mục tiêu. Bấm lại cùng nút để hủy.
                if (waiting == slot) CancelSelection();
                else StartWaiting(slot);
                break;
        }
    }

    // DragController gọi khi người chơi chạm bàn. Trả về true nếu lần chạm này dành cho booster (không kéo khối)
    public bool TryUseOnTap(Vector2 worldPos)
    {
        if (waiting == null)
        {
            if (tutorial == null) return false;
            var button = (RectTransform)tutorial.button.transform;
            Canvas canvas = button.GetComponentInParent<Canvas>().rootCanvas;
            Camera uiCamera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
            if (!RectTransformUtility.RectangleContainsScreenPoint(button, TutorialPaw.WorldToScreen(worldPos), uiCamera))
                EndTutorial();
            return true;
        }

        BlockInstance block = BlockAt(worldPos);
        DoorInstance door = doorManager.FindDoorAt(GridManager.instance.WorldToGrid(worldPos));
        bool hitBlock = block != null && IsOnBoard(block) && targetBlocks.Contains(block);
        bool hitDoor = waiting.type == BoosterType.Wand && door != null && targetDoors.Contains(door);

        // Chạm bên ngoài mục tiêu luôn hủy chọn, kể cả khi đang thử booster lần đầu.
        if (!hitBlock && !hitDoor)
        {
            CancelSelection();
            return true;
        }

        BoosterSlot slot = waiting;
        CancelSelection();   // Gỡ lớp tối và bàn chân trước khi chạy hiệu ứng
        bool used = slot.type == BoosterType.Magnet ? UseMagnet(block) : (hitBlock ? UseWand(block) : UseWandOnDoor(door));
        if (used) Spend(slot);
        return true;
    }

    private void StartWaiting(BoosterSlot slot)
    {
        CancelWaiting();

        // Tìm mục tiêu dùng được
        targetBlocks.Clear();
        targetDoors.Clear();
        foreach (BlockInstance b in FindObjectsByType<BlockInstance>(FindObjectsSortMode.None))
        {
            if (!IsOnBoard(b)) continue;
            BlockMechanic m = b.GetComponent<BlockMechanic>();
            bool ok = slot.type == BoosterType.Magnet
                ? (m == null || m.CanMove) && FindDoorFor(b) != null
                : m != null && m.HasRemovable;
            if (ok) targetBlocks.Add(b);
        }
        if (slot.type == BoosterType.Wand)
        {
            foreach (DoorInstance d in doorManager.Doors)
            {
                DoorMechanic dm = d.GetComponent<DoorMechanic>();
                if (dm != null && dm.IsFrozen) targetDoors.Add(d);
            }
        }
        if (targetBlocks.Count == 0 && targetDoors.Count == 0)
        {
            BoosterFeel.Deny(slot.button != null ? slot.button.transform : null);
            Toast.Show(slot.type == BoosterType.Wand ? "Nothing to dispel here!" : "No block can reach a door!");
            EndTutorial();
            return;
        }

        waiting = slot;
        if (slot.icon != null) slot.icon.color = waitingColor;
        BoosterTargeting.Begin(targetBlocks, targetDoors);
        Sfx.Play(SfxType.BoosterSelect);
        // Đang hướng dẫn: chân mèo chỉ vào khối đầu tiên chọn được
        if (tutorial != null)
        {
            Vector3 aim = targetBlocks.Count > 0 ? targetBlocks[0].transform.position : targetDoors[0].transform.position;
            Renderer mesh = targetBlocks.Count > 0 ? MechanicVisual.FindBlockMesh(targetBlocks[0]) : null;
            if (mesh != null) aim = mesh.bounds.center;
            TutorialPaw.TapAt(TutorialPaw.WorldToScreen(aim));
        }
        targetHint = Toast.Show(slot.type == BoosterType.Wand
            ? "Tap a glowing target.\nTap outside to cancel."
            : "Tap a glowing block.\nTap outside to cancel.");
    }

    private void CancelSelection()
    {
        CancelWaiting();
        EndTutorial();
    }

    private void CancelWaiting()
    {
        if (waiting != null) UpdateSlotUI(waiting);
        waiting = null;
        BoosterTargeting.End();
        ClearTargetHint();
    }

    private void ClearTargetHint()
    {
        Toast.Dismiss(targetHint);
        targetHint = null;
    }

    private void Spend(BoosterSlot slot)
    {
        SetCount(slot.type, GetCount(slot.type) - 1);
        PlayerPrefs.SetInt("BoosterPracticed_" + slot.type, 1);
        PlayerPrefs.Save();
        UpdateSlotUI(slot);
        BoosterFeel.CountBounce(slot.countText);
    }

    private static int GetCount(BoosterType type) => PlayerPrefs.GetInt("Booster_" + type, 0);
    private static bool Practiced(BoosterSlot slot) => PlayerPrefs.GetInt("BoosterPracticed_" + slot.type) != 0;
    private static bool TutorialHandled(BoosterSlot slot) =>
        Practiced(slot) || PlayerPrefs.GetInt("BoosterTutorialSkipped_" + slot.type) != 0;
    private static void SetCount(BoosterType type, int value) => PlayerPrefs.SetInt("Booster_" + type, Mathf.Max(0, value));

    // Khối còn trên bàn (không đang bị ăn)
    private static bool IsOnBoard(BlockInstance b)
    {
        Collider2D col = b.GetComponentInChildren<Collider2D>();
        return b.gameObject.activeInHierarchy && (col == null || col.enabled);
    }

    // ================= Mua bằng xu =================

    private void AskToBuy(BoosterSlot slot)
    {
        int price = Wallet.Price(slot.type);
        MiniPopup.Show("Out of " + slot.type + "!", slot.openSprite,
            "Buy 1 for " + price + " coins?\n(You have " + Wallet.Coins + ")",
            "Buy", () =>
            {
                if (!Wallet.Spend(price))
                {
                    Toast.Show("Not enough coins!");
                    return;
                }
                SetCount(slot.type, GetCount(slot.type) + 1);
                Sfx.Play(SfxType.Buy);
                UpdateSlotUI(slot);
                BoosterFeel.CountBounce(slot.countText);
                Toast.Show("+1 " + slot.type + "  (-" + price + " coins)");
            },
            "No");
    }

    // ================= Booster mới + hướng dẫn =================

    private static string Describe(BoosterType type)
    {
        switch (type)
        {
            case BoosterType.Hourglass: return "Freezes the timer for a few seconds.";
            case BoosterType.Magnet: return "Pulls a block straight into its door.";
            case BoosterType.Shuffle: return "Shuffles every movable block.";
            default: return "Dispels ice, locks, arrows and layers.";
        }
    }

    private void ShowUnlockScreen(BoosterSlot slot, int session)
    {
        if (!gameManager.IsPlaying) return;
        // Xếp hàng sau popup giới thiệu mechanic (nếu có)
        MiniPopup.Enqueue(() =>
        {
            if (session != levelSession || !gameManager.IsPlaying || TutorialHandled(slot)) return;
            Sfx.PlayDelayed(SfxType.NewBooster, Vector2.zero, 0.15f);
            MiniPopup.Show("New Booster!", slot.openSprite,
                slot.type + "\n" + Describe(slot.type),
                "Try it!", () =>
                {
                    if (session == levelSession) StartTutorial(slot);
                }, "Later", () =>
                {
                    PlayerPrefs.SetInt("BoosterTutorialSkipped_" + slot.type, 1);
                    PlayerPrefs.Save();
                });
        });
    }

    // Phủ tối UI, chỉ nút booster này sáng + nhấp nháy, bắt người chơi bấm nó
    private void StartTutorial(BoosterSlot slot)
    {
        if (!gameManager.IsPlaying || slot.button == null || TutorialHandled(slot) || GetCount(slot.type) == 0) return;
        tutorial = slot;

        RectTransform canvas = Toast.Canvas;
        if (canvas != null)
        {
            var dim = new GameObject("BoosterTutorialDim", typeof(RectTransform), typeof(Image));
            var r = (RectTransform)dim.transform;
            r.SetParent(canvas, false);
            r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one;
            r.offsetMin = r.offsetMax = Vector2.zero;
            r.SetAsLastSibling();
            dim.GetComponent<Image>().color = new Color(0.04f, 0.02f, 0.1f, 0.6f);   // Chặn bấm mọi nút khác
            tutorialDim = dim;
        }

        // Nút booster nổi lên trên lớp tối: gắn Canvas riêng có thứ tự vẽ cao + GraphicRaycaster để vẫn bấm được
        GameObject b = slot.button.gameObject;
        raisedCanvas = b.GetComponent<Canvas>();
        createdCanvas = raisedCanvas == null;
        if (createdCanvas)
        {
            raisedCanvas = b.AddComponent<Canvas>();
            b.AddComponent<UnityEngine.UI.GraphicRaycaster>();
        }
        raisedCanvas.overrideSorting = true;
        raisedCanvas.sortingOrder = 500;
        Transform t = b.transform;
        tutorialScale = t.localScale;
        t.DOScale(t.localScale * 1.12f, 0.45f).SetLoops(-1, LoopType.Yoyo).SetEase(DG.Tweening.Ease.InOutSine).SetId("BoosterTutorialPulse");

        TutorialPaw.TapAt(TutorialPaw.UIToScreen((RectTransform)slot.button.transform));   // Chân mèo chỉ vào nút
        targetHint = Toast.Show("Tap the " + slot.type + "!", 3f);
    }

    // Gỡ lớp tối UI (vẫn giữ trạng thái hướng dẫn cho tới khi dùng xong Magnet/Wand)
    private void EndTutorialOverlay()
    {
        if (tutorialDim == null && raisedCanvas == null) return;
        ClearTargetHint();
        TutorialPaw.Hide();
        if (tutorialDim != null) Destroy(tutorialDim);
        tutorialDim = null;
        if (raisedCanvas != null)
        {
            GameObject b = raisedCanvas.gameObject;
            DOTween.Kill("BoosterTutorialPulse");
            b.transform.localScale = tutorialScale;
            if (createdCanvas)
            {
                DestroyImmediate(b.GetComponent<UnityEngine.UI.GraphicRaycaster>());   // Phải gỡ trước Canvas
                DestroyImmediate(raisedCanvas);
            }
            else raisedCanvas.overrideSorting = false;
            raisedCanvas = null;
        }
    }

    private void EndTutorial()
    {
        if (tutorial != null && tutorialDim == null && raisedCanvas == null) TutorialPaw.Hide();
        EndTutorialOverlay();
        tutorial = null;
    }

    // ================= Magnet =================

    // Khối được chọn bị nam châm hút: rung lên, bay vèo vào cửa cùng màu vừa với nó (bỏ qua vật cản)
    private bool UseMagnet(BlockInstance block)
    {
        if (block == null) return false;
        BlockMechanic mechanic = block.GetComponent<BlockMechanic>();
        if (mechanic != null && !mechanic.CanMove) return false;
        DoorInstance door = FindDoorFor(block);
        if (door == null) return false;

        Transform cat = door.transform.Find("Cat");
        Vector3 doorPos = cat != null ? cat.position : door.transform.position;

        // Khối Layer: chỉ lớp ngoài bị hút vào cửa, khối ở lại => không bay, chỉ có vệt hút
        if (mechanic != null && mechanic.HasLayer)
        {
            BoosterFeel.MagnetBeam(block.transform.position, doorPos, Cell, FxSorting(block));
            MechanicManager.Instance.ExitBlock(block, door);
            return true;
        }

        // Rời bàn ngay (trả ô) + tắt va chạm để không ai kéo được khối đang bay
        GridManager.instance.UnregisterOccupiedCell(block.ID, block.GetOccupiedCells());
        foreach (Collider2D c in block.GetComponentsInChildren<Collider2D>()) c.enabled = false;

        // Bay sao cho tâm khối tới sát cửa
        Vector3 center = block.transform.TransformPoint(MechanicVisual.CenterCellPosition(block));
        Vector3 to = block.transform.position + (doorPos - center);
        BoosterFeel.MagnetBeam(center, doorPos, Cell, FxSorting(block));
        BoosterFeel.MagnetTrail(block.transform, Cell, FxSorting(block));
        if (block.Feel != null) block.Feel.FlyTo(to, 0.4f, () => MechanicManager.Instance.ExitBlock(block, door));
        else MechanicManager.Instance.ExitBlock(block, door);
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

    // Đũa phép: sao xoáy vào khối, tới nơi thì xoá hết cơ chế (băng, khoá, trục, lớp) + "bụp"
    private bool UseWand(BlockInstance block)
    {
        BlockMechanic mechanic = block != null ? block.GetComponent<BlockMechanic>() : null;
        if (mechanic == null || !mechanic.HasRemovable) return false;
        BlockFeel feel = block.Feel;
        BoosterFeel.WandSpiral(block.transform.TransformPoint(MechanicVisual.CenterCellPosition(block)), Cell, FxSorting(block), () =>
        {
            if (mechanic == null) return;
            mechanic.RemoveMechanics();
            if (feel != null) feel.Pop();
        });
        return true;
    }

    // Chạm cửa băng: phá băng cửa
    private bool UseWandOnDoor(DoorInstance door)
    {
        DoorMechanic doorMechanic = door != null ? door.GetComponent<DoorMechanic>() : null;
        if (doorMechanic == null || !doorMechanic.IsFrozen) return false;
        Transform doorT = door.transform;
        BoosterFeel.WandSpiral(doorT.position, Cell, 200, () =>
        {
            if (doorMechanic == null) return;
            doorMechanic.RemoveIce();
            doorT.DOPunchScale(Vector3.one * 0.2f, 0.3f, 6, 0.5f);
        });
        return true;
    }

    // ================= Shuffle =================

    private static List<BlockInstance> GetShuffleBlocks()
    {
        var blocks = new List<BlockInstance>();
        foreach (BlockInstance b in FindObjectsByType<BlockInstance>(FindObjectsSortMode.None))
        {
            BlockMechanic m = b.GetComponent<BlockMechanic>();
            if (IsOnBoard(b) && (m == null || m.CanMove)) blocks.Add(b);
        }
        return blocks;
    }

    private bool ShuffleBlocks()
    {
        List<BlockInstance> blocks = GetShuffleBlocks();
        if (blocks.Count < 2) { Toast.Show("Need 2 movable blocks to shuffle!"); return false; }

        var occupied = new HashSet<Vector2Int>(GridManager.instance.ValidCells);
        occupied.RemoveWhere(cell => !GridManager.instance.IsOccupied(cell));
        // Search on a copy so failed attempts never change the live board.
        foreach (BlockInstance b in blocks)
            occupied.ExceptWith(b.GetOccupiedCells());

        var placement = new Dictionary<BlockInstance, Vector2Int>();
        const int attempts = 12;
        for (int attempt = 0; attempt < attempts; attempt++)
        {
            placement.Clear();
            var used = new HashSet<Vector2Int>(occupied);
            Shuffle(blocks);
            blocks.Sort((a, b) => b.Shape.Count.CompareTo(a.Shape.Count));
            bool moved = false;
            foreach (BlockInstance b in blocks)
            {
                List<Vector2Int> spots = FreeSpots(b, used);
                if (spots.Count == 0) break;
                Vector2Int spot = spots[UnityEngine.Random.Range(0, spots.Count)];
                placement.Add(b, spot);
                used.UnionWith(b.GetOccupiedCells(spot));
                moved |= spot != b.Pos;
            }
            if (placement.Count != blocks.Count || !moved) continue;

            foreach (BlockInstance b in blocks)
                GridManager.instance.UnregisterOccupiedCell(b.ID, b.GetOccupiedCells());
            foreach (BlockInstance b in blocks)
                GridManager.instance.RegisterOccupiedCell(b.ID, b.GetOccupiedCells(placement[b]));
            foreach (BlockInstance b in blocks)
            {
                b.SetGridPos(placement[b]);
                b.MoveBlock(GridManager.instance.GridToWorld(b.Pos));
                if (b.Feel != null) b.Feel.ShuffleHop();
            }
            return true;
        }
        Toast.Show("No room to shuffle!");
        return false;
    }

    // Các vị trí đặt được khối b: mọi ô của khối nằm trong bàn và đang trống
    private static List<Vector2Int> FreeSpots(BlockInstance b, HashSet<Vector2Int> occupied)
    {
        var spots = new List<Vector2Int>();
        foreach (Vector2Int origin in GridManager.instance.ValidCells)
        {
            bool ok = true;
            foreach (Vector2Int c in b.GetOccupiedCells(origin))
            {
                if (!GridManager.instance.IsInsideTheBoard(c) || occupied.Contains(c)) { ok = false; break; }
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

    // Kích thước 1 ô (world) cho hiệu ứng
    private static float Cell => GridManager.instance.cellDistance.x;

    // Hiệu ứng vẽ trên khối
    private static int FxSorting(BlockInstance block)
    {
        SpriteRenderer sr = block.GetComponentInChildren<SpriteRenderer>();
        return sr != null ? sr.sortingOrder + 60 : 200;
    }

    // Khối nằm dưới điểm chạm (null nếu không có)
    private static BlockInstance BlockAt(Vector2 worldPos)
    {
        Collider2D hit = Physics2D.OverlapPoint(worldPos);
        return hit != null ? hit.GetComponentInParent<BlockInstance>() : null;
    }
}
