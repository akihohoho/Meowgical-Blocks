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
    [Tooltip("Dịch tâm phòng theo chiều dọc (px), dương = lên trên")]
    [SerializeField] private float offsetY = 0f;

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

        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = designSize;
        rt.anchoredPosition = new Vector2(0f, offsetY);
        rt.localScale = new Vector3(s, s, 1f);
    }
}
