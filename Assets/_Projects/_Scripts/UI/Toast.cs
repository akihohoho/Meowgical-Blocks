using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using DOEase = DG.Tweening.Ease;   // Project đã có class Ease riêng

// Thông báo nhỏ hiện ở đầu màn hình vài giây rồi tự biến mất. Gọi: Toast.Show("Unlocks at Level 5");
// GameUI gọi Toast.Init(...) lúc mở game để biết vẽ lên Canvas nào, dùng font nào.
public static class Toast
{
    private static RectTransform canvas;
    private static TMP_FontAsset font;
    internal static Material FontMaterial { get; private set; }
    private static GameObject current;   // Mỗi lúc chỉ 1 toast, toast mới thay toast cũ

    private static readonly Color Background = new Color32(0x2E, 0x1F, 0x52, 0xF0);   // Tím đậm (FrameDark)

    // Nền bo tròn 2 đầu. Có "border" 48px để kiểu Sliced kéo dài phần giữa mà góc không bị méo
    private static Sprite pill;
    private static Sprite Pill
    {
        get
        {
            if (pill != null) return pill;
            const int size = 128;
            const float radius = 48f;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    // Khoảng cách tới hình chữ nhật bo góc (âm = bên trong)
                    float dx = Mathf.Max(Mathf.Abs(x + 0.5f - size / 2f) - (size / 2f - radius), 0f);
                    float dy = Mathf.Max(Mathf.Abs(y + 0.5f - size / 2f) - (size / 2f - radius), 0f);
                    float d = Mathf.Sqrt(dx * dx + dy * dy) - radius;
                    byte a = (byte)(Mathf.Clamp01(0.5f - d) * 255f);
                    pixels[y * size + x] = new Color32(255, 255, 255, a);
                }
            }
            tex.SetPixels32(pixels);
            tex.Apply();
            pill = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0,
                SpriteMeshType.FullRect, new Vector4(radius, radius, radius, radius));
            return pill;
        }
    }

    public static RectTransform Canvas => canvas;   // Canvas gốc (popup tự dựng cũng vẽ lên đây)
    public static TMP_FontAsset Font => font;
    public static Sprite RoundSprite => Pill;          // Nền bo tròn dùng chung

    public static void Init(Canvas rootCanvas, TMP_FontAsset fontAsset, Material fontMaterial = null)
    {
        canvas = (RectTransform)rootCanvas.transform;
        font = fontAsset;
        FontMaterial = fontMaterial;
    }

    public static GameObject Show(string message, float holdTime = 1.6f)
    {
        if (canvas == null) { Debug.Log("Toast: " + message); return null; }
        Dismiss(current);

        // Nền: viên thuốc bo tròn, neo giữa-trên màn hình
        var go = new GameObject("Toast", typeof(RectTransform), typeof(CanvasGroup), typeof(Image));
        current = go;
        var rt = (RectTransform)go.transform;
        rt.SetParent(canvas, false);
        rt.SetAsLastSibling();   // Vẽ trên cùng
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 1f);
        rt.pivot = new Vector2(0.5f, 1f);
        rt.sizeDelta = new Vector2(620f, 110f);

        var bg = go.GetComponent<Image>();
        bg.sprite = Pill;
        bg.type = Image.Type.Sliced;
        bg.color = Background;
        bg.raycastTarget = false;

        // Chữ
        var textGo = new GameObject("Text", typeof(RectTransform), typeof(TextMeshProUGUI));
        var trt = (RectTransform)textGo.transform;
        trt.SetParent(rt, false);
        trt.anchorMin = Vector2.zero;
        trt.anchorMax = Vector2.one;
        trt.offsetMin = new Vector2(24f, 0f);
        trt.offsetMax = new Vector2(-24f, 0f);
        var text = textGo.GetComponent<TextMeshProUGUI>();
        if (font != null) text.font = font;
        text.text = message;
        text.fontSize = 44f;
        text.color = Color.white;
        text.alignment = TextAlignmentOptions.Center;
        text.raycastTarget = false;

        // Trượt xuống + hiện dần -> đứng yên -> mờ đi rồi tự huỷ. Dùng giờ thật (vẫn chạy khi Pause)
        var group = go.GetComponent<CanvasGroup>();
        group.alpha = 0f;
        Vector2 shown = new Vector2(0f, -200f);
        rt.anchoredPosition = shown + Vector2.up * 80f;

        DOTween.Sequence().SetTarget(go).SetUpdate(true)
            .Append(rt.DOAnchorPos(shown, 0.3f).SetEase(DOEase.OutBack))
            .Join(group.DOFade(1f, 0.2f))
            .AppendInterval(holdTime)
            .Append(group.DOFade(0f, 0.25f))
            .OnComplete(() => Object.Destroy(go));
        return go;
    }

    internal static void Dismiss(GameObject toast)
    {
        if (toast == null) return;
        if (current == toast) current = null;
        DOTween.Kill(toast);
        toast.SetActive(false);
        Object.Destroy(toast);
    }
}
