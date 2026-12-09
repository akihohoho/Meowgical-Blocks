using System.Collections.Generic;
using TMPro;
using UnityEngine;

// Các hàm vẽ dùng chung cho cơ chế: huy hiệu (icon tròn), số đếm, lớp phủ bằng đúng hình khối.
// Chỉ lo phần HÌNH, không chứa luật chơi.
public static class MechanicVisual
{
    // Màu băng (Ice) và màu chữ số trên huy hiệu băng
    public static readonly Color IceColor = new Color(0.82f, 0.94f, 1f, 0.92f);
    public static readonly Color IceTextColor = new Color32(44, 130, 201, 255);

    private static Sprite circle;

    // Hình tròn trắng (vẽ bằng code, không cần file ảnh) để làm nền cho số đếm
    public static Sprite Circle
    {
        get
        {
            if (circle != null) return circle;
            const int size = 64;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = x + 0.5f - size / 2f, dy = y + 0.5f - size / 2f;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    float alpha = Mathf.Clamp01(size / 2f - d);          // Mép mượt 1 pixel
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
                }
            }
            tex.Apply();
            circle = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
            return circle;
        }
    }

    private static Sprite square;

    // Hình vuông trắng 1x1 đơn vị (dùng làm dải ruy băng, vệt sáng)
    public static Sprite Square
    {
        get
        {
            if (square != null) return square;
            var tex = new Texture2D(4, 4, TextureFormat.RGBA32, false);
            var pixels = new Color32[16];
            for (int i = 0; i < 16; i++) pixels[i] = new Color32(255, 255, 255, 255);
            tex.SetPixels32(pixels);
            tex.Apply();
            square = Sprite.Create(tex, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f), 4f);
            return square;
        }
    }

    // Khối băng (Figma "Ice"): giữ đúng hình khối, viền xanh và vệt sáng chéo.
    public static GameObject AddIceOverlay(BlockInstance block, string name, int sortingOrder)
    {
        Renderer blockMesh = FindBlockMesh(block);
        if (blockMesh == null) return null;
        float pitchX = block.CellSize * block.CellDistance.x, pitchY = block.CellSize * block.CellDistance.y;

        var go = new GameObject(name);
        go.layer = block.gameObject.layer;
        go.transform.SetParent(block.transform, false);
        go.transform.localScale = new Vector3(1f, pitchY / pitchX, 1f);
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = BlockArt.GetCustom(block.Shape, "Ice",
            new Color32(0xF2, 0xFB, 0xFF, 0xFF), new Color32(0xC9, 0xE9, 0xFF, 0xFF), new Color32(0x4F, 0xA6, 0xE8, 0xFF),
            pitchX, 0f, gloss: true);
        sr.sharedMaterial = blockMesh.sharedMaterial;
        sr.sortingLayerID = blockMesh.sortingLayerID;
        sr.sortingOrder = sortingOrder;
        return go;
    }

    // Tạo 1 hình con (huy hiệu) đặt ở vị trí localPos, rộng size đơn vị world
    public static SpriteRenderer AddSprite(Transform parent, string name, Sprite sprite, Vector3 localPos,
        float size, int sortingOrder, float angle = 0f)
    {
        var go = new GameObject(name);
        go.layer = parent.gameObject.layer;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPos;
        go.transform.localRotation = Quaternion.Euler(0f, 0f, angle);

        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.sortingOrder = sortingOrder;
        float scale = size / sprite.bounds.size.x;
        go.transform.localScale = new Vector3(scale, scale, 1f);
        return sr;
    }

    // Tạo chữ số (TextMeshPro trong thế giới game) đặt ở vị trí localPos
    public static TextMeshPro AddNumber(Transform parent, string name, Vector3 localPos, float height, Color color, int sortingOrder)
    {
        var go = new GameObject(name);
        go.layer = parent.gameObject.layer;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPos;

        var text = go.AddComponent<TextMeshPro>();
        text.alignment = TextAlignmentOptions.Center;
        text.fontStyle = FontStyles.Bold;
        text.color = color;
        text.fontSize = height * 10f;                 // TextMeshPro: cỡ chữ 10 ~ cao 1 đơn vị world
        text.rectTransform.sizeDelta = new Vector2(height * 2f, height * 1.4f);
        text.sortingOrder = sortingOrder;
        return text;
    }

    // Tạo lớp phủ có đúng hình khối (dùng cho băng phủ lên khối, lớp trong của Layer).
    // inset: thu nhỏ mép ngoài vào bao nhiêu (theo cỡ ô), các ô liền nhau vẫn liền
    public static GameObject AddShapeOverlay(BlockInstance block, string name, Sprite sprite, Color color,
        float inset, int sortingOrder)
    {
        Renderer blockMesh = FindBlockMesh(block);
        if (blockMesh == null || sprite == null) return null;

        // Giống cách BlockInstance dựng hình: ô nhỏ lại nhưng khoảng cách tâm các ô giữ nguyên
        float pitchX = block.CellSize * block.CellDistance.x, pitchY = block.CellSize * block.CellDistance.y;
        float size = block.CellSize * (1f - inset * 2f);
        Vector2 distance = new Vector2(pitchX / size, pitchY / size);
        Mesh mesh = BlockMergedMesh.Build(sprite, block.Shape, size, distance, color, new Vector2(0.5f, 0.5f));

        var go = new GameObject(name);
        go.layer = block.gameObject.layer;
        go.transform.SetParent(block.transform, false);
        go.AddComponent<MeshFilter>().sharedMesh = mesh;

        var renderer = go.AddComponent<MeshRenderer>();
        renderer.sharedMaterial = blockMesh.sharedMaterial;
        renderer.sortingLayerID = blockMesh.sortingLayerID;
        renderer.sortingOrder = sortingOrder;

        var props = new MaterialPropertyBlock();
        props.SetTexture("_MainTex", sprite.texture);
        props.SetColor("_RendererColor", Color.white);
        props.SetVector("_Flip", Vector4.one);
        renderer.SetPropertyBlock(props);
        return go;
    }

    // Hình chính của khối (mesh "MergedVisual" do BlockInstance tạo)
    // Lớp trong của khối Layer: vẽ đúng kiểu block Figma (BlockArt) bằng màu khác, mép lùi vào inset ô
    public static GameObject AddArtOverlay(BlockInstance block, string name, ColorType color, float inset, int sortingOrder)
    {
        Renderer blockMesh = FindBlockMesh(block);
        if (blockMesh == null) return null;
        float pitchX = block.CellSize * block.CellDistance.x, pitchY = block.CellSize * block.CellDistance.y;

        var go = new GameObject(name);
        go.layer = block.gameObject.layer;
        go.transform.SetParent(block.transform, false);
        go.transform.localScale = new Vector3(1f, pitchY / pitchX, 1f);
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = BlockArt.Get(block.Shape, color, pitchX, inset);
        sr.sharedMaterial = blockMesh.sharedMaterial;
        sr.sortingLayerID = blockMesh.sortingLayerID;
        sr.sortingOrder = sortingOrder;
        return go;
    }

    // Hình chính của block (sprite do BlockArt vẽ), dùng để lấy material / thứ tự vẽ
    public static Renderer FindBlockMesh(BlockInstance block)
    {
        Transform visual = block.transform.Find("MergedVisual");
        return visual != null ? visual.GetComponent<Renderer>() : null;
    }

    // Chỗ đặt huy hiệu: cùng quy tắc với dấu chân mèo (BlockArt.IconCenter)
    public static Vector3 CenterCellPosition(BlockInstance block)
    {
        Vector2 icon = BlockArt.IconCenter(block.Shape);
        float pitchX = block.CellSize * block.CellDistance.x, pitchY = block.CellSize * block.CellDistance.y;
        return new Vector3(icon.x * pitchX, icon.y * pitchY, 0f);
    }
}
