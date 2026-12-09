using UnityEngine;

// Vẽ sẵn bằng code vài hình nhỏ cho hạt UI (không cần file ảnh). Màu trắng, tô màu bằng Image.color
public static class ProceduralSprites
{
    private const int Size = 64;
    private static Sprite sparkle, bubble, glow;

    public static Sprite Glow => glow != null ? glow : (glow = Make((x, y) =>
        Mathf.Pow(Mathf.Clamp01(1f - Mathf.Sqrt(x * x + y * y)), 1.8f)));

    // Ngôi sao 4 cánh lấp lánh, có quầng sáng mờ
    public static Sprite Sparkle => sparkle != null ? sparkle : (sparkle = Make((x, y) =>
    {
        float ax = Mathf.Abs(x), ay = Mathf.Abs(y);
        float star = Mathf.Clamp01(1f - (Mathf.Sqrt(ax) + Mathf.Sqrt(ay)) / 1.05f) * 4f; // hình 4 cánh nhọn
        float glow = Mathf.Clamp01(1f - Mathf.Sqrt(x * x + y * y)) * 0.35f;
        return Mathf.Clamp01(star + glow * glow * 3f);
    }));

    // Bong bóng: viền tròn rõ, ruột trong suốt nhẹ, một chấm sáng ở góc
    public static Sprite Bubble => bubble != null ? bubble : (bubble = Make((x, y) =>
    {
        float d = Mathf.Sqrt(x * x + y * y);
        if (d > 1f) return 0f;
        float ring = Mathf.Clamp01(1f - Mathf.Abs(d - 0.86f) / 0.12f);
        float fill = 0.3f;
        float hx = x + 0.35f, hy = y - 0.35f;
        float highlight = Mathf.Clamp01(1f - Mathf.Sqrt(hx * hx + hy * hy) / 0.22f);
        float edge = Mathf.Clamp01((1f - d) / 0.04f); // làm mượt mép ngoài
        return Mathf.Clamp01(Mathf.Max(ring, fill, highlight)) * edge;
    }));

    private static Sprite roundedRect;

    // Hình vuông bo góc màu trắng, cỡ 256 giống ảnh block (bo góc nằm trong 48px viền) để dựng viền chọn của block
    public static Sprite RoundedRect => roundedRect != null ? roundedRect : (roundedRect = Make((x, y) =>
    {
        const float radius = 0.3f;                       // Bán kính góc, theo toạ độ -1..1 (~38px trên ảnh 256)
        float dx = Mathf.Max(Mathf.Abs(x) - (1f - radius), 0f);
        float dy = Mathf.Max(Mathf.Abs(y) - (1f - radius), 0f);
        float d = Mathf.Sqrt(dx * dx + dy * dy) - radius;
        return Mathf.Clamp01(-d / 0.02f);                // Mép mượt
    }, 256));

    // shapeAlpha nhận toạ độ -1..1 (tâm ảnh là 0,0) và trả về độ đậm 0..1
    private static Sprite Make(System.Func<float, float, float> shapeAlpha, int size = Size)
    {
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
        var pixels = new Color32[size * size];
        for (int j = 0; j < size; j++)
        {
            for (int i = 0; i < size; i++)
            {
                float x = (i + 0.5f) / size * 2f - 1f;
                float y = (j + 0.5f) / size * 2f - 1f;
                byte a = (byte)(Mathf.Clamp01(shapeAlpha(x, y)) * 255f);
                pixels[j * size + i] = new Color32(255, 255, 255, a);
            }
        }
        tex.SetPixels32(pixels);
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
    }
}
