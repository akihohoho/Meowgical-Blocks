using System.Collections.Generic;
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
    private readonly List<int> keysCollected = new List<int>(); // Mã các chìa đã thoát ra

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
        exitCount = 0;
        keysCollected.Clear();
    }

    // 1 khối vừa đi vào cửa (do người chơi kéo, hoặc do booster Magnet)
    public void ExitBlock(BlockInstance block)
    {
        BlockMechanic mechanic = block.GetComponent<BlockMechanic>();

        if (mechanic != null && mechanic.HasLayer)
        {
            // Layer: lớp ngoài đi qua cửa, khối ở lại bàn với màu lớp trong (không tính là ăn khối)
            mechanic.PeelLayer();
        }
        else
        {
            // Khối thường / khối chìa: thu nhỏ rồi biến mất, xong sẽ báo OnBlockEaten cho GameManager
            if (mechanic != null && mechanic.KeyId > 0) keysCollected.Add(mechanic.KeyId);
            block.CancelLift();
            block.HideOutline();
            block.GetComponent<BlockEaterEffects>().Play();
        }

        exitCount++;
        RefreshAll();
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
