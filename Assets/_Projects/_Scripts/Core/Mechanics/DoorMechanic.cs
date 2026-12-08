using System.Collections.Generic;
using TMPro;
using UnityEngine;

// Cơ chế của 1 cửa (gắn tự động lúc spawn, đọc từ DoorPlacement):
//  - Magic : cửa phép, khối phép chỉ thoát được qua cửa này
//  - Ice   : cửa đóng băng, cần N lần khối khác thoát mới mở
public class DoorMechanic : MonoBehaviour
{
    private bool isMagic;
    private int startIce;
    private int iceLeft;

    private GameObject iceBadge;
    private TextMeshPro iceText;
    private readonly List<SpriteRenderer> doorParts = new List<SpriteRenderer>();   // Các hình của cửa (để tô màu băng)
    private readonly List<Color> originalColors = new List<Color>();

    public bool IsMagic => isMagic;
    public bool IsFrozen => iceLeft > 0;

    // Đọc cơ chế từ dữ liệu level rồi vẽ. Gọi ngay sau DoorInstance.Initialize
    public void Setup(DoorPlacement data, float cellSize)
    {
        isMagic = data.isMagic;
        startIce = data.iceCount;
        iceLeft = data.iceCount;

        // Tâm cửa = vị trí hình thanh cửa (con đầu tiên do DoorInstance tạo)
        Vector3 center = transform.childCount > 0 ? transform.GetChild(0).localPosition : Vector3.zero;
        SpriteRenderer bar = GetComponentInChildren<SpriteRenderer>();
        int order = bar != null ? bar.sortingOrder : 0;
        float badgeSize = cellSize * 0.45f;

        // Magic: ngôi sao ở giữa cửa thay cho 2 mắt
        if (isMagic)
        {
            HideChild("EyeA");
            HideChild("EyeB");
            MechanicVisual.AddSprite(transform, "Mech_Magic", BlockSkin.Get("Mech_Magic"), center, badgeSize, order + 3);
        }

        // Ice: nhớ màu gốc các phần của cửa để tô màu băng / trả lại màu khi tan
        if (startIce > 0)
        {
            foreach (SpriteRenderer sr in GetComponentsInChildren<SpriteRenderer>())
            {
                doorParts.Add(sr);
                originalColors.Add(sr.color);
            }
            iceBadge = MechanicVisual.AddSprite(transform, "Mech_IceBadge", MechanicVisual.Circle, center, badgeSize, order + 4).gameObject;
            iceText = MechanicVisual.AddNumber(transform, "Mech_IceText", center, badgeSize * 0.6f, MechanicVisual.IceTextColor, order + 5);
        }
        UpdateVisuals();
    }

    // MechanicManager gọi mỗi khi có khối thoát
    public void Refresh(int exitCount)
    {
        iceLeft = Mathf.Max(0, startIce - exitCount);
        UpdateVisuals();
    }

    // Booster Wand: phá băng cửa ngay. Trả về true nếu cửa đang có băng
    public bool RemoveIce()
    {
        bool changed = IsFrozen;
        startIce = 0;
        iceLeft = 0;
        UpdateVisuals();
        return changed;
    }

    private void UpdateVisuals()
    {
        bool frozen = IsFrozen;
        for (int i = 0; i < doorParts.Count; i++)
        {
            // Đóng băng: pha màu cửa với màu băng cho nhạt và xanh đi
            doorParts[i].color = frozen ? Color.Lerp(originalColors[i], MechanicVisual.IceColor, 0.7f) : originalColors[i];
        }
        if (iceBadge != null) iceBadge.SetActive(frozen);
        if (iceText != null)
        {
            iceText.gameObject.SetActive(frozen);
            iceText.text = iceLeft.ToString();
        }
    }

    private void HideChild(string name)
    {
        Transform child = transform.Find(name);
        if (child != null) child.gameObject.SetActive(false);
    }
}
