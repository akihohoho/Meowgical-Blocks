using System.Collections.Generic;
using UnityEngine;

// Popup giới thiệu mechanic mới: lần đầu gặp 1 mechanic trong level thì hiện popup có hình + mô tả.
// Mỗi mechanic chỉ giới thiệu 1 lần (nhớ trong PlayerPrefs). Nhiều mechanic mới cùng lúc thì hiện lần lượt.
// MechanicManager gọi Check() mỗi khi vào level (sau khi khối và cửa đã sinh ra).
public static class MechanicIntro
{
    private enum Mechanic { Arrow, Ice, Magic, KeyLock, Layer }

    private const string Prefix = "MechanicSeen_";

    public static void Check()
    {
        // 1. Level này có những mechanic nào
        var found = new HashSet<Mechanic>();
        foreach (BlockMechanic m in Object.FindObjectsByType<BlockMechanic>(FindObjectsSortMode.None))
        {
            if (m.ArrowAxis != MoveAxis.Free) found.Add(Mechanic.Arrow);
            if (m.IsFrozen) found.Add(Mechanic.Ice);
            if (m.IsMagic) found.Add(Mechanic.Magic);
            if (m.KeyId > 0 || m.IsLocked) found.Add(Mechanic.KeyLock);
            if (m.HasLayer) found.Add(Mechanic.Layer);
        }
        foreach (DoorMechanic d in Object.FindObjectsByType<DoorMechanic>(FindObjectsSortMode.None))
        {
            if (d.IsFrozen) found.Add(Mechanic.Ice);
            if (d.IsMagic) found.Add(Mechanic.Magic);
        }

        // 2. Cái nào chưa giới thiệu thì xếp hàng hiện popup (theo thứ tự trong enum)
        foreach (Mechanic m in System.Enum.GetValues(typeof(Mechanic)))
        {
            if (!found.Contains(m) || PlayerPrefs.GetInt(Prefix + m, 0) == 1) continue;
            Mechanic mech = m;   // Biến riêng cho closure
            MiniPopup.Enqueue(() => Show(mech));
        }
    }

    // Xoá dấu "đã xem" (dùng cho Test Mode / chơi lại từ đầu)
    public static void ResetSeen()
    {
        foreach (Mechanic m in System.Enum.GetValues(typeof(Mechanic))) PlayerPrefs.DeleteKey(Prefix + m);
    }

    private static void Show(Mechanic m)
    {
        PlayerPrefs.SetInt(Prefix + m, 1);
        Describe(m, out string title, out string body, out Sprite icon, out Sprite overlay);
        MiniPopup.Show(title, icon, body, "Got it!", null, iconOverlay: overlay);
    }

    // Tiêu đề, mô tả và hình minh hoạ của từng mechanic
    private static void Describe(Mechanic m, out string title, out string body, out Sprite icon, out Sprite overlay)
    {
        // Khối vuông 2x2 làm hình minh hoạ
        var square = new List<Vector2Int> { new Vector2Int(0, 0), new Vector2Int(1, 0), new Vector2Int(0, 1), new Vector2Int(1, 1) };
        const float cell = 1f;
        overlay = null;

        switch (m)
        {
            case Mechanic.Arrow:
                title = "Arrow Block";
                body = "This block can only slide the way its arrows point.";
                icon = BlockSkin.Get("Mech_Axis_Horizontal");
                break;

            case Mechanic.Ice:
                title = "Frozen!";
                body = "Ice blocks and ice doors are stuck. Every block that exits melts 1 ice. At 0 they're free!";
                icon = BlockArt.Get(square, ColorType.Pink, cell);
                overlay = BlockArt.GetCustom(square, "Ice",
                    new Color32(0xF2, 0xFB, 0xFF, 0xF2), new Color32(0xC9, 0xE9, 0xFF, 0xEB), new Color32(0x4F, 0xA6, 0xE8, 0xFF),
                    cell, 0f, gloss: true);
                break;

            case Mechanic.Magic:
                title = "Magic Block";
                body = "Sparkly magic blocks only fit through sparkly magic doors.";
                icon = BlockSkin.Get("Mech_Magic");
                break;

            case Mechanic.KeyLock:
                title = "Key & Lock";
                body = "Locked blocks can't move. Send every key block of the same colour out through a door to unlock it.";
                icon = BlockSkin.Get("Mech_Lock");
                overlay = null;
                break;

            default:
                title = "Layer Block";
                body = "Two colours! Send it into the door of the big colour first, then the rim colour.";
                icon = BlockArt.Get(square, ColorType.Purple, cell);                 // Viền = màu lớp sau
                overlay = BlockArt.Get(square, ColorType.Pink, cell, 0.14f);         // Phần to = màu hiện tại
                break;
        }
    }
}
