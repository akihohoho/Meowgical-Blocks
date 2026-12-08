using System.Collections.Generic;
using UnityEngine;

// Sprite theo style Figma, nằm trong Assets/_Projects/Resources/Skin
// Block_<Màu>, Door_<Màu>, Ear_<Màu>, Paw_<Màu>, Dot, Board_A, Board_B
// Nếu thiếu file thì trả về null -> code gọi tự dùng hình cũ
public static class BlockSkin
{
    private static readonly Dictionary<string, Sprite> cache = new Dictionary<string, Sprite>();

    public static Sprite Get(string name)
    {
        if (!cache.TryGetValue(name, out Sprite sprite))
        {
            sprite = Resources.Load<Sprite>("Skin/" + name);
            cache[name] = sprite;
        }
        return sprite;
    }

    public static Sprite Block(ColorType type) => Get("Block_" + type);
    public static Sprite Door(ColorType type) => Get("Door_" + type);
    public static Sprite Ear(ColorType type) => Get("Ear_" + type);
    public static Sprite Paw(ColorType type) => Get("Paw_" + type);
    public static Sprite Dot => Get("Dot");
    public static Sprite BoardA => Get("Board_A");
    public static Sprite BoardB => Get("Board_B");
    public static Sprite BoardFrame => Get("Board_Frame");

    // Tạo 1 sprite con, scale cho vừa kích thước world mong muốn
    public static SpriteRenderer AddChild(Transform parent, string name, Sprite sprite, Vector3 localPos,
        Vector2 worldSize, float angle, SpriteRenderer sortingFrom, int orderOffset)
    {
        GameObject go = new GameObject(name);
        go.layer = parent.gameObject.layer;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPos;
        go.transform.localRotation = Quaternion.Euler(0, 0, angle);

        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.sortingLayerID = sortingFrom.sortingLayerID;
        sr.sortingOrder = sortingFrom.sortingOrder + orderOffset;

        Vector3 size = sprite.bounds.size;
        Vector3 parentScale = parent.lossyScale;
        go.transform.localScale = new Vector3(
            worldSize.x / size.x / parentScale.x,
            worldSize.y / size.y / parentScale.y, 1f);
        return sr;
    }
}
