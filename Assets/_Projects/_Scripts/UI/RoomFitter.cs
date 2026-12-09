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
    [SerializeField] private RectTransform[] alignedLayers = System.Array.Empty<RectTransform>();
    [SerializeField] private RectTransform fullBleedBackground;
    [SerializeField] private RectTransform playButton;
    [SerializeField] private RectTransform tabBar;
    [SerializeField] private float playBottomCenter = 413f;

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

        if (fullBleedBackground != null)
        {
            FitHome(rt, parent, area);
            return;
        }

        // Nửa bề rộng nội dung tính từ tâm khung
        float halfContent = Mathf.Max(designSize.x * 0.5f - contentMinX, contentMaxX - designSize.x * 0.5f);
        float maxByWidth = area.x * 0.5f / halfContent;   // to hơn thì cắt mất đồ 2 bên
        float fillHeight = area.y / designSize.y;          // vừa khít chiều cao
        float s = Mathf.Min(fillHeight, maxByWidth);

        // Neo mép trên phòng vào mép trên vùng cha, phần chiều cao dư chia theo verticalAlign
        float spare = area.y - designSize.y * s;
        Vector2 position = new Vector2(0f, -spare * verticalAlign + offsetY);
        AlignLayer(rt, position, s);
        foreach (RectTransform layer in alignedLayers)
        {
            if (layer != null && layer.parent == parent) AlignLayer(layer, position, s);
        }
    }

    private void AlignLayer(RectTransform layer, Vector2 position, float scale)
    {
        layer.anchorMin = layer.anchorMax = layer.pivot = new Vector2(0.5f, 1f);
        layer.sizeDelta = designSize;
        layer.anchoredPosition = position;
        layer.localScale = new Vector3(scale, scale, 1f);
    }

    private void FitHome(RectTransform room, RectTransform parent, Vector2 area)
    {
        const float minimumPortraitAspect = 16f / 9f;
        float scale = Mathf.Min(area.x / designSize.x, area.y / (designSize.x * minimumPortraitAspect));
        var layoutSize = new Vector2(designSize.x, area.y / scale);
        FitHomeLayer(room, layoutSize, scale);
        foreach (RectTransform layer in alignedLayers)
        {
            if (layer != null && layer.parent == parent) FitHomeLayer(layer, layoutSize, scale);
        }

        // Artwork can fit a narrower column on iPad. Extend only the wall and floor to the viewport edges.
        fullBleedBackground.sizeDelta = new Vector2(area.x / scale - layoutSize.x, designSize.y);

        if (tabBar != null)
        {
            tabBar.anchorMin = tabBar.anchorMax = tabBar.pivot = new Vector2(0.5f, 0f);
            tabBar.anchoredPosition = Vector2.zero;
            tabBar.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, designSize.x);
            // Thanh tab luôn phủ kín bề ngang màn hình (iPad: to hơn phòng một chút, không bị hở 2 bên)
            float tabScale = area.x / designSize.x;
            tabBar.localScale = new Vector3(tabScale, tabScale, 1f);
        }

        if (playButton != null && tabBar != null)
        {
            const float tabClearance = 22f;
            float minimumCenter = tabBar.rect.height * tabBar.localScale.y / scale + tabClearance / scale + playButton.rect.height * 0.5f;
            Vector2 playPosition = playButton.anchoredPosition;
            playPosition.y = Mathf.Max(playBottomCenter, minimumCenter);
            playButton.anchoredPosition = playPosition;
        }
    }

    private static void FitHomeLayer(RectTransform layer, Vector2 size, float scale)
    {
        layer.anchorMin = layer.anchorMax = layer.pivot = new Vector2(0.5f, 1f);
        layer.anchoredPosition = Vector2.zero;
        layer.sizeDelta = size;
        layer.localScale = new Vector3(scale, scale, 1f);
    }
}
