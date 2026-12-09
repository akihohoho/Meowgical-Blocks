using System.Collections.Generic;
using TMPro;
using UnityEngine;

// Cơ chế của 1 khối (gắn tự động lúc spawn, đọc từ BlockPlacement):
//  - Arrow : chỉ trượt theo 1 trục
//  - Magic : chỉ thoát qua cửa phép
//  - Layer : có 2 lớp màu. Màu lộ nhiều nhất (phần to ở giữa) là màu HIỆN TẠI, viền mỏng bên dưới là lớp sau.
//            Lớp hiện tại thoát qua cửa cùng màu thì khối ở lại với màu lớp sau
//  - Ice   : đóng băng, cần thêm N lần khối khác thoát mới kéo được
//  - Key   : khối chìa (mã = màu chìa), thoát ra thì góp 1 chìa cho ổ khoá cùng mã
//  - Lock  : khối bị khoá, cần ĐỦ số khối chìa cùng mã thoát ra (hiện "0/2") mới kéo được
// Lớp này chỉ giữ trạng thái + vẽ huy hiệu. Việc đếm số lần thoát, chìa đã lấy nằm ở MechanicManager.
public class BlockMechanic : MonoBehaviour
{
    private BlockInstance block;

    private MoveAxis arrowAxis;
    private bool isMagic;
    private bool hasLayer;
    private ColorType innerColor;
    private int startIce;      // Số lần thoát cần để tan băng (tính từ đầu level)
    private int iceLeft;       // Còn bao nhiêu lần nữa
    private int keyId;         // Mã chìa (0 = không phải chìa)
    private int lockId;        // Mã khoá (0 = không khoá / đã mở)

    // Hình hiển thị (tạo 1 lần lúc Setup, sau đó chỉ bật/tắt)
    private GameObject layerTop;        // Layer: phần màu hiện tại (to) nằm đè lên viền màu lớp sau
    private GameObject iceOverlay;
    private GameObject icePaw;
    private GameObject iceBadge;
    private TextMeshPro iceText;
    private GameObject lockBadge;
    private TextMeshPro lockText;       // "1/2": số chìa đã có / cần
    private readonly List<GameObject> ribbons = new List<GameObject>();   // Dải ruy băng màu khoá quấn quanh khối
    private int keysNeeded = 1;         // Cần bao nhiêu chìa (= số khối chìa cùng mã trong level)
    private int keysGot;

    public MoveAxis ArrowAxis => arrowAxis;
    public bool IsMagic => isMagic;
    public bool HasLayer => hasLayer;
    public int KeyId => keyId;
    public int KeysNeeded => keysNeeded;
    public bool IsFrozen => iceLeft > 0;
    public bool IsLocked => lockId > 0;

    // Kéo được khi không đóng băng và không bị khoá
    public bool CanMove => !IsFrozen && !IsLocked;

    // Booster Wand có gì để xoá không (băng, khoá, trục, lớp)
    public bool HasRemovable => IsFrozen || IsLocked || arrowAxis != MoveAxis.Free || hasLayer;

    // Đọc cơ chế từ dữ liệu level rồi vẽ huy hiệu. Gọi ngay sau BlockInstance.Initialize
    public void Setup(BlockPlacement data)
    {
        block = GetComponent<BlockInstance>();
        arrowAxis = data.arrowAxis;
        isMagic = data.isMagic;
        hasLayer = data.hasLayer;
        innerColor = data.innerColor;
        startIce = data.iceCount;
        iceLeft = data.iceCount;
        keyId = data.keyId;
        lockId = data.lockId;

        CreateVisuals();
        UpdateVisuals();
    }

    // Start chạy sau khi MỌI khối của level đã Setup xong => đếm được số khối chìa cùng mã
    private void Start()
    {
        if (lockId <= 0) return;
        int keys = 0;
        foreach (BlockMechanic m in FindObjectsByType<BlockMechanic>(FindObjectsSortMode.None))
        {
            if (m.keyId == lockId) keys++;
        }
        keysNeeded = Mathf.Max(1, keys);
        UpdateVisuals();
    }

    // MechanicManager gọi mỗi khi có khối thoát: cập nhật băng và khoá
    public void Refresh(int exitCount, Dictionary<int, int> keysCollected)
    {
        int oldIce = iceLeft;
        int oldKeys = keysGot;
        bool wasLocked = IsLocked;
        iceLeft = Mathf.Max(0, startIce - exitCount);
        if (lockId > 0)
        {
            keysCollected.TryGetValue(lockId, out keysGot);
            if (keysGot >= keysNeeded) lockId = 0;   // Đủ chìa cùng mã => mở khoá
        }

        // [HIỆU ỨNG] Băng giảm / tan, khoá mở (chạy trước UpdateVisuals vì hiệu ứng tự tắt hình khi xong)
        float cell = block.CellSize * block.CellDistance.x;
        int order = SortingOrder();
        Vector3 center = transform.TransformPoint(MechanicVisual.CenterCellPosition(block));
        bool iceBreaking = oldIce > 0 && iceLeft == 0;
        if (iceLeft < oldIce)
        {
            Renderer mesh = MechanicVisual.FindBlockMesh(block);
            int sortingLayer = mesh != null ? mesh.sortingLayerID : 0;
            if (iceBreaking) MechanicFeel.IceBreak(center, cell, order, sortingLayer);
            else MechanicFeel.IceTick(iceText != null ? iceText.transform : null, center, cell, order, sortingLayer);
        }
        bool unlocking = wasLocked && !IsLocked;
        if (unlocking) MechanicFeel.Unlock(lockBadge, ribbons, 0.5f, cell, order);   // Chờ chìa bay tới (0.5s)
        // Chỉ "tách" khi đúng chìa của khoá này vừa bay tới (số chìa tăng). Khối khác thoát thì khoá đứng yên
        else if (wasLocked && keysGot > oldKeys && lockText != null)
            MechanicFeel.LockTick(lockBadge != null ? lockBadge.transform : null, 0.5f);

        UpdateVisuals(unlocking);
    }

    // Vị trí ổ khoá (chìa bay tới đây)
    public Vector3 LockWorldPosition => transform.TransformPoint(MechanicVisual.CenterCellPosition(block));
    public int LockId => lockId;

    // Màu của mã khoá/chìa: mã 1 hồng, 2 xanh dương, 3 xanh lá, 4 tím, 5 cam
    public static Color KeyColor(int id)
    {
        switch ((id - 1) % 5)
        {
            case 0: return new Color32(0xFF, 0x5E, 0x86, 255);
            case 1: return new Color32(0x3D, 0x8B, 0xFF, 255);
            case 2: return new Color32(0x2F, 0xC2, 0x76, 255);
            case 3: return new Color32(0x9B, 0x6B, 0xFF, 255);
            default: return new Color32(0xFF, 0x8A, 0x2B, 255);
        }
    }

    // Kéo sai trục: huy hiệu lắc
    public void WiggleAxis() => MechanicFeel.AxisWiggle(transform.Find("Mech_Arrow"));

    // Chạm vào khối đang khoá / đóng băng: khối nảy một nhịp rồi rung tại chỗ, ổ khoá (hoặc số băng) lắc,
    // kèm tiếng "không được" => người chơi biết khối này chưa kéo được
    public void DenyTap()
    {
        if (block.Feel != null) { block.Feel.Pop(); block.Feel.Shake(); }
        GameObject badge = IsLocked ? lockBadge : iceBadge;
        if (badge != null && badge.activeInHierarchy) MechanicFeel.AxisWiggle(badge.transform);
        Sfx.Play(SfxType.LockedTap, transform.position);
    }

    private int SortingOrder()
    {
        Renderer r = MechanicVisual.FindBlockMesh(block);
        return r != null ? r.sortingOrder : 2;
    }

    // Layer: lớp ngoài vừa thoát qua cửa => khối đổi sang màu lớp trong, thành khối thường.
    // door: cửa ăn lớp ngoài (để "vỏ" màu lớp ngoài bay vào miệng mèo)
    public void PeelLayer(DoorInstance door = null)
    {
        float pitch = block.CellSize * block.CellDistance.x;
        int order = SortingOrder();
        Sprite shell = BlockArt.Get(block.Shape, block.ColorType, pitch);   // Vỏ = cả khối màu lớp ngoài
        MechanicFeel.LayerShellEat(shell, transform, door, order + 5);
        MechanicFeel.LayerPeel(transform, BlockArt.Base(block.ColorType), pitch, order);
        hasLayer = false;
        block.Recolor(innerColor);
        if (layerTop != null) layerTop.SetActive(false);
    }

    // Booster Wand: xoá hết cơ chế cản người chơi (băng, khoá, mũi tên, lớp). Trả về true nếu có gì để xoá
    public bool RemoveMechanics()
    {
        bool changed = IsFrozen || IsLocked || arrowAxis != MoveAxis.Free || hasLayer;
        if (IsFrozen)
        {
            Renderer mesh = MechanicVisual.FindBlockMesh(block);
            MechanicFeel.IceBreak(LockWorldPosition, block.CellSize * block.CellDistance.x,
                SortingOrder(), mesh != null ? mesh.sortingLayerID : 0);
        }
        startIce = 0;
        iceLeft = 0;
        lockId = 0;
        arrowAxis = MoveAxis.Free;
        if (hasLayer)
        {
            hasLayer = false;                         // Giữ màu đang thấy (màu hiện tại), bỏ viền lớp sau
            if (layerTop != null) layerTop.SetActive(false);
            block.Recolor(block.ColorType);
        }
        Transform arrow = transform.Find("Mech_Arrow");
        if (arrow != null) arrow.gameObject.SetActive(false);
        UpdateVisuals();
        return changed;
    }

    // ---------------- Hình ----------------

    private void CreateVisuals()
    {
        Renderer blockMesh = MechanicVisual.FindBlockMesh(block);
        int order = blockMesh != null ? blockMesh.sortingOrder : 2;
        Vector3 center = MechanicVisual.CenterCellPosition(block);
        float badgeSize = block.CellSize * 0.55f;

        // Layer (Figma "Bóc lớp"): hình khối gốc vẽ bằng màu LỚP SAU (chỉ lộ ra thành viền mỏng),
        // phần to ở giữa là màu HIỆN TẠI = màu phải đưa vào cửa
        if (hasLayer)
        {
            float pitch = block.CellSize * block.CellDistance.x;
            ((SpriteRenderer)blockMesh).sprite = BlockArt.Get(block.Shape, innerColor, pitch);
            layerTop = MechanicVisual.AddArtOverlay(block, "Mech_LayerTop", block.ColorType, 0.14f, order + 1);   // Viền lớp sau dày cho dễ thấy
            Transform paw = transform.Find("Paw");
            if (paw != null) paw.GetComponent<SpriteRenderer>().sortingOrder = order + 2;   // Dấu chân nằm trên cùng
        }

        // Các huy hiệu cố định (không đổi trong lúc chơi): xếp hàng ngang quanh tâm khối
        var badges = new List<(Sprite sprite, float angle)>();
        if (isMagic) badges.Add((BlockSkin.Get("Mech_Magic"), 0f));
        if (keyId > 0) badges.Add((BlockSkin.Get("Mech_Key"), 0f));
        if (isMagic) gameObject.AddComponent<MagicGlitter>().Init(block, order);   // Ánh kim tuyến lấp lánh
        for (int i = 0; i < badges.Count; i++)
        {
            if (badges[i].sprite == null) continue;
            Vector3 pos = center + Vector3.right * (i - (badges.Count - 1) * 0.5f) * badgeSize * 1.05f;
            string name = badges[i].sprite.name.StartsWith("Mech_Arrow") ? "Mech_Arrow" : "Mech_Badge" + i;
            MechanicVisual.AddSprite(transform, name, badges[i].sprite, pos, badgeSize, order + 4, badges[i].angle);

            // Chìa (Figma): nền tròn màu kem, viền màu mã chìa
            if (keyId > 0 && badges[i].sprite.name.StartsWith("Mech_Key"))
            {
                MechanicVisual.AddSprite(transform, "Mech_KeyRing", MechanicVisual.Circle, pos, badgeSize * 1.3f, order + 2).color = KeyColor(keyId);
                MechanicVisual.AddSprite(transform, "Mech_KeyBg", MechanicVisual.Circle, pos, badgeSize * 1.12f, order + 3).color = new Color32(0xFF, 0xF6, 0xE0, 255);
            }
        }
        // Khối 1 trục: huy hiệu "Axis Badge" của Figma (2 tai mèo + sao), 0.85 ô, nằm giữa 1 ô theo IconCenter.
        // Có sẵn 2 bản dọc/ngang nên không cần xoay
        if (arrowAxis != MoveAxis.Free)
        {
            string axisName = arrowAxis == MoveAxis.Vertical ? "Mech_Axis_Vertical" : "Mech_Axis_Horizontal";
            float pitch = block.CellSize * block.CellDistance.x;
            MechanicVisual.AddSprite(transform, "Mech_Arrow", BlockSkin.Get(axisName), center, pitch * 0.85f, order + 4);
        }
        if (badges.Count > 0 || arrowAxis != MoveAxis.Free) HidePaw();

        // Lock (Figma): ruy băng màu mã khoá quấn chữ thập qua khối + ổ khoá vàng ghi "0/2". Mở khoá thì ẩn
        if (lockId > 0)
        {
            CreateRibbons(center, order + 5);
            SpriteRenderer padlock = MechanicVisual.AddSprite(transform, "Mech_Lock", BlockSkin.Get("Mech_Lock"), center, badgeSize * 1.25f, order + 8);   // Trên ruy băng (+5, +6) để không bị che
            lockBadge = padlock.gameObject;
            // Chữ "0/2" nằm trên thân ổ khoá (con của ổ khoá để bay/ẩn cùng)
            lockText = MechanicVisual.AddNumber(lockBadge.transform, "Mech_LockText", Vector3.zero, badgeSize * 0.32f, new Color32(0x8A, 0x5A, 0x00, 255), order + 9);
            lockText.transform.localPosition = new Vector3(0f, -0.17f * padlock.sprite.bounds.size.y, 0f);
            lockText.transform.localScale = Vector3.one / lockBadge.transform.localScale.x;
            HidePaw();
        }

        // Ice (Figma): cả khối thành khối băng xanh nhạt, mặt kính có vệt sáng chéo, viền xanh
        //   + huy hiệu tròn trắng viền xanh ghi số lần thoát còn thiếu
        if (startIce > 0)
        {
            iceOverlay = MechanicVisual.AddIceOverlay(block, "Mech_Ice", order + 5);
            float pitchX = block.CellSize * block.CellDistance.x;
            float pitchY = block.CellSize * block.CellDistance.y;
            Vector3 countPosition = center + Vector3.up * (pitchY * 0.10f);
            iceBadge = MechanicVisual.AddSprite(transform, "Mech_IceBadge", MechanicVisual.Circle, countPosition, badgeSize, order + 6).gameObject;
            iceBadge.GetComponent<SpriteRenderer>().color = MechanicVisual.IceTextColor;
            MechanicVisual.AddSprite(iceBadge.transform, "Fill", MechanicVisual.Circle, Vector3.zero, MechanicVisual.Circle.bounds.size.x * 0.82f, order + 6)
                .sortingOrder = order + 7;
            iceText = MechanicVisual.AddNumber(transform, "Mech_IceText", countPosition, badgeSize * 0.6f, MechanicVisual.IceTextColor, order + 8);
            icePaw = MechanicVisual.AddSprite(transform, "Mech_IcePaw", BlockArt.Paw(ColorType.LightBlue),
                center + Vector3.down * (pitchY * 0.30f), pitchX * 0.27f, order + 6).gameObject;
        }
    }

    // Bật/tắt hình theo trạng thái hiện tại
    private void UpdateVisuals(bool unlocking = false)
    {
        bool frozen = IsFrozen;
        if (iceOverlay != null) iceOverlay.SetActive(frozen);
        if (icePaw != null) icePaw.SetActive(frozen);
        if (iceBadge != null) iceBadge.SetActive(frozen);
        if (iceText != null) iceText.gameObject.SetActive(frozen);
        if (iceText != null) iceText.text = iceLeft.ToString();
        if (lockBadge != null && !unlocking)
        {
            lockBadge.SetActive(IsLocked);
            foreach (GameObject r in ribbons) r.SetActive(IsLocked);
        }
        if (lockText != null) lockText.text = Mathf.Min(keysGot, keysNeeded) + "/" + keysNeeded;
    }

    // 2 dải ruy băng (ngang + dọc) chạy qua ô giữa, chỉ dài trong phạm vi các ô liền nhau của khối
    private void CreateRibbons(Vector3 center, int order)
    {
        float pitchX = block.CellSize * block.CellDistance.x, pitchY = block.CellSize * block.CellDistance.y;
        Vector2 icon = BlockArt.IconCenter(block.Shape);
        Vector2Int mid = new Vector2Int(Mathf.RoundToInt(icon.x), Mathf.RoundToInt(icon.y));
        var set = new HashSet<Vector2Int>(block.Shape);
        float width = pitchX * 0.16f;
        float inset = BlockArt.Gap * 0.5f * pitchX;
        Color color = KeyColor(lockId);
        Color dark = Color.Lerp(color, Color.black, 0.25f);

        for (int axis = 0; axis < 2; axis++)
        {
            Vector2Int dir = axis == 0 ? Vector2Int.right : Vector2Int.up;
            int lo = 0, hi = 0;
            while (set.Contains(mid + dir * (lo - 1))) lo--;
            while (set.Contains(mid + dir * (hi + 1))) hi++;
            float pitch = axis == 0 ? pitchX : pitchY;
            float length = (hi - lo + 1) * pitch - inset * 2f;
            float offset = (lo + hi) * 0.5f * pitch;
            Vector3 pos = axis == 0 ? new Vector3(icon.x * pitchX + offset, icon.y * pitchY, 0f) : new Vector3(icon.x * pitchX, icon.y * pitchY + offset, 0f);
            if (axis == 0) pos.x = mid.x * pitchX + offset; else pos.y = mid.y * pitchY + offset;

            // Viền đậm + lõi sáng
            ribbons.Add(MakeBar("Mech_Ribbon" + axis, pos, axis == 0, length, width, dark, order));
            ribbons.Add(MakeBar("Mech_RibbonCore" + axis, pos, axis == 0, length, width * 0.6f, color, order + 1));
        }
    }

    private GameObject MakeBar(string name, Vector3 pos, bool horizontal, float length, float width, Color color, int order)
    {
        SpriteRenderer sr = MechanicVisual.AddSprite(transform, name, MechanicVisual.Square, pos, 1f, order);
        sr.transform.localScale = horizontal ? new Vector3(length, width, 1f) : new Vector3(width, length, 1f);
        sr.color = color;
        return sr.gameObject;
    }

    private void HidePaw()
    {
        Transform paw = transform.Find("Paw");
        if (paw != null) paw.gameObject.SetActive(false);
    }
}
