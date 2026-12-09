using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;

// Quản lý cơ chế của cả level:
//  - Đếm số lần khối thoát (Ice tan dần theo số này)
//  - Nhớ các chìa đã lấy (Lock mở khi có chìa cùng mã)
//  - Xử lý 1 khối thoát qua cửa: khối thường/chìa thì biến mất, khối Layer thì bóc lớp ngoài và ở lại
// Gắn lên object "Manager" trong scene. Các script khác gọi qua MechanicManager.Instance
public class MechanicManager : MonoBehaviour
{
    public static MechanicManager Instance { get; private set; }

    [SerializeField] private GameManager gameManager;

    private int exitCount;                                     // Số lần khối thoát trong level này
    private readonly Dictionary<int, int> keysCollected = new Dictionary<int, int>(); // Mã chìa -> số khối chìa mã đó đã thoát

    private void Awake()
    {
        Instance = this;
        if (gameManager == null) gameManager = FindFirstObjectByType<GameManager>();
    }

    private void OnEnable() => gameManager.OnLevelStart += ResetLevel;
    private void OnDisable() => gameManager.OnLevelStart -= ResetLevel;

    // Level mới: xoá số đếm cũ
    private void ResetLevel()
    {
        // Chờ màn mở đầu (khối rơi xuống) xong rồi giới thiệu mechanic mới (trước popup booster mới 1 chút)
        DOTween.Kill(this);
        DOVirtual.DelayedCall(0.9f, () => { if (gameManager.IsPlaying) MechanicIntro.Check(); }).SetTarget(this);
        exitCount = 0;
        keysCollected.Clear();
    }

    // 1 khối vừa đi vào cửa (do người chơi kéo, hoặc do booster Magnet)
    public void ExitBlock(BlockInstance block, DoorInstance door = null)
    {
        BlockMechanic mechanic = block.GetComponent<BlockMechanic>();

        if (mechanic != null && mechanic.HasLayer)
        {
            // Layer: lớp ngoài đi qua cửa, khối ở lại bàn với màu lớp trong (không tính là ăn khối)
            mechanic.PeelLayer(door != null ? door : BlockEaterEffects.FindDoor(block));
        }
        else
        {
            // Khối thường / khối chìa: thu nhỏ rồi biến mất, xong sẽ báo OnBlockEaten cho GameManager
            if (mechanic != null && mechanic.KeyId > 0)
            {
                keysCollected.TryGetValue(mechanic.KeyId, out int got);
                keysCollected[mechanic.KeyId] = got + 1;
                FlyKeyToLocks(block, mechanic.KeyId);   // [HIỆU ỨNG] chìa bay vào ổ khoá
            }
            block.CancelLift();
            block.GetComponent<BlockEaterEffects>().Play(door);
        }

        exitCount++;
        RefreshAll();
    }

    // Chìa bay theo đường cong từ khối chìa tới mọi ổ khoá cùng mã
    private void FlyKeyToLocks(BlockInstance keyBlock, int keyId)
    {
        float cell = keyBlock.CellSize * keyBlock.CellDistance.x;
        foreach (BlockMechanic m in FindObjectsByType<BlockMechanic>(FindObjectsSortMode.None))
        {
            if (m.LockId != keyId) continue;
            MechanicFeel.KeyFly(BlockSkin.Get("Mech_Key"), keyBlock.transform.position, m.LockWorldPosition, cell, 50);
        }
    }

    // Cập nhật băng/khoá của mọi khối và cửa đang có trên bàn
    private void RefreshAll()
    {
        foreach (BlockMechanic m in FindObjectsByType<BlockMechanic>(FindObjectsSortMode.None))
        {
            m.Refresh(exitCount, keysCollected);
        }
        foreach (DoorMechanic d in FindObjectsByType<DoorMechanic>(FindObjectsSortMode.None))
        {
            d.Refresh(exitCount);
        }
    }
}
