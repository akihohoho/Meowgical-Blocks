#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

// Mochi ở Main menu, tách thành:
//   Mochi_+_gối_sao   (Image = gối 008e, đứng yên, giữ nguyên vị trí/kích thước cũ)
//     └ Meo           (vùng từ đường cắt trở lên, pivot ở đáy, có SitBounce -> cả con mèo nhún)
//         ├ Mochi_tai_trai  (EarTwitch)   vẽ trước => nằm SAU thân
//         ├ Mochi_tai_phai  (EarTwitch)
//         └ Than            (ảnh mèo 008d, không tai) vẽ sau cùng => che chân tai
// Tai là con của Meo nên nhún theo mèo. Mọi ảnh cùng khung 1488x1192 nên đặt chồng lên là khớp.
// Menu: Tools > Meowgical > Mochi Ears Setup. Chạy lại bao nhiêu lần cũng được.
public static class MochiEarsSetup
{
    private const string Dir = "Assets/_Projects/Sprites/Meogical_UI_Full/04_MainMenu/png/";
    private const string OldPath = Dir + "008_Mochi_goi_sao.png";
    private const string OldBodyPath = Dir + "008a_Mochi_than.png";
    private const string CatPath = Dir + "008d_Mochi_meo.png";
    private const string PillowPath = Dir + "008e_Mochi_goi.png";
    private const string EarLPath = Dir + "008b_Mochi_tai_trai.png";
    private const string EarRPath = Dir + "008c_Mochi_tai_phai.png";

    // Đường cắt mèo/gối, tính từ đáy khung (0..1): ảnh cao 1192, cắt ở hàng 902 tính từ trên
    private const float Cut = (1192f - 902f) / 1192f;

    // Chân tai trong khung ảnh gốc (0..1, gốc ở góc dưới trái)
    private static readonly Vector2 EarLPivot = new Vector2(0.3384f, 0.660f);
    private static readonly Vector2 EarRPivot = new Vector2(0.6613f, 0.660f);

    [MenuItem("Tools/Meowgical/Mochi Ears Setup")]
    public static void Apply()
    {
        foreach (string p in new[] { CatPath, PillowPath, EarLPath, EarRPath }) MakeSprite(p);

        Sprite oldSprite = AssetDatabase.LoadAssetAtPath<Sprite>(OldPath);
        Sprite oldBody = AssetDatabase.LoadAssetAtPath<Sprite>(OldBodyPath);
        Sprite pillow = AssetDatabase.LoadAssetAtPath<Sprite>(PillowPath);
        if (pillow == null) { Debug.LogError("Không tải được " + PillowPath); return; }

        Image mochi = null;
        foreach (Image img in Object.FindObjectsByType<Image>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            if (img.name == "Mochi_+_gối_sao" || img.sprite == oldSprite || img.sprite == oldBody) { mochi = img; break; }
        if (mochi == null) { Debug.LogError("Không tìm thấy ảnh Mochi trong scene đang mở"); return; }

        // Dọn bản cũ: SitBounce trên ảnh gộp, 2 tai nằm ngang hàng với Mochi
        SitBounce old = mochi.GetComponent<SitBounce>();
        if (old != null) Undo.DestroyObjectImmediate(old);
        foreach (string n in new[] { "Mochi_tai_trai", "Mochi_tai_phai" })
        {
            Transform t = mochi.transform.parent.Find(n);
            if (t != null) Undo.DestroyObjectImmediate(t.gameObject);
        }

        Undo.RecordObject(mochi, "Mochi pillow sprite");
        mochi.sprite = pillow;

        // Nhóm mèo: từ đường cắt lên đỉnh khung, pivot ở đáy => SitBounce giữ đáy (đường cắt) đứng yên
        RectTransform cat = Child(mochi.transform, "Meo", false);
        cat.anchorMin = new Vector2(0f, Cut);
        cat.anchorMax = Vector2.one;
        cat.offsetMin = cat.offsetMax = Vector2.zero;
        cat.pivot = new Vector2(0.5f, 0f);
        cat.SetSiblingIndex(0); // trước hiệu ứng sparkle của UIParticleEmitter
        if (cat.GetComponent<SitBounce>() == null) Undo.AddComponent<SitBounce>(cat.gameObject);

        Ear(cat, "Mochi_tai_trai", EarLPath, EarLPivot, 1f).SetSiblingIndex(0);
        Ear(cat, "Mochi_tai_phai", EarRPath, EarRPivot, -1f).SetSiblingIndex(1);
        RectTransform body = FullFrame(Child(cat, "Than", true), new Vector2(0.5f, 0.5f));
        Image bodyImg = body.GetComponent<Image>();
        bodyImg.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(CatPath);
        bodyImg.raycastTarget = false;
        body.SetAsLastSibling();

        EditorSceneManager.MarkSceneDirty(mochi.gameObject.scene);
        Debug.Log("Mochi: gối đứng yên, mèo + tai nhún chung, tai nằm sau thân. Nhớ Ctrl+S để lưu scene.");
    }

    private static RectTransform Ear(RectTransform cat, string name, string spritePath, Vector2 pivot, float outward)
    {
        RectTransform rt = FullFrame(Child(cat, name, true), pivot);
        Image img = rt.GetComponent<Image>();
        img.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(spritePath);
        img.raycastTarget = false;

        EarTwitch twitch = rt.GetComponent<EarTwitch>();
        if (twitch == null) twitch = Undo.AddComponent<EarTwitch>(rt.gameObject);
        var so = new SerializedObject(twitch);
        so.FindProperty("outward").floatValue = outward;
        so.FindProperty("angle").floatValue = 24f;
        so.FindProperty("duration").floatValue = 0.5f;
        so.FindProperty("popScale").floatValue = 0.14f;
        so.ApplyModifiedProperties();
        return rt;
    }

    // Phủ đúng khung ảnh gốc (cả phần gối bên dưới đường cắt), để ảnh con chồng khít ảnh gối
    private static RectTransform FullFrame(RectTransform rt, Vector2 pivot)
    {
        float h = 1f - Cut;
        rt.anchorMin = new Vector2(0f, -Cut / h);
        rt.anchorMax = Vector2.one;
        rt.offsetMin = rt.offsetMax = Vector2.zero;
        rt.pivot = pivot; // anchor kéo giãn => đổi pivot không làm dời ảnh
        rt.localRotation = Quaternion.identity;
        rt.localScale = Vector3.one;
        return rt;
    }

    private static RectTransform Child(Transform parent, string name, bool image)
    {
        Transform t = parent.Find(name);
        GameObject go;
        if (t != null) go = t.gameObject;
        else
        {
            go = image
                ? new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image))
                : new GameObject(name, typeof(RectTransform));
            Undo.RegisterCreatedObjectUndo(go, "Create " + name);
            go.transform.SetParent(parent, false);
            go.layer = parent.gameObject.layer;
        }
        Undo.RecordObject(go.transform, "Place " + name);
        return (RectTransform)go.transform;
    }

    private static void MakeSprite(string path)
    {
        AssetDatabase.ImportAsset(path);
        var ti = AssetImporter.GetAtPath(path) as TextureImporter;
        if (ti == null) { Debug.LogError("Thiếu file " + path); return; }
        // Phải là Single: chế độ Multiple tự cắt sát ảnh -> ảnh bị kéo giãn ra cả khung
        if (ti.textureType == TextureImporterType.Sprite && ti.spriteImportMode == SpriteImportMode.Single
            && !ti.mipmapEnabled && ti.textureCompression == TextureImporterCompression.Uncompressed) return;
        ti.textureType = TextureImporterType.Sprite;
        ti.spriteImportMode = SpriteImportMode.Single;
        ti.alphaIsTransparency = true;
        ti.mipmapEnabled = false;
        ti.maxTextureSize = 2048;
        ti.textureCompression = TextureImporterCompression.Uncompressed;
        ti.SaveAndReimport();
    }
}
#endif
