using System.Collections.Generic;
using UnityEngine;

// Vẽ cửa theo Figma bằng code ("Door Lav Top 1": cửa 3 ô = 125px, 1 ô = 41.67px). Đơn vị: ô C.
//   Thanh cửa hình viên thuốc dày 13px, dài n ô - 1 khe, gradient sáng trên -> màu gốc ở 55%,
//   viền 1.67px màu đậm (bỏ viền kem ngoài cùng của Figma cho gọn).
//   2 tai mèo hình vòm (rộng 10.5px, cao 8.25px) nằm sau thanh, cách 2 đầu thanh 28% chiều dài.
// Ảnh vẽ nằm ngang, tai hướng lên trên (= phía ngoài bàn). DoorInstance xoay ảnh theo hướng cửa.
// Pivot ảnh = tâm thanh cửa. 2 mắt không vẽ ở đây (là object riêng để chớp mắt / đổi thành ngôi sao phép).
public static class DoorArt
{
    private const int PixelsPerCell = 96;
    private const float F = 1f / 41.67f;                  // 1 px Figma tính theo ô
    // Figma vẽ cửa khá mảnh; trên màn nhiều ô cửa trông dẹt, khó thấy mèo => phóng to độ dày/tai/mắt
    private const float Chunk = 1.3f;                     // Thanh dày hơn Figma 30%
    private const float EarChunk = 1.6f;                  // Tai to hơn Figma 60% cho rõ hình mèo
    public const float Thickness = 13f * F * Chunk;       // Độ dày thanh
    private const float Stroke = 1.67f * F * Chunk;
    private const float Halo = 0f;                        // Viền kem ngoài cùng: đã bỏ
    // Tai mèo hình vòm (nửa elip) đúng như Figma: rộng 10.5px, cao 8.25px, phóng theo EarChunk.
    // (Bản tam giác nhọn nghiêng ra ngoài trước đây trông như gai nên đã bỏ.)
    private const float EarWidth = 10.5f * F * EarChunk;   // Bề rộng chân tai
    private const float EarHeight = 8.25f * F * EarChunk;  // Từ chân tai tới đỉnh vòm
    private const float EarStroke = 1.5f * F * Chunk;
    private const float EarFromEnd = 0.28f;               // Tai cách đầu thanh bao nhiêu phần chiều dài
    private const float EarMaxFromEnd = 0.45f;            // Cửa dài thì tai không chạy quá xa đầu thanh (theo ô)
    public const float EyeRadius = 1.07f * F * EarChunk;
    public const float EyeGap = 2.26f * F * EarChunk;     // Mỗi mắt cách tâm
    public static readonly Color EyeColor = new Color32(0x3D, 0x27, 0x66, 255);

    private static readonly Dictionary<string, Sprite> cache = new Dictionary<string, Sprite>();

    // Chiều dài thanh = số ô - 1 khe giữa 2 block
    public static float Length(int cells) => cells - BlockArt.Gap;

    public static Sprite Get(ColorType color, int cells, float cellWorld) => Get(color, cells, cellWorld, false);

    internal static Sprite GetFrozen(ColorType color, int cells, Sprite original) =>
        Get(color, cells, PixelsPerCell / original.pixelsPerUnit, true);

    private static Sprite Get(ColorType color, int cells, float cellWorld, bool frozen)
    {
        string key = (frozen ? "Ice" : color.ToString()) + "|" + cells + "|" + cellWorld.ToString("0.0000");
        if (cache.TryGetValue(key, out Sprite cached) && cached != null) return cached;
        Sprite sprite = Bake(color, cells, cellWorld, frozen);
        cache[key] = sprite;
        return sprite;
    }

    private static Sprite Bake(ColorType color, int cells, float cellWorld, bool frozen)
    {
        BlockArt.GetColors(color, out Color top, out Color bottom, out Color stroke);
        if (frozen)
        {
            top = new Color32(242, 251, 255, 255);
            bottom = new Color32(201, 233, 255, 255);
            stroke = new Color32(79, 166, 232, 255);
        }
        float length = Length(cells);
        float half = Thickness * 0.5f;

        // Khung ảnh: rộng = thanh + viền kem, cao = từ đáy thanh tới đỉnh tai
        float padding = Halo + 2f / PixelsPerCell;
        float minX = -length * 0.5f - padding, maxX = length * 0.5f + padding;
        float minY = -half - padding, maxY = half + EarHeight + padding;
        int w = Mathf.CeilToInt((maxX - minX) * PixelsPerCell);
        int h = Mathf.CeilToInt((maxY - minY) * PixelsPerCell);
        float px = 1f / PixelsPerCell;

        float earX = length * 0.5f - Mathf.Min(length * EarFromEnd, EarMaxFromEnd);   // tâm 2 tai: ±earX

        var pixels = new Color32[w * h];
        for (int y = 0; y < h; y++)
        {
            for (int x = 0; x < w; x++)
            {
                var p = new Vector2(minX + (x + 0.5f) * px, minY + (y + 0.5f) * px);
                Color c = new Color(0, 0, 0, 0);

                // Tai (vẽ trước, nằm sau thanh): vòm nửa elip, viền màu đậm
                float earY = half - 1.5f * F * Chunk;   // chân tai lấn vào thanh 1.5px
                float ear = Mathf.Min(EarDistance(p - new Vector2(-earX, earY), -1f), EarDistance(p - new Vector2(earX, earY), 1f));
                // Ruột tai sáng ở đỉnh, đậm dần xuống chân như thanh cửa (giống Figma)
                Color earFill = Color.Lerp(top, bottom, Mathf.Clamp01(1f - (p.y - earY) / EarHeight));
                c = Over(c, stroke, Mathf.Clamp01(0.5f - (ear - EarStroke * 0.5f) / px));
                c = Over(c, earFill, Mathf.Clamp01(0.5f - (ear + EarStroke * 0.5f) / px));

                // Thanh viên thuốc
                float bar = PillDistance(p, length * 0.5f, half);
                float fromTop = (half - p.y) / Thickness;
                Color fill = Color.Lerp(top, bottom, Mathf.Clamp01(fromTop / 0.55f));
                c = Over(c, stroke, Mathf.Clamp01(0.5f - bar / px));
                c = Over(c, fill, Mathf.Clamp01(0.5f - (bar + Stroke) / px));

                pixels[y * w + x] = c;
            }
        }

        var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        tex.SetPixels32(pixels);
        tex.Apply(false, true);

        var pivot = new Vector2(-minX / (maxX - minX), -minY / (maxY - minY));
        Sprite sprite = Sprite.Create(tex, new Rect(0, 0, w, h), pivot, PixelsPerCell / cellWorld, 0, SpriteMeshType.FullRect);
        sprite.name = frozen ? "DoorArt_Ice" : "DoorArt_" + color;
        return sprite;
    }

    // Khoảng cách tới mép thanh bo tròn 2 đầu (nửa dài a, nửa dày r)
    private static float PillDistance(Vector2 p, float a, float r)
    {
        float x = Mathf.Max(Mathf.Abs(p.x) - (a - r), 0f);
        return new Vector2(x, p.y).magnitude - r;
    }

    // Tai: vòm nửa elip, tâm ở chân tai (q = điểm tính từ chân tai). Âm = bên trong tai.
    // Nửa dưới elip nằm trong thanh cửa nên bị thanh che. side giữ lại cho chỗ gọi (2 tai giống nhau).
    private static float EarDistance(Vector2 q, float side)
    {
        Vector2 r = new Vector2(EarWidth * 0.5f, EarHeight);
        float k = new Vector2(q.x / r.x, q.y / r.y).magnitude;
        return (k - 1f) * Mathf.Min(r.x, r.y);   // Gần đúng khoảng cách tới viền elip, đủ để làm mượt mép
    }

    // Chồng màu c2 (độ phủ a) lên c
    private static Color Over(Color c, Color c2, float a)
    {
        if (a <= 0f) return c;
        float outA = a + c.a * (1f - a);
        Color rgb = (c2 * a + c * c.a * (1f - a)) / Mathf.Max(outA, 0.0001f);
        rgb.a = outA;
        return rgb;
    }
}
