#if UNITY_EDITOR
using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;

// Đổi toàn bộ chữ TextMeshPro sang font Figma: Baloo 2 ExtraBold (giấy phép OFL, file Assets/_Projects/Fonts).
// Màu chữ + viền lấy theo Figma, mỗi màu viền là 1 material riêng (TMP để màu viền trong material).
// Menu: Tools > Meowgical > Apply Baloo Font. Chạy lại bao nhiêu lần cũng được.
public static class BalooFontSetup
{
    private const string Folder = "Assets/_Projects/Fonts";
    private const string TtfPath = Folder + "/Baloo2-ExtraBold.ttf";
    private const string FontAssetPath = Folder + "/Baloo2-ExtraBold SDF.asset";

    private static readonly Color White = Color.white;
    private static readonly Color Ink = new Color32(61, 39, 102, 255);      // Chữ tím đậm (Level, số level, số coin)
    private static readonly Color Gold = new Color32(255, 216, 107, 255);   // Chữ "Timer"

    [MenuItem("Tools/Meowgical/Apply Baloo Font")]
    public static void Apply()
    {
        TMP_FontAsset font = GetOrCreateFontAsset();
        if (font == null) return;

        // Viền theo Figma (stroke OUTSIDE 2-3px)
        Material plain = GetMaterial(font, "Plain", Color.clear, 0f);
        Material green = GetMaterial(font, "Green Outline", new Color32(46, 154, 98, 255), 0.28f);
        Material orange = GetMaterial(font, "Orange Outline", new Color32(200, 106, 30, 255), 0.28f);
        Material purple = GetMaterial(font, "Purple Outline", new Color32(115, 86, 201, 255), 0.28f);
        Material deepPurple = GetMaterial(font, "Deep Purple Outline", new Color32(75, 47, 150, 255), 0.32f);

        int count = 0;
        foreach (TMP_Text t in Object.FindObjectsByType<TMP_Text>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            Undo.RecordObject(t, "Baloo font");
            t.font = font;
            t.fontStyle = FontStyles.Normal;   // Font đã là ExtraBold, không cần in đậm giả

            string n = t.gameObject.name;
            string parent = t.transform.parent != null ? t.transform.parent.name : "";
            string txt = t.text.Trim();

            Material mat = plain;
            Color color = White;
            if (n == "LevelLabel" || n == "LevelText") color = Ink;
            else if (n == "TimerLabel") color = Gold;
            else if (n == "Title") mat = deepPurple;                                   // PAUSED
            else if (txt.StartsWith("Level") || parent.Contains("Play")) mat = green;   // Nút chơi ở Main menu
            else if (txt.StartsWith("Restart")) mat = orange;
            else if (txt.StartsWith("Next")) mat = purple;

            t.fontSharedMaterial = mat;
            t.color = color;
            EditorUtility.SetDirty(t);
            count++;
        }

        EditorSceneManager.MarkAllScenesDirty();
        Debug.Log($"Đã đổi {count} chữ sang Baloo 2 ExtraBold");
    }

    private static TMP_FontAsset GetOrCreateFontAsset()
    {
        var existing = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontAssetPath);
        if (existing != null) return existing;

        var ttf = AssetDatabase.LoadAssetAtPath<Font>(TtfPath);
        if (ttf == null) { Debug.LogError("Thiếu font: " + TtfPath); return null; }

        // Font động: chữ nào cần thì tự thêm vào atlas, sampling 90, padding 12 đủ chỗ cho viền dày
        TMP_FontAsset fa = TMP_FontAsset.CreateFontAsset(ttf, 90, 12, GlyphRenderMode.SDFAA, 1024, 1024,
            AtlasPopulationMode.Dynamic, true);
        fa.name = "Baloo2-ExtraBold SDF";
        AssetDatabase.CreateAsset(fa, FontAssetPath);

        fa.atlasTexture.name = fa.name + " Atlas";
        AssetDatabase.AddObjectToAsset(fa.atlasTexture, fa);
        fa.material.name = fa.name + " Material";
        AssetDatabase.AddObjectToAsset(fa.material, fa);

        // Nạp sẵn chữ hay dùng để atlas lưu kèm asset
        fa.TryAddCharacters(" !\"#%&'()*+,-./0123456789:;?ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz");
        EditorUtility.SetDirty(fa);
        AssetDatabase.SaveAssets();
        return fa;
    }

    private static readonly Dictionary<string, Material> cache = new Dictionary<string, Material>();

    private static Material GetMaterial(TMP_FontAsset font, string label, Color outline, float width)
    {
        string path = $"{Folder}/Baloo2 - {label}.mat";
        var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat == null)
        {
            mat = new Material(font.material);
            AssetDatabase.CreateAsset(mat, path);
        }
        mat.CopyPropertiesFromMaterial(font.material);   // Luôn trỏ đúng atlas của font
        mat.SetColor(ShaderUtilities.ID_OutlineColor, outline);
        mat.SetFloat(ShaderUtilities.ID_OutlineWidth, width);
        mat.SetFloat(ShaderUtilities.ID_FaceDilate, width);   // Đẩy viền ra ngoài, nét chữ giữ nguyên độ dày như Figma (OUTSIDE)
        if (width > 0f) mat.EnableKeyword("OUTLINE_ON"); else mat.DisableKeyword("OUTLINE_ON");
        EditorUtility.SetDirty(mat);
        return mat;
    }
}
#endif
