using UnityEngine;

// Co giãn khung thiết kế (vd phòng Main menu 1080x1920) cho vừa mọi màn hình, không méo hình:
// - Đặt ở giữa vùng cha.
// - Phóng to hết mức có thể nhưng không cắt mất phần nội dung quan trọng hai bên (contentMinX..contentMaxX).
// - Màn thấp (iPad...) thì thu nhỏ cho lọt chiều cao.
// Phần trống trên/dưới được tô bằng nền tường/sàn phía sau.
[ExecuteAlways]
[RequireComponent(typeof(RectTransform))]
public class RoomFitter : MonoBehaviour
{
    [SerializeField] private Vector2 designSize = new Vector2(1080, 1920);
    [Tooltip("Mép trái/phải của nội dung không được cắt (px trong khung thiết kế)")]
    [SerializeField] private float contentMinX = 34f;
    [SerializeField] private float contentMaxX = 1056f;
    [Tooltip("Dịch phòng theo chiều dọc (px), dương = lên trên")]
    [SerializeField] private float offsetY = 0f;
    [Tooltip("Màn dài hơn khung thiết kế thì phần dư đặt ở đâu: 0 = phòng bám mép trên (khớp TopBar như Figma), 0.5 = giữa, 1 = bám mép dưới")]
    [Range(0f, 1f)]
    [SerializeField] private float verticalAlign = 0.5f;

    private Vector2 lastArea;

    private void OnEnable() => Apply(true);
    private void Update() => Apply(false);

    private void Apply(bool force)
    {
        var rt = (RectTransform)transform;
        var parent = rt.parent as RectTransform;
        if (parent == null) return;

        Vector2 area = parent.rect.size;
        if (area.x <= 0 || area.y <= 0) return;
        if (!force && area == lastArea) return;
        lastArea = area;

        // Nửa bề rộng nội dung tính từ tâm khung
        float halfContent = Mathf.Max(designSize.x * 0.5f - contentMinX, contentMaxX - designSize.x * 0.5f);
        float maxByWidth = area.x * 0.5f / halfContent;   // to hơn thì cắt mất đồ 2 bên
        float fillHeight = area.y / designSize.y;          // vừa khít chiều cao
        float s = Mathf.Min(fillHeight, maxByWidth);

        // Neo mép trên phòng vào mép trên vùng cha, phần chiều cao dư chia theo verticalAlign
        float spare = area.y - designSize.y * s;
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 1f);
        rt.sizeDelta = designSize;
        rt.anchoredPosition = new Vector2(0f, -spare * verticalAlign + offsetY);
        rt.localScale = new Vector3(s, s, 1f);
    }
}
