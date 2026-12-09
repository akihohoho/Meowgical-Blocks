using System.Collections.Generic;
using UnityEngine;

// Vẽ hình block theo Figma bằng code: 1 ảnh cho cả block (không kéo giãn 1 ô).
// Số đo lấy từ file SVG của Figma (block 2x2 "Block Blue 5", 1 ô = 40.2px), đổi sang đơn vị ô C:
//   khe giữa 2 block G = 0.077C (mỗi block lùi vào G/2), bo góc ngoài 0.21C, bo góc trong (góc lõm) 0.12C
//   viền trong 2.4px màu đậm (hiệu ứng quầng trắng trong Figma gần như không hiện nên bỏ),
//   gradient: màu sáng ở đỉnh -> màu gốc ở 55% chiều cao rồi giữ nguyên,
//   dải đáy cao 6.25px màu viền 22%.
// Dấu chân mèo là sprite riêng (Paw) đặt ở IconCenter, không vẽ vào ảnh block để khỏi bị kéo theo khối.
// Ảnh làm 1 lần cho mỗi (hình + màu) rồi dùng lại.
public static class BlockArt
{
    private const int PixelsPerCell = 96;      // Độ nét: 1 ô = 96 px
    public const float Gap = 0.077f;           // Khe giữa 2 block
    public const float OuterRadius = 0.21f;
    public const float InnerRadius = 0.12f;
    private const float Stroke = 2.4f / 40.2f;     // Viền trong
    private const float Band = 6.25f / 40.2f;      // Dải đáy
    private const float BandAlpha = 0.22f;
    private const float PawAlpha = 0.55f;
    private const float PawScale = 1f / 40.2f;     // Dấu chân vẽ theo px Figma (rộng 13.4px)

    private static readonly Dictionary<string, Sprite> cache = new Dictionary<string, Sprite>();

    // Màu Figma: gradient trên -> dưới và màu viền/độ dày.
    // Figma có 6 màu block; các màu game có thêm (DarkBlue, DarkGreen, Cyan, Pink) pha cùng kiểu.
    public static void GetColors(ColorType type, out Color top, out Color bottom, out Color stroke)
    {
        switch (type)
        {
            case ColorType.Yellow:     Set("FFE899", "FFD54F", "C79A1A", out top, out bottom, out stroke); break;
            case ColorType.Orange:     Set("FFC68C", "FFA04A", "C86A1E", out top, out bottom, out stroke); break;
            case ColorType.Red:        Set("FA8477", "D7433B", "98282B", out top, out bottom, out stroke); break;
            case ColorType.Pink:       Set("FFC1DB", "F675A1", "B43F69", out top, out bottom, out stroke); break;
            case ColorType.Purple:     Set("BCA2EB", "754AB9", "4D3286", out top, out bottom, out stroke); break; // Figma "Lav"
            case ColorType.LightBlue:  Set("A3DBFF", "5BBDFF", "2C82C9", out top, out bottom, out stroke); break; // Figma "Blue"
            case ColorType.DarkBlue:   Set("9DB0FF", "5C77F0", "2F45B0", out top, out bottom, out stroke); break;
            case ColorType.LightGreen: Set("D7F69B", "AAE66B", "65962E", out top, out bottom, out stroke); break; // Figma "Green"
            case ColorType.DarkGreen:  Set("579D7C", "246753", "174D3C", out top, out bottom, out stroke); break;
            case ColorType.Cyan:       Set("A6F2F2", "4FD8DC", "1F989C", out top, out bottom, out stroke); break;
            default:                   Set("B4B0C2", "8E8A9C", "5E5A6E", out top, out bottom, out stroke); break; // Grey
        }
    }

    // Màu chính của block (dùng cho cửa, hiệu ứng...)
    public static Color Base(ColorType type)
    {
        GetColors(type, out _, out Color bottom, out _);
        return bottom;
    }

    // Lấy (hoặc vẽ mới) sprite cho block. Gốc toạ độ sprite = tâm ô (0,0) của block.
    // cellWorld = bề rộng 1 ô lưới ngoài scene (khoảng cách tâm 2 ô)
    // inset: lùi mép vào thêm bao nhiêu ô (dùng cho lớp trong của khối Layer)
    public static Sprite Get(List<Vector2Int> cells, ColorType color, float cellWorld, float inset = 0f)
    {
        string key = color + "|" + cellWorld.ToString("0.0000") + "|" + inset.ToString("0.000");
        foreach (Vector2Int c in cells) key += "|" + c.x + "," + c.y;
        if (cache.TryGetValue(key, out Sprite cached) && cached != null) return cached;

        GetColors(color, out Color top, out Color bottom, out Color stroke);
        Sprite sprite = Bake(cells, color.ToString(), top, bottom, stroke, cellWorld, inset, false);
        cache[key] = sprite;
        return sprite;
    }

    // Giống Get nhưng tự chọn màu (vd khối băng: xanh nhạt trong suốt). gloss = vẽ thêm vệt sáng chéo như mặt kính
    public static Sprite GetCustom(List<Vector2Int> cells, string name, Color top, Color bottom, Color stroke,
        float cellWorld, float inset = 0f, bool gloss = false)
    {
        string key = name + "|" + cellWorld.ToString("0.0000") + "|" + inset.ToString("0.000") + "|" + gloss;
        foreach (Vector2Int c in cells) key += "|" + c.x + "," + c.y;
        if (cache.TryGetValue(key, out Sprite cached) && cached != null) return cached;

        Sprite sprite = Bake(cells, name, top, bottom, stroke, cellWorld, inset, gloss);
        cache[key] = sprite;
        return sprite;
    }

    private static Sprite Bake(List<Vector2Int> cells, string name, Color top, Color bottom, Color stroke,
        float cellWorld, float inset, bool gloss)
    {
        var set = new HashSet<Vector2Int>(cells);
        int minX = int.MaxValue, minY = int.MaxValue, maxX = int.MinValue, maxY = int.MinValue;
        foreach (Vector2Int c in cells)
        {
            minX = Mathf.Min(minX, c.x); maxX = Mathf.Max(maxX, c.x);
            minY = Mathf.Min(minY, c.y); maxY = Mathf.Max(maxY, c.y);
        }

        int w = (maxX - minX + 1) * PixelsPerCell;
        int h = (maxY - minY + 1) * PixelsPerCell;
        float px = 1f / PixelsPerCell;    // 1 pixel tính theo ô
        float bottomY = minY - 0.5f, height = maxY - minY + 1f;   // đáy và chiều cao khung bao block

        var pixels = new Color32[w * h];
        for (int y = 0; y < h; y++)
        {
            for (int x = 0; x < w; x++)
            {
                // Toạ độ tâm pixel, đơn vị ô, ô (0,0) có tâm ở gốc
                var p = new Vector2(minX - 0.5f + (x + 0.5f) * px, minY - 0.5f + (y + 0.5f) * px);

                float d = ShapeDistance(set, p, -Gap * 0.5f - inset, Mathf.Max(OuterRadius - inset, 0.05f), InnerRadius + inset);   // < 0: nằm trong block
                float shape = Mathf.Clamp01(0.5f - d / px);
                if (shape <= 0f) { pixels[y * w + x] = new Color32(0, 0, 0, 0); continue; }

                // 1. Gradient: đỉnh màu sáng, tới 55% chiều cao (tính từ trên) là màu gốc
                float fromTop = (bottomY + height - p.y) / height;
                Color c = Color.Lerp(top, bottom, Mathf.Clamp01(fromTop / 0.55f));

                // 2. Viền trong màu đậm
                c = Color.Lerp(c, stroke, Mathf.Clamp01(0.5f + (d + Stroke) / px));

                // 3. Dải đáy (màu viền mờ) ở hàng dưới cùng
                c = Color.Lerp(c, stroke, BandAlpha * Mathf.Clamp01(0.5f - (p.y - bottomY - Band) / px));

                // 4. Vệt sáng chéo (mặt băng/kính): 2 dải trắng song song nghiêng 45 độ, lặp lại mỗi 1.6 ô
                if (gloss && d < -Stroke)
                {
                    float u = Mathf.Repeat(p.x + p.y, 1.6f);
                    float streak = Mathf.Max(Band01(u, 0.25f, 0.16f), Band01(u, 0.55f, 0.06f));
                    c = Color.Lerp(c, Color.white, 0.55f * streak);
                }

                c.a *= shape;
                pixels[y * w + x] = c;
            }
        }

        var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        tex.filterMode = FilterMode.Bilinear;
        tex.SetPixels32(pixels);
        tex.Apply(false, true);   // true: xoá bản trên RAM, chỉ giữ trên GPU

        // Pivot đặt ở tâm ô (0,0) để vị trí sprite khớp vị trí block
        var pivot = new Vector2((0 - minX + 0.5f) / (maxX - minX + 1f), (0 - minY + 0.5f) / (maxY - minY + 1f));
        Sprite sprite = Sprite.Create(tex, new Rect(0, 0, w, h), pivot, PixelsPerCell / cellWorld, 0, SpriteMeshType.FullRect);
        sprite.name = "BlockArt_" + name;
        return sprite;
    }

    // 1 nếu u nằm trong dải [start, start+width] (mép mượt), ngược lại 0
    private static float Band01(float u, float start, float width)
    {
        const float soft = 0.02f;
        return Mathf.Clamp01((u - start) / soft) * Mathf.Clamp01((start + width - u) / soft);
    }

    // Khoảng cách có dấu từ điểm p tới mép hình ghép từ các ô (âm = bên trong). Đơn vị: ô.
    // edge: mép hình lệch khỏi đường lưới bao nhiêu (âm = lùi vào như block, dương = nới ra như sàn board)
    // Chỉ cần xét 4 ô quanh góc lưới gần p nhất, vì mọi chỗ bo/khe đều nhỏ hơn nửa ô.
    public static float ShapeDistance(HashSet<Vector2Int> set, Vector2 p, float edge, float outerR, float innerR)
    {
        // Góc lưới gần p nhất (các góc lưới nằm ở toạ độ x.5), 4 ô quanh nó là fx..fx+1, fy..fy+1
        int fx = Mathf.FloorToInt(p.x);
        int fy = Mathf.FloorToInt(p.y);
        Vector2 v = new Vector2(fx + 0.5f, fy + 0.5f);
        Vector2 q = p - v;   // nằm trong [-0.5, 0.5]

        bool a = set.Contains(new Vector2Int(fx, fy));         // trái-dưới
        bool b = set.Contains(new Vector2Int(fx + 1, fy));     // phải-dưới
        bool c = set.Contains(new Vector2Int(fx, fy + 1));     // trái-trên
        bool e = set.Contains(new Vector2Int(fx + 1, fy + 1)); // phải-trên
        int count = (a ? 1 : 0) + (b ? 1 : 0) + (c ? 1 : 0) + (e ? 1 : 0);
        float g = -edge;

        if (count == 0) return 1f;
        if (count == 4) return -1f;
        if (count == 1)
        {
            // Góc lồi: lật để ô có mặt nằm ở trái-dưới
            Vector2 s = new Vector2(a || c ? 1f : -1f, a || b ? 1f : -1f);
            return ConvexCorner(new Vector2(q.x * s.x, q.y * s.y), g, outerR);
        }
        if (count == 2)
        {
            if (a && b) return q.y + g;     // 2 ô dưới: mép trên
            if (c && e) return -q.y + g;    // 2 ô trên: mép dưới
            if (a && c) return q.x + g;     // 2 ô trái: mép phải
            if (b && e) return -q.x + g;    // 2 ô phải: mép trái
            // 2 ô chéo nhau: mỗi ô 1 góc lồi riêng
            Vector2 s1 = a ? new Vector2(1f, 1f) : new Vector2(-1f, 1f);
            return Mathf.Min(ConvexCorner(new Vector2(q.x * s1.x, q.y * s1.y), g, outerR),
                             ConvexCorner(new Vector2(-q.x * s1.x, -q.y * s1.y), g, outerR));
        }
        // count == 3: góc lõm. Lật để ô trống nằm ở phải-trên
        Vector2 m;
        if (!a) m = new Vector2(-1f, -1f);
        else if (!b) m = new Vector2(1f, -1f);
        else if (!c) m = new Vector2(-1f, 1f);
        else m = new Vector2(1f, 1f);
        return ConcaveCorner(new Vector2(q.x * m.x, q.y * m.y), g, innerR);
    }

    // Ô chiếm phần trái-dưới, mép ở x = -g, y = -g, bo tròn bán kính r
    private static float ConvexCorner(Vector2 q, float g, float r)
    {
        Vector2 k = q - new Vector2(-g - r, -g - r);
        return Vector2.Max(k, Vector2.zero).magnitude + Mathf.Min(Mathf.Max(k.x, k.y), 0f) - r;
    }

    // Trống phần phải-trên (x > -g và y > -g), góc lõm bo bán kính r
    private static float ConcaveCorner(Vector2 q, float g, float r)
    {
        Vector2 k = new Vector2(-g + r - q.x, -g + r - q.y);
        float hole = Vector2.Max(k, Vector2.zero).magnitude + Mathf.Min(Mathf.Max(k.x, k.y), 0f) - r;
        return -hole;
    }

    // Chỗ đặt biểu tượng trên block (dấu chân, huy hiệu trục, số băng, chìa, khoá), đơn vị ô:
    //  - Khối chữ nhật đầy (1xN, 2x2, 2x3...): chính giữa khung bao
    //  - Khối lệch (L, T, S...): tâm của ô gần trọng tâm nhất; hoà nhau thì lấy ô có nhiều ô kề nhất
    // => biểu tượng không bao giờ nằm trên khe giữa 2 ô hay đè lên mép block
    public static Vector2 IconCenter(List<Vector2Int> cells)
    {
        Vector2 centroid = Vector2.zero;
        int minX = int.MaxValue, minY = int.MaxValue, maxX = int.MinValue, maxY = int.MinValue;
        foreach (Vector2Int c in cells)
        {
            centroid += (Vector2)c;
            minX = Mathf.Min(minX, c.x); maxX = Mathf.Max(maxX, c.x);
            minY = Mathf.Min(minY, c.y); maxY = Mathf.Max(maxY, c.y);
        }
        centroid /= cells.Count;

        bool fullRectangle = (maxX - minX + 1) * (maxY - minY + 1) == cells.Count;
        if (fullRectangle) return new Vector2((minX + maxX) * 0.5f, (minY + maxY) * 0.5f);

        var set = new HashSet<Vector2Int>(cells);
        Vector2Int best = cells[0];
        float bestDist = float.MaxValue;
        int bestNeighbours = -1;
        foreach (Vector2Int c in cells)
        {
            float dist = ((Vector2)c - centroid).sqrMagnitude;
            int neighbours = Neighbours(set, c);
            bool closer = dist < bestDist - 0.0001f;
            bool tie = Mathf.Abs(dist - bestDist) <= 0.0001f && neighbours > bestNeighbours;
            if (closer || tie) { best = c; bestDist = dist; bestNeighbours = neighbours; }
        }
        return best;
    }

    private static int Neighbours(HashSet<Vector2Int> set, Vector2Int c)
    {
        int n = 0;
        if (set.Contains(c + Vector2Int.left)) n++;
        if (set.Contains(c + Vector2Int.right)) n++;
        if (set.Contains(c + Vector2Int.up)) n++;
        if (set.Contains(c + Vector2Int.down)) n++;
        return n;
    }

    // Sprite dấu chân mèo (màu viền 55%) theo SVG Figma, vẽ 1 lần cho mỗi màu. Luôn dựng đứng, không xoay
    private static readonly Dictionary<ColorType, Sprite> paws = new Dictionary<ColorType, Sprite>();
    public static Sprite Paw(ColorType color)
    {
        if (paws.TryGetValue(color, out Sprite cached) && cached != null) return cached;
        GetColors(color, out _, out _, out Color stroke);

        const int size = 64;                  // ảnh vuông 64px, dấu chân rộng ~13.4px Figma
        float scale = 14f / size;             // 1 pixel ảnh = bao nhiêu px Figma
        var pixels = new Color32[size * size];
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                // Toạ độ theo ô (PawCoverage dùng đơn vị ô), gốc ở tâm ảnh
                var q = new Vector2((x + 0.5f - size * 0.5f) * scale * PawScale, (y + 0.5f - size * 0.5f) * scale * PawScale);
                Color c = stroke;
                c.a = PawAlpha * PawCoverage(q, scale * PawScale);
                pixels[y * size + x] = c;
            }
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        tex.SetPixels32(pixels);
        tex.Apply(false, true);
        Sprite sprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
        sprite.name = "Paw_" + color;
        paws[color] = sprite;
        return sprite;
    }

    // Dấu chân theo SVG Figma (13.4 x 12.5 px): 1 đệm hình bầu dục + 4 ngón tròn. Trả về độ phủ 0..1
    private static float PawCoverage(Vector2 q, float px)
    {
        // Đổi sang px Figma, gốc ở góc trên trái hình dấu chân, trục y hướng xuống
        Vector2 f = new Vector2(q.x / PawScale + 6.72f, -q.y / PawScale + 6.23f);
        float pxF = px / PawScale;
        float d = Ellipse(f, new Vector2(6.72f, 9.01f), new Vector2(4.2f, 3.44f));
        d = Mathf.Min(d, (f - new Vector2(1.76f, 5.19f)).magnitude - 1.76f);
        d = Mathf.Min(d, (f - new Vector2(4.81f, 1.76f)).magnitude - 1.76f);
        d = Mathf.Min(d, (f - new Vector2(8.63f, 1.76f)).magnitude - 1.76f);
        d = Mathf.Min(d, (f - new Vector2(11.69f, 5.19f)).magnitude - 1.76f);
        return Mathf.Clamp01(0.5f - d / pxF);
    }

    // Khoảng cách gần đúng tới mép hình bầu dục (đủ dùng cho hình nhỏ)
    private static float Ellipse(Vector2 p, Vector2 center, Vector2 radius)
    {
        Vector2 k = new Vector2((p.x - center.x) / radius.x, (p.y - center.y) / radius.y);
        return (k.magnitude - 1f) * Mathf.Min(radius.x, radius.y);
    }

    private static void Set(string t, string b, string s, out Color top, out Color bottom, out Color stroke)
    {
        ColorUtility.TryParseHtmlString("#" + t, out top);
        ColorUtility.TryParseHtmlString("#" + b, out bottom);
        ColorUtility.TryParseHtmlString("#" + s, out stroke);
    }
}
