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
}
