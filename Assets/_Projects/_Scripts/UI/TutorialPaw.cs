using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;
using DOEase = DG.Tweening.Ease;   // Project đã có class Ease riêng

// Bàn chân mèo chỉ dẫn (tutorial), vẽ trên cùng màn hình (trên cả lớp tối và popup).
//  - TapAt: chân nhấn nhấn vào 1 chỗ (nút booster, khối cần chọn)
//  - DragDemo: chân "cầm" bóng mờ của khối kéo từ khối tới cửa, lặp lại
//  - Hide: tắt
// Toạ độ truyền vào là toạ độ màn hình (pixel). Dùng WorldToScreen / UIToScreen để đổi.
public static class TutorialPaw
{
    private const string TweenId = "TutorialPaw";
    private const float PawSize = 150f;                     // Kích thước chân (đơn vị canvas)
    private static readonly Vector2 PawOffset = new Vector2(25f, -52f);   // Dời tâm chân để đầu ngón (chân nghiêng 25°) nằm đúng điểm chỉ
    private static readonly Color Outline = new Color32(0x3D, 0x27, 0x66, 255);
    private static readonly Color Pad = new Color32(0xFF, 0xB3, 0xC7, 255);

    private static GameObject root;
    private static RectTransform paw;
    private static Image ghost;
    private static Sprite pawSprite;

    // ---------- Đổi toạ độ ----------
    public static Vector2 WorldToScreen(Vector3 world) => Camera.main.WorldToScreenPoint(world);

    public static Vector2 UIToScreen(RectTransform r)
    {
        Canvas c = r.GetComponentInParent<Canvas>().rootCanvas;
        Camera cam = c.renderMode == RenderMode.ScreenSpaceOverlay ? null : c.worldCamera;
        return RectTransformUtility.WorldToScreenPoint(cam, r.TransformPoint(r.rect.center));
    }

    // ---------- Chân nhấn vào 1 chỗ ----------
    public static void TapAt(Vector2 screen)
    {
        if (!Build()) return;
        ghost.gameObject.SetActive(false);
        Vector2 at = ToCanvas(screen) + PawOffset;
        paw.anchoredPosition = at + new Vector2(30f, -30f);
        paw.localScale = Vector3.zero;
        CanvasGroup g = paw.GetComponent<CanvasGroup>();
        g.alpha = 1f;

        // Hiện ra, xong thì nhấn lặp lại: lùi ra một chút -> ấn vào (nhỏ lại) -> nhả
        // (DOTween không cho vòng lặp vô hạn nằm trong Sequence khác => chạy vòng lặp sau khi hiện xong)
        DOTween.Sequence().SetId(TweenId).SetUpdate(true)
            .Append(paw.DOScale(1f, 0.25f).SetEase(DOEase.OutBack))
            .Join(paw.DOAnchorPos(at, 0.25f))
            .OnComplete(() =>
                DOTween.Sequence().SetId(TweenId).SetUpdate(true)
                    .Append(paw.DOAnchorPos(at + new Vector2(18f, -18f), 0.3f).SetEase(DOEase.OutQuad))
                    .Append(paw.DOAnchorPos(at, 0.2f).SetEase(DOEase.InQuad))
                    .Join(paw.DOScale(0.85f, 0.2f))
                    .Append(paw.DOScale(1f, 0.15f))
                    .AppendInterval(0.35f)
                    .SetLoops(-1));
    }

    // ---------- Chân kéo bóng mờ của khối từ from tới to ----------
    // ghostSprite / ghostSize: hình khối và kích thước trên màn hình (pixel). Không có thì chỉ kéo chân
    public static void DragDemo(Vector2 fromScreen, Vector2 toScreen, Sprite ghostSprite, Vector2 ghostScreenSize,
        Vector2 ghostScreenOffset, RectTransform gameplay)
    {
        if (!Build(gameplay)) return;
        Vector2 from = ToCanvas(fromScreen), to = ToCanvas(toScreen);
        float scale = Toast.Canvas.GetComponent<Canvas>().scaleFactor;
        Vector2 ghostOffset = ghostScreenOffset / scale;

        ghost.gameObject.SetActive(ghostSprite != null);
        RectTransform gr = ghost.rectTransform;
        if (ghostSprite != null)
        {
            ghost.sprite = ghostSprite;
            gr.sizeDelta = ghostScreenSize / scale;
        }
        CanvasGroup pawGroup = paw.GetComponent<CanvasGroup>();

        // 1 vòng: hiện ở khối -> ấn xuống -> kéo tới cửa (bóng khối đi theo) -> mờ đi -> nghỉ -> lặp
        DOTween.Sequence().SetId(TweenId)
            .AppendCallback(() =>
            {
                paw.anchoredPosition = from + PawOffset;
                paw.localScale = Vector3.one * 1.1f;
                pawGroup.alpha = 0f;
                gr.anchoredPosition = from + ghostOffset;
                ghost.color = new Color(1f, 1f, 1f, 0f);
            })
            .Append(pawGroup.DOFade(1f, 0.2f))
            .Append(paw.DOScale(0.9f, 0.15f))                                   // ấn giữ
            .Join(ghost.DOFade(0.55f, 0.15f))
            .Append(paw.DOAnchorPos(to + PawOffset, 0.9f).SetEase(DOEase.InOutSine))
            .Join(gr.DOAnchorPos(to + ghostOffset, 0.9f).SetEase(DOEase.InOutSine))
            .Append(paw.DOScale(1.05f, 0.12f))                                  // thả tay
            .Join(ghost.DOFade(0f, 0.25f))
            .Append(pawGroup.DOFade(0f, 0.25f))
            .AppendInterval(0.4f)
            .SetLoops(-1);
    }

    public static void Hide()
    {
        DOTween.Kill(TweenId);
        if (root != null) Object.Destroy(root);
        root = null;
    }

    // ---------- Dựng hình ----------

    // Tạo lớp tutorial trên Canvas gốc (nếu chưa có). Có Canvas riêng thứ tự 600 => nằm trên lớp tối và nút đang hướng dẫn (500)
    private static bool Build(RectTransform gameplay = null)
    {
        DOTween.Kill(TweenId);
        RectTransform canvas = Toast.Canvas;
        if (canvas == null) return false;
        RectTransform parent = gameplay != null ? gameplay : canvas;
        if (root != null && root.transform.parent != parent) Hide();
        if (root != null) return true;

        root = new GameObject("TutorialPaw", typeof(RectTransform));
        var rr = (RectTransform)root.transform;
        rr.SetParent(parent, false);
        rr.anchorMin = Vector2.zero; rr.anchorMax = Vector2.one;
        rr.offsetMin = rr.offsetMax = Vector2.zero;
        if (gameplay != null)
            rr.SetAsLastSibling();
        else
        {
            var c = root.AddComponent<Canvas>();
            c.overrideSorting = true;
            c.sortingOrder = 600;
        }
        // Không có GraphicRaycaster: chân không chặn bấm

        ghost = new GameObject("Ghost", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
        ghost.rectTransform.SetParent(rr, false);
        ghost.raycastTarget = false;
        ghost.preserveAspect = true;

        var pawImage = new GameObject("Paw", typeof(RectTransform), typeof(Image), typeof(CanvasGroup)).GetComponent<Image>();
        paw = pawImage.rectTransform;
        paw.SetParent(rr, false);
        paw.sizeDelta = Vector2.one * PawSize;
        paw.localRotation = Quaternion.Euler(0f, 0f, 25f);   // Hơi nghiêng như đang chỉ
        pawImage.sprite = PawSprite();
        pawImage.raycastTarget = false;
        return true;
    }

    // Toạ độ màn hình -> toạ độ trong Canvas gốc (gốc ở giữa)
    private static Vector2 ToCanvas(Vector2 screen)
    {
        RectTransform canvas = (RectTransform)root.transform;
        Canvas c = canvas.GetComponentInParent<Canvas>().rootCanvas;
        Camera cam = c.renderMode == RenderMode.ScreenSpaceOverlay ? null : c.worldCamera;
        RectTransformUtility.ScreenPointToLocalPointInRectangle(canvas, screen, cam, out Vector2 local);
        return local;
    }

    // Bàn chân trắng viền tím, đệm hồng: 1 đệm to + 4 ngón (vẽ bằng hình tròn, 256px)
    private static Sprite PawSprite()
    {
        if (pawSprite != null) return pawSprite;
        const int size = 256;
        // Các hình tròn theo toạ độ 0..1 (tâm x, tâm y, bán kính). Ngón nằm phía trên => đầu ngón là điểm chỉ
        Vector3[] toes = { new Vector3(0.22f, 0.6f, 0.1f), new Vector3(0.39f, 0.76f, 0.11f), new Vector3(0.61f, 0.76f, 0.11f), new Vector3(0.78f, 0.6f, 0.1f) };
        Vector3 palm = new Vector3(0.5f, 0.34f, 0.22f);
        const float outline = 0.035f;

        var pixels = new Color32[size * size];
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                Vector2 p = new Vector2((x + 0.5f) / size, (y + 0.5f) / size);
                // d < 0: nằm trong hình. Đệm to hơi dẹt (elip)
                float dPalm = new Vector2((p.x - palm.x) / 1.15f, p.y - palm.y).magnitude - palm.z;
                float dToe = 1f;
                foreach (Vector3 t in toes) dToe = Mathf.Min(dToe, Vector2.Distance(p, t) - t.z);
                float d = Mathf.Min(dPalm, dToe);

                float aa = 1f / size;
                Color c = new Color(0, 0, 0, 0);
                c = Over(c, Outline, Mathf.Clamp01(0.5f - (d - outline) / aa));    // viền
                c = Over(c, Color.white, Mathf.Clamp01(0.5f - d / aa));            // thân trắng
                // Đệm hồng nhỏ hơn bên trong
                float pad = Mathf.Min(dPalm + 0.06f, dToe + 0.035f);
                c = Over(c, Pad, Mathf.Clamp01(0.5f - pad / aa));
                pixels[y * size + x] = c;
            }

        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        tex.SetPixels32(pixels);
        tex.Apply(false, true);
        pawSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
        pawSprite.name = "TutorialPaw";
        return pawSprite;
    }

    private static Color Over(Color c, Color c2, float a)
    {
        if (a <= 0f) return c;
        float outA = a + c.a * (1f - a);
        Color rgb = (c2 * a + c * c.a * (1f - a)) / Mathf.Max(outA, 0.0001f);
        rgb.a = outA;
        return rgb;
    }
}
