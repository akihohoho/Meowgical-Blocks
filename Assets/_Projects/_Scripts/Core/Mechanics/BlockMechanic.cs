using System.Collections.Generic;
using TMPro;
using UnityEngine;

// Cơ chế của 1 khối (gắn tự động lúc spawn, đọc từ BlockPlacement):
//  - Arrow : chỉ trượt theo 1 trục
//  - Magic : chỉ thoát qua cửa phép
//  - Layer : có 2 lớp màu, lớp ngoài thoát thì khối ở lại với màu lớp trong
//  - Ice   : đóng băng, cần thêm N lần khối khác thoát mới kéo được
//  - Key   : khối chìa, thoát ra thì mở khoá các khối có cùng mã
//  - Lock  : khối bị khoá, chưa có chìa cùng mã thì không kéo được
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
    private GameObject layerInner;
    private GameObject iceOverlay;
    private GameObject iceBadge;
    private TextMeshPro iceText;
    private GameObject lockBadge;

    public MoveAxis ArrowAxis => arrowAxis;
    public bool IsMagic => isMagic;
    public bool HasLayer => hasLayer;
    public int KeyId => keyId;
    public bool IsFrozen => iceLeft > 0;
    public bool IsLocked => lockId > 0;

    // Kéo được khi không đóng băng và không bị khoá
    public bool CanMove => !IsFrozen && !IsLocked;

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

    // MechanicManager gọi mỗi khi có khối thoát: cập nhật băng và khoá
    public void Refresh(int exitCount, List<int> keysCollected)
    {
        iceLeft = Mathf.Max(0, startIce - exitCount);
        if (lockId > 0 && keysCollected.Contains(lockId)) lockId = 0;   // Đã có chìa cùng mã => mở khoá
        UpdateVisuals();
    }

    // Layer: lớp ngoài vừa thoát qua cửa => khối đổi sang màu lớp trong, thành khối thường
    public void PeelLayer()
    {
        hasLayer = false;
        block.Recolor(innerColor);
        if (layerInner != null) layerInner.SetActive(false);
    }

    // Booster Wand: xoá hết cơ chế cản người chơi (băng, khoá, mũi tên, lớp). Trả về true nếu có gì để xoá
    public bool RemoveMechanics()
    {
        bool changed = IsFrozen || IsLocked || arrowAxis != MoveAxis.Free || hasLayer;
        startIce = 0;
        iceLeft = 0;
        lockId = 0;
        arrowAxis = MoveAxis.Free;
        if (hasLayer)
        {
            hasLayer = false;                         // Giữ màu đang thấy, bỏ lớp trong
            if (layerInner != null) layerInner.SetActive(false);
        }
        Transform arrow = transform.Find("Mech_Arrow");
        if (arrow != null) arrow.gameObject.SetActive(false);
        UpdateVisuals();
        return changed;
    }

    // ---------------- Hình ----------------

    private void CreateVisuals()
    {
        MeshRenderer blockMesh = MechanicVisual.FindBlockMesh(block);
        int order = blockMesh != null ? blockMesh.sortingOrder : 2;
        Vector3 center = MechanicVisual.CenterCellPosition(block);
        float badgeSize = block.CellSize * 0.55f;

        // Layer: lớp trong (màu innerColor) nằm lọt trong khối, lộ viền màu lớp ngoài như Figma
        if (hasLayer)
        {
            layerInner = MechanicVisual.AddShapeOverlay(block, "Mech_LayerInner", BlockSkin.Block(innerColor), Color.white, 0.14f, order + 1);
            Transform paw = transform.Find("Paw");
            if (paw != null) paw.GetComponent<SpriteRenderer>().sortingOrder = order + 2;   // Dấu chân nằm trên lớp trong
        }

        // Các huy hiệu cố định (không đổi trong lúc chơi): xếp hàng ngang quanh tâm khối
        var badges = new List<(Sprite sprite, float angle)>();
        if (isMagic) badges.Add((BlockSkin.Get("Mech_Magic"), 0f));
        if (keyId > 0) badges.Add((BlockSkin.Get("Mech_Key"), 0f));
        if (arrowAxis != MoveAxis.Free) badges.Add((BlockSkin.Get("Mech_Arrow"), arrowAxis == MoveAxis.Vertical ? 90f : 0f));
        for (int i = 0; i < badges.Count; i++)
        {
            if (badges[i].sprite == null) continue;
            Vector3 pos = center + Vector3.right * (i - (badges.Count - 1) * 0.5f) * badgeSize * 1.05f;
            string name = badges[i].sprite.name.StartsWith("Mech_Arrow") ? "Mech_Arrow" : "Mech_Badge" + i;
            MechanicVisual.AddSprite(transform, name, badges[i].sprite, pos, badgeSize, order + 4, badges[i].angle);
        }
        if (badges.Count > 0) HidePaw();

        // Lock: ổ khoá ở giữa khối, mở khoá thì ẩn
        if (lockId > 0)
        {
            lockBadge = MechanicVisual.AddSprite(transform, "Mech_Lock", BlockSkin.Get("Mech_Lock"), center, badgeSize * 1.1f, order + 6).gameObject;
            HidePaw();
        }

        // Ice: phủ lớp băng lên toàn khối + vòng tròn ghi số lần thoát còn thiếu
        if (startIce > 0)
        {
            iceOverlay = MechanicVisual.AddShapeOverlay(block, "Mech_Ice", ProceduralSprites.RoundedRect, MechanicVisual.IceColor, 0.035f, order + 5);
            iceBadge = MechanicVisual.AddSprite(transform, "Mech_IceBadge", MechanicVisual.Circle, center, badgeSize, order + 6).gameObject;
            iceText = MechanicVisual.AddNumber(transform, "Mech_IceText", center, badgeSize * 0.6f, MechanicVisual.IceTextColor, order + 7);
        }
    }

    // Bật/tắt hình theo trạng thái hiện tại
    private void UpdateVisuals()
    {
        bool frozen = IsFrozen;
        if (iceOverlay != null) iceOverlay.SetActive(frozen);
        if (iceBadge != null) iceBadge.SetActive(frozen);
        if (iceText != null)
        {
            iceText.gameObject.SetActive(frozen);
            iceText.text = iceLeft.ToString();
        }
        if (lockBadge != null) lockBadge.SetActive(IsLocked);
    }

    private void HidePaw()
    {
        Transform paw = transform.Find("Paw");
        if (paw != null) paw.gameObject.SetActive(false);
    }
}
