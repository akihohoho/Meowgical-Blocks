using UnityEngine;

// [FIX #6] Map ColorType -> Color thật, dùng chung cho block và door
// Muốn đổi màu thì chỉnh trực tiếp các giá trị bên dưới
public static class ColorPalette
{
    public static Color GetColor(ColorType type)
    {
        switch (type)
        {
            case ColorType.Red:        return new Color32(231, 76, 60, 255);
            case ColorType.Yellow:     return new Color32(241, 196, 15, 255);
            case ColorType.Orange:     return new Color32(230, 126, 34, 255);
            case ColorType.LightBlue:  return new Color32(93, 173, 226, 255);
            case ColorType.DarkBlue:   return new Color32(40, 70, 160, 255);
            case ColorType.LightGreen: return new Color32(130, 224, 120, 255);
            case ColorType.DarkGreen:  return new Color32(30, 130, 76, 255);
            case ColorType.Purple:     return new Color32(142, 68, 173, 255);
            case ColorType.Pink:       return new Color32(255, 130, 190, 255);
            case ColorType.Cyan:       return new Color32(0, 210, 220, 255);
            default:                   return Color.white;
        }
    }

    public static void ApplyColor(GameObject obj, ColorType type)
    {
        SpriteRenderer sprite = obj.GetComponent<SpriteRenderer>();
        if (sprite != null)
        {
            sprite.color = GetColor(type);
        }
    }
}
