using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;

// Vẽ khung board BÁM THEO HÌNH bàn chơi (thay cho ảnh khung chữ nhật cố định):
// - Mép ngoài / chỗ khuyết ở mép: khung tím + viền vàng chạy vòng theo hình, góc tự bo tròn.
// - Lỗ khoét ở giữa bàn: gờ vàng nâu của mặt bàn chạy quanh lỗ, bên trong là màu khung tím đậm.
// Cách làm: với mỗi pixel tính khoảng cách tới ô hợp lệ gần nhất, rồi tô màu theo "lát cắt" của khung Figma
// (đo từ ảnh Board_Frame: 1 ô = 100px, mép ngoài khung cách ô đầu tiên 62.8px).
//
// Tốc độ: phần tính pixel chạy được trên luồng phụ. LevelManager gọi Prewarm() lúc mở game để tính sẵn khung
// của mọi level trong lúc người chơi còn ở menu; bấm nút vào level thì chỉ còn tạo texture (vài ms).
// Ảnh đã tạo được giữ lại theo hình bàn, nên Restart / level cùng hình bàn không phải vẽ lại.
public static class BoardFrameBuilder
{
    private const float Margin = 0.628f;       // Bề dày khung tính từ mép ô ra ngoài (theo cỡ ô)
    private const float Pad = 0.75f;           // Chừa thêm quanh khung cho bóng đổ
    private const int PixelsPerCell = 80;
    // Mép mượt: mỗi pixel phủ một đoạn trên lát cắt khung (~1.25px Figma), lấy màu trung bình đoạn đó
    private const float Footprint = 100f / PixelsPerCell;

    private static readonly Color Cream = new Color32(255, 243, 214, 255);
    private static readonly Color Glow = new Color32(187, 140, 255, 71);
    private static readonly Color Gold = new Color32(245, 184, 58, 255);
    private static readonly Color GoldDark = new Color32(164, 123, 62, 255);
    private static readonly Color Navy = new Color32(30, 20, 70, 255);
    private static readonly Color PurpleLine = new Color32(91, 63, 168, 255);
    private static readonly Color PlateLine = new Color32(201, 164, 92, 255);
    private static readonly Color Shadow = new Color32(12, 6, 32, 255);
    private static readonly Color RivetLight = new Color32(255, 226, 140, 255);

    // Lát cắt khung Figma: dải màu i nằm trong [Limits[i-1], Limits[i]) (0 = mép ngoài cùng, 63 = bắt đầu mặt bàn)
    private static readonly float[] Limits = { 0f, 7f, 15.5f, 16.5f, 23f, 26f, 59.5f, 63f };
    private static readonly Color[] Bands = { Color.clear, Glow, Gold, GoldDark, Navy, PurpleLine, Navy, PlateLine, Cream };

    // Kết quả tính pixel (chưa phải texture, nên tạo được trên luồng phụ)
    private class Frame
    {
        public Color32[] pixels;
        public int width, height;
    }

    private static readonly Dictionary<string, Sprite> sprites = new Dictionary<string, Sprite>();          // Đã thành texture
    private static readonly ConcurrentDictionary<string, Task<Frame>> pending = new ConcurrentDictionary<string, Task<Frame>>(); // Đang/đã tính

    // Tính sẵn khung cho nhiều hình bàn trên luồng phụ (gọi lúc mở game)
    public static void Prewarm(IEnumerable<HashSet<Vector2Int>> shapes)
    {
        foreach (HashSet<Vector2Int> cells in shapes)
        {
            if (cells == null || cells.Count == 0) continue;
            var copy = new HashSet<Vector2Int>(cells);
            pending.GetOrAdd(Key(copy), _ => Task.Run(() => Compute(copy)));
        }
    }

    // validCells: các ô chơi được. Trả về sprite có tâm = tâm khung chữ nhật bao các ô, 1 ô = pitch đơn vị world
    public static Sprite Build(HashSet<Vector2Int> validCells, float pitch, out Vector2 centerCell)
    {
        Bounds(validCells, out Vector2Int min, out Vector2Int max);
        centerCell = (Vector2)(min + max) * 0.5f;

        string shape = Key(validCells);
        string key = shape + "|" + pitch;
        if (sprites.TryGetValue(key, out Sprite cached) && cached != null) return cached;

        // Đã tính sẵn (hoặc đang tính dở) thì lấy kết quả, chưa có thì tính luôn tại chỗ
        Frame frame = pending.TryGetValue(shape, out Task<Frame> task) ? task.Result : Compute(validCells);

        var tex = new Texture2D(frame.width, frame.height, TextureFormat.RGBA32, false)
        {
            wrapMode = TextureWrapMode.Clamp,
            filterMode = FilterMode.Bilinear,
        };
        tex.SetPixels32(frame.pixels);
        tex.Apply(false, true);
        Sprite sprite = Sprite.Create(tex, new Rect(0, 0, frame.width, frame.height), new Vector2(0.5f, 0.5f), PixelsPerCell / pitch);
        sprites[key] = sprite;
        pending.TryRemove(shape, out _);   // Đã có texture, bỏ mảng pixel cho nhẹ bộ nhớ
        return sprite;
    }

    private static string Key(HashSet<Vector2Int> cells)
    {
        var sorted = new List<Vector2Int>(cells);
        sorted.Sort((a, b) => a.x != b.x ? a.x.CompareTo(b.x) : a.y.CompareTo(b.y));
        return string.Join(";", sorted);
    }

    private static void Bounds(HashSet<Vector2Int> cells, out Vector2Int min, out Vector2Int max)
    {
        min = new Vector2Int(int.MaxValue, int.MaxValue);
        max = new Vector2Int(int.MinValue, int.MinValue);
        foreach (Vector2Int c in cells) { min = Vector2Int.Min(min, c); max = Vector2Int.Max(max, c); }
    }

    // ================= Tính pixel (không dùng API Unity nào cần luồng chính) =================

    // Dữ liệu riêng của 1 lần tính, để nhiều luồng tính song song không đè lên nhau
    private class Context
    {
        public bool[] grid;                 // Lưới ô hợp lệ dạng mảng (tra nhanh hơn HashSet rất nhiều)
        public bool[] holes;                // Ô là lỗ giữa bàn
        public int minX, minY, w, h;
        public readonly List<Vector2> rivets = new List<Vector2>();

        public bool Valid(int x, int y) => Get(grid, x, y);
        public bool Hole(int x, int y) => Get(holes, x, y);
        private bool Get(bool[] a, int x, int y)
        {
            int gx = x - minX, gy = y - minY;
            return gx >= 0 && gy >= 0 && gx < w && gy < h && a[gy * w + gx];
        }
    }

    private static Frame Compute(HashSet<Vector2Int> cells)
    {
        Bounds(cells, out Vector2Int min, out Vector2Int max);

        // Lưới chừa 2 ô mỗi bên để tra ô hàng xóm không bị tràn mảng
        var ctx = new Context { minX = min.x - 2, minY = min.y - 2, w = max.x - min.x + 5, h = max.y - min.y + 5 };
        ctx.grid = new bool[ctx.w * ctx.h];
        ctx.holes = new bool[ctx.w * ctx.h];
        foreach (Vector2Int c in cells) ctx.grid[(c.y - ctx.minY) * ctx.w + (c.x - ctx.minX)] = true;
        foreach (Vector2Int c in FindInnerHoles(cells, min, max)) ctx.holes[(c.y - ctx.minY) * ctx.w + (c.x - ctx.minX)] = true;

        // Đinh tán ở 4 góc ngoài (chỉ khi ô góc có thật), giống Figma
        AddRivet(ctx, new Vector2Int(min.x, min.y), new Vector2(-1, -1));
        AddRivet(ctx, new Vector2Int(max.x, min.y), new Vector2(1, -1));
        AddRivet(ctx, new Vector2Int(min.x, max.y), new Vector2(-1, 1));
        AddRivet(ctx, new Vector2Int(max.x, max.y), new Vector2(1, 1));

        float originX = min.x - 0.5f - Pad, originY = min.y - 0.5f - Pad;
        int w = Mathf.CeilToInt((max.x - min.x + 1 + Pad * 2) * PixelsPerCell);
        int h = Mathf.CeilToInt((max.y - min.y + 1 + Pad * 2) * PixelsPerCell);
        var pixels = new Color32[w * h];
        float edge = 1.5f / PixelsPerCell;   // Cách mép ô hơn ~1.5 pixel thì chắc chắn là mặt bàn
        Color32 cream = Cream;

        for (int j = 0; j < h; j++)
        {
            for (int i = 0; i < w; i++)
            {
                float u = originX + (i + 0.5f) / PixelsPerCell, v = originY + (j + 0.5f) / PixelsPerCell;
                int cx = Mathf.RoundToInt(u), cy = Mathf.RoundToInt(v);
                if (ctx.Valid(cx, cy) && Mathf.Abs(u - cx) < 0.5f - edge && Mathf.Abs(v - cy) < 0.5f - edge)
                {
                    pixels[j * w + i] = cream;
                    continue;
                }
                pixels[j * w + i] = Shade(ctx, u, v);
            }
        }
        return new Frame { pixels = pixels, width = w, height = h };
    }

    // Màu tại 1 pixel (toạ độ theo ô)
    private static Color32 Shade(Context ctx, float u, float v)
    {
        float d = Distance(ctx, u, v);
        if (d <= 0f) return Cream;                                  // Mặt bàn (ô đậm của caro vẽ riêng phía trên)

        foreach (Vector2 r in ctx.rivets)
        {
            float rd = Vector2.Distance(new Vector2(u, v), r);
            if (rd < 0.05f) return RivetLight;
            if (rd < 0.12f) return Gold;
            if (rd < 0.14f) return GoldDark;
        }

        float x = (Margin - d) * 100f;                              // Vị trí trên lát cắt khung Figma
        if (ctx.Hole(Mathf.RoundToInt(u), Mathf.RoundToInt(v)))
            x = Mathf.Max(x, 27f);                                  // Lỗ giữa bàn: chỉ hiện gờ mặt bàn + nền tím đậm

        float half = Footprint * 0.5f;
        if (x + half <= 0f)
        {
            // Ngoài khung: bóng đổ phía dưới
            float ds = Distance(ctx, u, v + 0.07f);
            return (Margin - ds) * 100f >= 7f ? Shadow : Color.clear;
        }
        return Average(x - half, x + half);
    }

    // Màu trung bình của lát cắt trong đoạn [a, b] (cộng kiểu premultiplied để mép trong suốt không bị viền đen)
    private static Color32 Average(float a, float b)
    {
        Color sum = Color.clear;
        float lo = float.NegativeInfinity;
        for (int i = 0; i < Bands.Length; i++)
        {
            float hi = i < Limits.Length ? Limits[i] : float.PositiveInfinity;
            float overlap = Mathf.Min(b, hi) - Mathf.Max(a, lo);
            if (overlap > 0f)
            {
                Color c = Bands[i];
                sum += new Color(c.r * c.a, c.g * c.a, c.b * c.a, c.a) * overlap;
            }
            lo = hi;
        }
        sum /= (b - a);
        return sum.a > 0.001f ? (Color32)new Color(sum.r / sum.a, sum.g / sum.a, sum.b / sum.a, sum.a) : default;
    }

    // Khoảng cách từ điểm tới ô hợp lệ gần nhất (0 nếu nằm trong ô). Chỉ cần xét các ô quanh điểm
    private static float Distance(Context ctx, float u, float v)
    {
        int cx = Mathf.RoundToInt(u), cy = Mathf.RoundToInt(v);
        float best = 99f;
        for (int x = cx - 1; x <= cx + 1; x++)
        {
            for (int y = cy - 1; y <= cy + 1; y++)
            {
                if (!ctx.Valid(x, y)) continue;
                float dx = Mathf.Max(Mathf.Abs(u - x) - 0.5f, 0f);
                float dy = Mathf.Max(Mathf.Abs(v - y) - 0.5f, 0f);
                float dist = Mathf.Sqrt(dx * dx + dy * dy);
                if (dist < best) best = dist;
            }
        }
        return best;
    }

    // Ô khoét nằm lọt trong bàn (không thông ra ngoài) = lỗ giữa bàn. Ô khuyết ở mép thì khung ôm vòng theo
    private static HashSet<Vector2Int> FindInnerHoles(HashSet<Vector2Int> cells, Vector2Int min, Vector2Int max)
    {
        var outside = new HashSet<Vector2Int>();
        var queue = new Queue<Vector2Int>();
        Vector2Int start = new Vector2Int(min.x - 1, min.y - 1);
        queue.Enqueue(start); outside.Add(start);
        Vector2Int[] dirs = { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right };
        while (queue.Count > 0)
        {
            Vector2Int c = queue.Dequeue();
            foreach (Vector2Int d in dirs)
            {
                Vector2Int n = c + d;
                if (n.x < min.x - 1 || n.x > max.x + 1 || n.y < min.y - 1 || n.y > max.y + 1) continue;
                if (cells.Contains(n) || outside.Contains(n)) continue;
                outside.Add(n);
                queue.Enqueue(n);
            }
        }
        var holes = new HashSet<Vector2Int>();
        for (int x = min.x; x <= max.x; x++)
            for (int y = min.y; y <= max.y; y++)
            {
                var c = new Vector2Int(x, y);
                if (!cells.Contains(c) && !outside.Contains(c)) holes.Add(c);
            }
        return holes;
    }

    private static void AddRivet(Context ctx, Vector2Int corner, Vector2 outward)
    {
        if (!ctx.Valid(corner.x, corner.y)) return;
        // Figma: tâm đinh cách mép ngoài khung 38px, tức lệch ra khỏi góc ô ~0.25 ô theo cả 2 trục
        ctx.rivets.Add((Vector2)corner + outward * (0.5f + 0.248f));
    }
}
