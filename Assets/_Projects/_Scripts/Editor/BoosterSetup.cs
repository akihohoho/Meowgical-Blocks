#if UNITY_EDITOR
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

// Nối sẵn MechanicManager, BoosterManager và 4 ô booster trong scene (chạy lại bao nhiêu lần cũng được).
// Thứ tự ô từ trái sang phải = thứ tự mở khoá: Hourglass, Magnet, Shuffle, Wand.
// Menu: Tools > Meowgical > Setup Boosters
public static class BoosterSetup
{
    private const string GP = "Assets/_Projects/Sprites/Meogical_UI_Full/01_Gameplay/png/";
    private const float SlotY = 1707f;                      // Tâm hàng booster (khung 1080x1920, tính từ trên xuống)
    private static readonly float[] SlotX = { 216f, 432f, 648f, 864f };

    [MenuItem("Tools/Meowgical/Setup Boosters")]
    public static void Setup()
    {
        ImportSprites();

        var level = Object.FindFirstObjectByType<LevelManager>(FindObjectsInactive.Include);
        var game = Object.FindFirstObjectByType<GameManager>(FindObjectsInactive.Include);
        var doors = Object.FindFirstObjectByType<DoorManager>(FindObjectsInactive.Include);
        var drag = Object.FindFirstObjectByType<DragController>(FindObjectsInactive.Include);
        var pause = Object.FindFirstObjectByType<PauseController>(FindObjectsInactive.Include);
        if (level == null || game == null || doors == null || pause == null) { Debug.LogError("Thiếu LevelManager / GameManager / DoorManager / PauseController"); return; }

        // Gắn 2 manager lên object gốc chứa LevelManager (object "Manager")
        GameObject host = level.transform.root.gameObject;
        var mechanics = GetOrAdd<MechanicManager>(host);
        var boosters = GetOrAdd<BoosterManager>(host);

        Transform row = pause.transform.Find("HUD/Boosters");
        Transform magnetBadge = row.Find("booster_Magnet_count");
        Transform magnetText = row.Find("MagnetCountText");
        Transform lockTag = row.Find("booster_Shuffle_lv_tag");
        Transform lockText = row.Find("ShuffleLockText");

        var so = new SerializedObject(boosters);
        so.FindProperty("gameManager").objectReferenceValue = game;
        so.FindProperty("levelManager").objectReferenceValue = level;
        so.FindProperty("doorManager").objectReferenceValue = doors;
        so.FindProperty("lockedSprite").objectReferenceValue = Load(GP + "044_booster_Shuffle.png");

        var slots = so.FindProperty("slots");
        slots.arraySize = 4;
        SetupSlot(slots.GetArrayElementAtIndex(0), row, BoosterType.Hourglass, "Hourglass", "038_booster_Hourglass.png", 2, 0, magnetBadge, magnetText, lockTag, lockText);
        SetupSlot(slots.GetArrayElementAtIndex(1), row, BoosterType.Magnet, "Magnet", "041_booster_Magnet.png", 4, 1, magnetBadge, magnetText, lockTag, lockText);
        SetupSlot(slots.GetArrayElementAtIndex(2), row, BoosterType.Shuffle, "Shuffle", "046_booster_Shuffle_open.png", BoosterManager.ShuffleUnlockLevel, 2, magnetBadge, magnetText, lockTag, lockText);
        SetupSlot(slots.GetArrayElementAtIndex(3), row, BoosterType.Wand, "Wand", "035_booster_Wand.png", 8, 3, magnetBadge, magnetText, lockTag, lockText);
        so.ApplyModifiedProperties();

        var mso = new SerializedObject(mechanics);
        mso.FindProperty("gameManager").objectReferenceValue = game;
        mso.ApplyModifiedProperties();

        if (drag != null)
        {
            var dso = new SerializedObject(drag);
            dso.FindProperty("boosterManager").objectReferenceValue = boosters;
            dso.ApplyModifiedProperties();
        }

        SetDefaultFont();
        EditorSceneManager.MarkSceneDirty(host.scene);
        Debug.Log("Đã nối Boosters + MechanicManager");
    }

    // 1 ô: nút + hình, huy hiệu số lượt, nhãn khoá. Thiếu thì nhân bản từ ô có sẵn
    private static void SetupSlot(SerializedProperty slot, Transform row, BoosterType type, string name, string sprite,
        int unlockLevel, int index, Transform badgeSource, Transform countSource, Transform tagSource, Transform tagTextSource)
    {
        float x = SlotX[index];
        Transform icon = row.Find("booster_" + name);
        if (icon.GetComponent<Button>() == null) Undo.AddComponent<Button>(icon.gameObject);
        if (icon.GetComponent<ButtonBounce>() == null) Undo.AddComponent<ButtonBounce>(icon.gameObject);

        Transform badge = row.Find("booster_" + name + "_count") ?? Clone(badgeSource, "booster_" + name + "_count");
        Transform count = row.Find(name + "CountText") ?? Clone(countSource, name + "CountText");
        Transform tag = row.Find("booster_" + name + "_lv_tag") ?? Clone(tagSource, "booster_" + name + "_lv_tag");
        Transform tagText = row.Find(name + "LockText") ?? Clone(tagTextSource, name + "LockText");

        Place(icon, x, SlotY);
        Place(badge, x + 60f, SlotY + 54f);
        Place(count, x + 60f, SlotY + 54f);
        Place(tag, x, SlotY + 75f);
        Place(tagText, x, SlotY + 75f);

        slot.FindPropertyRelative("type").enumValueIndex = (int)type;
        slot.FindPropertyRelative("unlockLevel").intValue = unlockLevel;
        slot.FindPropertyRelative("button").objectReferenceValue = icon.GetComponent<Button>();
        slot.FindPropertyRelative("icon").objectReferenceValue = icon.GetComponent<Image>();
        slot.FindPropertyRelative("openSprite").objectReferenceValue = Load(GP + sprite);
        slot.FindPropertyRelative("countBadge").objectReferenceValue = badge.gameObject;
        slot.FindPropertyRelative("countText").objectReferenceValue = count.GetComponent<TMP_Text>();
        slot.FindPropertyRelative("lockTag").objectReferenceValue = tag.gameObject;
        slot.FindPropertyRelative("lockText").objectReferenceValue = tagText.GetComponent<TMP_Text>();
    }

    private static Transform Clone(Transform source, string newName)
    {
        GameObject go = Object.Instantiate(source.gameObject, source.parent);
        go.name = newName;
        Undo.RegisterCreatedObjectUndo(go, "Clone " + newName);
        return go.transform;
    }

    // Đặt tâm tại (x, y) tính từ góc trên trái khung cha, giữ nguyên kích thước
    private static void Place(Transform t, float x, float y)
    {
        var rt = (RectTransform)t;
        Undo.RecordObject(rt, "Place " + t.name);
        rt.anchorMin = rt.anchorMax = new Vector2(0f, 1f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = new Vector2(x, -y);
    }

    // Ảnh mới (huy hiệu cơ chế, icon Shuffle) phải được import dạng Sprite
    private static void ImportSprites()
    {
        string[] paths =
        {
            GP + "046_booster_Shuffle_open.png",
            "Assets/_Projects/Resources/Skin/Mech_Key.png", "Assets/_Projects/Resources/Skin/Mech_Lock.png",
            "Assets/_Projects/Resources/Skin/Mech_Arrow.png", "Assets/_Projects/Resources/Skin/Mech_Magic.png",
        };
        foreach (string path in paths)
        {
            var imp = AssetImporter.GetAtPath(path) as TextureImporter;
            if (imp == null || (imp.textureType == TextureImporterType.Sprite && imp.spriteImportMode == SpriteImportMode.Single)) continue;
            imp.textureType = TextureImporterType.Sprite;
            imp.spriteImportMode = SpriteImportMode.Single;
            imp.mipmapEnabled = false;
            imp.alphaIsTransparency = true;
            imp.SaveAndReimport();
        }
    }

    // Số trên khối (TextMeshPro trong thế giới game) dùng font mặc định của TMP => đặt mặc định là Baloo
    private static void SetDefaultFont()
    {
        var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/_Projects/Fonts/Baloo2-ExtraBold SDF.asset");
        var settings = Resources.Load<TMP_Settings>("TMP Settings");
        if (font == null || settings == null) return;
        var so = new SerializedObject(settings);
        so.FindProperty("m_defaultFontAsset").objectReferenceValue = font;
        so.ApplyModifiedProperties();
    }

    private static Sprite Load(string path) => AssetDatabase.LoadAssetAtPath<Sprite>(path);
    // Lấy component có sẵn, chưa có thì thêm (không dùng "??" vì Unity trả về null giả trong Editor)
    private static T GetOrAdd<T>(GameObject go) where T : Component
    {
        T c = go.GetComponent<T>();
        return c != null ? c : Undo.AddComponent<T>(go);
    }
}
#endif
