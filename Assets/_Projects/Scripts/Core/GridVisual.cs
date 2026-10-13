using UnityEngine;

public static class GridVisual
{
    public static void FitToCell(GameObject obj, float cellSize)
    {
        SpriteRenderer sprite = obj.GetComponent<SpriteRenderer>();
        if (sprite == null || sprite.sprite == null)
        {
            return;
        }
        float spriteHeight =  sprite.sprite.bounds.size.y;
        float spriteWidth = sprite.sprite.bounds.size.x;

        float scaleX = cellSize / spriteWidth;
        float scaleY = cellSize / spriteHeight;

        obj.transform.localScale = new Vector3(scaleX, scaleY, 1f);
    }

    // [FIX #5] Scale sprite theo kích thước world bất kỳ (dùng cho door trải dài nhiều cell)
    public static void FitToSize(GameObject obj, Vector2 worldSize)
    {
        SpriteRenderer sprite = obj.GetComponent<SpriteRenderer>();
        if (sprite == null || sprite.sprite == null)
        {
            return;
        }
        Vector3 spriteSize = sprite.sprite.bounds.size;
        obj.transform.localScale = new Vector3(worldSize.x / spriteSize.x, worldSize.y / spriteSize.y, 1f);
    }
}
