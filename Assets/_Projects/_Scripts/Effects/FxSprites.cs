using DG.Tweening;
using UnityEngine;
using DOEase = DG.Tweening.Ease;   // Project đã có class Ease riêng nên đặt tên khác cho Ease của DOTween

// Hình nhỏ cho hiệu ứng (bụi, sao, tim, dấu X) vẽ bằng code + hàm bắn hạt đơn giản bằng DOTween.
public static class FxSprites
{
    private static Sprite dot, star, heart, cross;

    public static Sprite Dot => dot != null ? dot : (dot = Make("FxDot", p => p.magnitude - 0.9f));

    // Sao 4 cánh
    public static Sprite Star => star != null ? star : (star = Make("FxStar", p =>
    {
        float a = Mathf.Abs(p.x), b = Mathf.Abs(p.y);
        return Mathf.Sqrt(a) + Mathf.Sqrt(b) - 0.95f;
    }));

    // Trái tim: 2 hình tròn + 1 tam giác
    public static Sprite Heart => heart != null ? heart : (heart = Make("FxHeart", p =>
    {
        p.y -= 0.1f;
        float left = (p - new Vector2(-0.38f, 0.28f)).magnitude - 0.42f;
        float right = (p - new Vector2(0.38f, 0.28f)).magnitude - 0.42f;
        float tip = Mathf.Max(Mathf.Abs(p.x) * 0.9f + p.y * 0.75f - 0.62f, -p.y - 0.95f);  // nửa dưới hình chữ V
        return Mathf.Min(Mathf.Min(left, right), Mathf.Max(tip, p.y - 0.3f));
    }));

    // Dấu X
    public static Sprite Cross => cross != null ? cross : (cross = Make("FxCross", p =>
    {
        float d1 = Mathf.Abs(p.x - p.y) * 0.7071f;
        float d2 = Mathf.Abs(p.x + p.y) * 0.7071f;
        return Mathf.Max(Mathf.Min(d1, d2) - 0.17f, Mathf.Max(Mathf.Abs(p.x), Mathf.Abs(p.y)) - 0.8f);
    }));

    // Mảnh băng vụn: tam giác nhọn méo
    private static Sprite shard;
    public static Sprite Shard => shard != null ? shard : (shard = Make("FxShard", p =>
    {
        // 3 cạnh của tam giác (đỉnh (0,0.9), (-0.55,-0.7), (0.75,-0.5)): khoảng cách = cạnh xa nhất
        float d = -10f;
        Vector2[] v = { new Vector2(0f, 0.9f), new Vector2(-0.55f, -0.7f), new Vector2(0.75f, -0.5f) };
        for (int i = 0; i < 3; i++)
        {
            Vector2 a = v[i], b = v[(i + 1) % 3];
            Vector2 n = new Vector2(b.y - a.y, a.x - b.x).normalized;   // Pháp tuyến hướng ra ngoài
            d = Mathf.Max(d, Vector2.Dot(p - a, n));
        }
        return d;
    }));

    // Sao lấp lánh 4 cánh mảnh (kim tuyến)
    private static Sprite twinkle;
    public static Sprite Twinkle => twinkle != null ? twinkle : (twinkle = Make("FxTwinkle", p =>
    {
        float ax = Mathf.Abs(p.x), ay = Mathf.Abs(p.y);
        // 4 cánh hình thoi rất mảnh + lõi tròn nhỏ
        float arms = Mathf.Min(ax * 0.12f + ay * 1f, ax * 1f + ay * 0.12f) - 0.12f;
        float core = p.magnitude - 0.18f;
        return Mathf.Min(arms * 1.4f, core);
    }));

    // Vẽ ảnh 64x64 trắng từ hàm khoảng cách (âm = bên trong), toạ độ p trong khoảng -1..1
    private static Sprite Make(string name, System.Func<Vector2, float> distance)
    {
        const int size = 64;
        var pixels = new Color32[size * size];
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                var p = new Vector2((x + 0.5f) / size * 2f - 1f, (y + 0.5f) / size * 2f - 1f);
                float a = Mathf.Clamp01(0.5f - distance(p) * size * 0.5f);
                pixels[y * size + x] = new Color(1f, 1f, 1f, a);
            }
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        tex.SetPixels32(pixels);
        tex.Apply(false, true);
        Sprite s = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
        s.name = name;
        return s;
    }

    // Tạo 1 hạt (object tự huỷ khi tween xong)
    public static SpriteRenderer Spawn(Sprite sprite, Vector3 worldPos, float size, Color color, int sortingOrder)
    {
        var go = new GameObject(sprite.name);
        go.transform.position = worldPos;
        go.transform.localScale = Vector3.one * size;
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.color = color;
        sr.sortingOrder = sortingOrder;
        return sr;
    }

    // Bắn count hạt toả ra xung quanh rồi mờ dần
    public static void Burst(Sprite sprite, Vector3 worldPos, int count, float size, float distance, Color color,
        int sortingOrder, float time = 0.35f, float spreadAngle = 360f, float baseAngle = 90f)
    {
        for (int i = 0; i < count; i++)
        {
            float angle = (baseAngle - spreadAngle * 0.5f + spreadAngle * (i + Random.Range(0.2f, 0.8f)) / count) * Mathf.Deg2Rad;
            Vector3 dir = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0f);
            SpriteRenderer sr = Spawn(sprite, worldPos, size * Random.Range(0.7f, 1.2f), color, sortingOrder);
            Transform t = sr.transform;
            float d = distance * Random.Range(0.7f, 1.2f);
            t.rotation = Quaternion.Euler(0f, 0f, Random.Range(0f, 360f));

            DOTween.Sequence()
                .Join(t.DOMove(worldPos + dir * d, time).SetEase(DOEase.OutQuad))
                .Join(t.DORotate(new Vector3(0f, 0f, Random.Range(-180f, 180f)), time, RotateMode.LocalAxisAdd))
                .Join(t.DOScale(0f, time).SetEase(DOEase.InQuad))
                .Join(sr.DOFade(0f, time))
                .OnComplete(() => Object.Destroy(sr.gameObject));
        }
    }
}
