using System.Collections.Generic;
using UnityEngine;

// Vẽ board theo Figma bằng code: sàn kem caro + khung tím ôm theo hình bàn (không viền vàng, không đinh tán).
// Dùng chung công thức hình với BlockArt nên khe/bo góc của sàn khớp với block:
//   sàn nới ra ngoài đường lưới G/2, bo góc = bo góc block + G
// Đơn vị: 1 ô lưới. Ảnh làm 1 lần cho mỗi hình bàn rồi dùng lại (Restart không phải vẽ lại).
public static class BoardArt
{
    private const int PixelsPerCell = 64;
    private const float FrameWidth = 0.47f;      // Bề rộng khung tím quanh sàn (vừa chứa thanh cửa)
    private const float FrameBottom = 0.1f;      // Dải tối dày hơn ở đáy khung
    private const float FrameEdge = 0.035f;      // Đường viền tối mảnh ở mép ngoài khung

    private static readonly Color Floor = new Color32(0xFF, 0xF3, 0xD6, 255);
    private static readonly Color Checker = new Color32(0xF1, 0xD9, 0xA8, 255);
    private static readonly Color Frame = new Color32(0x4A, 0x34, 0x75, 255);
    private static readonly Color FrameDark = new Color32(0x2E, 0x1F, 0x52, 255);

    private static readonly Dictionary<string, Sprite> cache = new Dictionary<string, Sprite>();

    // cells: các ô chơi được. darkParity: ô (x+y)%2 == darkParity thì tô màu caro đậm.
    // Gốc toạ độ sprite = tâm ô (0,0); cellWorld = khoảng cách tâm 2 ô ngoài scene
    public static Sprite Get(HashSet<Vector2Int> cells, int darkParity, float cellWorld)
    {
        string key = darkParity + "|" + cellWorld.ToString("0.0000");
        var sorted = new List<Vector2Int>(cells);
        sorted.Sort((a, b) => a.x != b.x ? a.x.CompareTo(b.x) : a.y.CompareTo(b.y));
        foreach (Vector2Int c in sorted) key += "|" + c.x + "," + c.y;
        if (cache.TryGetValue(key, out Sprite cached) && cached != null) return cached;

        Sprite sprite = Bake(cells, darkParity, cellWorld);
        cache[key] = sprite;
        return sprite;
    }

    private static Sprite Bake(HashSet<Vector2Int> cells, int darkParity, float cellWorld)
    {
        int minX = int.MaxValue, minY = int.MaxValue, maxX = int.MinValue, maxY = int.MinValue;
        foreach (Vector2Int c in cells)
        {
            minX = Mathf.Min(minX, c.x); maxX = Mathf.Max(maxX, c.x);
            minY = Mathf.Min(minY, c.y); maxY = Mathf.Max(maxY, c.y);
        }

        // Ảnh rộng thêm 1 ô mỗi bên để chứa khung
        float left = minX - 1.5f, bottom = minY - 1.5f;
        int w = (maxX - minX + 3) * PixelsPerCell;
        int h = (maxY - minY + 3) * PixelsPerCell;
        float px = 1f / PixelsPerCell;

        float edge = BlockArt.Gap * 0.5f;                       // sàn nới ra G/2
        float outerR = BlockArt.OuterRadius + BlockArt.Gap;     // bo góc sàn
        float innerR = BlockArt.InnerRadius;

        var pixels = new Color32[w * h];
        for (int y = 0; y < h; y++)
        {
            for (int x = 0; x < w; x++)
            {
                var p = new Vector2(left + (x + 0.5f) * px, bottom + (y + 0.5f) * px);
                float d = BlockArt.ShapeDistance(cells, p, edge, outerR, innerR);   // < 0: trên sàn

                // Khung = vùng cách sàn không quá FrameWidth. Đáy khung dày hơn: xét thêm điểm dịch lên trên
                float dLow = BlockArt.ShapeDistance(cells, p + new Vector2(0f, FrameBottom), edge, outerR, innerR);
                float frameD = Mathf.Min(d, dLow) - FrameWidth;                      // < 0: trong khung
                float inFrame = Mathf.Clamp01(0.5f - frameD / px);
                if (inFrame <= 0f) { pixels[y * w + x] = new Color32(0, 0, 0, 0); continue; }

                // Màu khung: tím, phần dày ở đáy và mép ngoài tối hơn
                bool bottomBand = d - FrameWidth > 0f;
                Color c = bottomBand ? FrameDark : Frame;
                c = Color.Lerp(c, FrameDark, Mathf.Clamp01((frameD + FrameEdge) / px + 0.5f));

                // Sàn: caro theo ô gần nhất
                float onFloor = Mathf.Clamp01(0.5f - d / px);
                var cell = new Vector2Int(Mathf.RoundToInt(p.x), Mathf.RoundToInt(p.y));
                Color floor = (((cell.x + cell.y) % 2 + 2) % 2 == darkParity) ? Checker : Floor;
                c = Color.Lerp(c, floor, onFloor);

                c.a = inFrame;
                pixels[y * w + x] = c;
            }
        }

        var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        tex.filterMode = FilterMode.Bilinear;
        tex.SetPixels32(pixels);
        tex.Apply(false, true);

        var pivot = new Vector2((0f - left) / (maxX - minX + 3f), (0f - bottom) / (maxY - minY + 3f));
        Sprite sprite = Sprite.Create(tex, new Rect(0, 0, w, h), pivot, PixelsPerCell / cellWorld, 0, SpriteMeshType.FullRect);
        sprite.name = "BoardArt";
        return sprite;
    }
}
