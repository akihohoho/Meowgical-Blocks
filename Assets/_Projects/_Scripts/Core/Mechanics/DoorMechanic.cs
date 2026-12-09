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
    private SpriteRenderer bar;
    private Sprite regularSprite, frozenSprite;
    private float cellPitch;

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
        bar = GetComponentInChildren<SpriteRenderer>();
        cellPitch = cellSize;
        int order = bar != null ? bar.sortingOrder : 0;
        float badgeSize = cellSize * 0.45f;

        // Magic: ngôi sao ở giữa cửa thay cho 2 mắt
        if (isMagic)
        {
            HideChild("EyeA");
            HideChild("EyeB");
            MechanicVisual.AddSprite(transform, "Mech_Magic", BlockSkin.Get("Mech_Magic"), center, badgeSize, order + 3);
            // Kim tuyến lấp lánh dọc thanh cửa
            DoorInstance door = GetComponent<DoorInstance>();
            bool horizontal = door.Direction == Direction.Up || door.Direction == Direction.Down;
            gameObject.AddComponent<MagicGlitter>().InitDoor(center, cellSize, door.Cell.Count, horizontal, order + 1);
        }

        // Ice: nhớ màu gốc các phần của cửa để tô màu băng / trả lại màu khi tan
        if (startIce > 0)
        {
            if (bar != null && bar.sprite != null)
            {
                regularSprite = bar.sprite;
                DoorInstance door = GetComponent<DoorInstance>();
                frozenSprite = DoorArt.GetFrozen(door.ColorType, Mathf.Max(1, door.Cell.Count), regularSprite);
            }
            iceBadge = MechanicVisual.AddSprite(transform, "Mech_IceBadge", MechanicVisual.Circle, center, badgeSize, order + 4).gameObject;
            iceText = MechanicVisual.AddNumber(transform, "Mech_IceText", center, badgeSize * 0.6f, MechanicVisual.IceTextColor, order + 5);
        }
        UpdateVisuals();
    }

    // MechanicManager gọi mỗi khi có khối thoát
    public void Refresh(int exitCount)
    {
        int oldIce = iceLeft;
        iceLeft = Mathf.Max(0, startIce - exitCount);
        // [HIỆU ỨNG] Băng cửa giảm: mảnh băng văng ra, số nảy lên
        if (iceLeft < oldIce && iceText != null)
        {
            if (iceLeft == 0) BreakIce();
            else MechanicFeel.IceTick(iceText.transform, iceText.transform.position, cellPitch,
                bar != null ? bar.sortingOrder : 0, bar != null ? bar.sortingLayerID : 0);
        }
        UpdateVisuals();
    }

    // Booster Wand: phá băng cửa ngay. Trả về true nếu cửa đang có băng
    public bool RemoveIce()
    {
        bool changed = IsFrozen;
        if (changed) BreakIce();
        startIce = 0;
        iceLeft = 0;
        UpdateVisuals();
        return changed;
    }

    private void BreakIce()
    {
        MechanicFeel.IceBreak(iceText != null ? iceText.transform.position : transform.position, cellPitch,
            bar != null ? bar.sortingOrder : 0, bar != null ? bar.sortingLayerID : 0);
    }

    private void UpdateVisuals()
    {
        bool frozen = IsFrozen;
        if (bar != null && frozenSprite != null) bar.sprite = frozen ? frozenSprite : regularSprite;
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
        if (child == null) child = transform.Find("Cat/" + name);   // Mắt nằm trong object "Cat" của cửa
        if (child != null) child.gameObject.SetActive(false);
    }
}
