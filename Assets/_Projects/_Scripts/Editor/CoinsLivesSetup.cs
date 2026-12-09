#if UNITY_EDITOR
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

// Nối ô xu / ô tim trong scene (chạy lại bao nhiêu lần cũng được):
//  - Đổi ảnh ô sang bản "_blank" (đã xoá số vẽ sẵn trong ảnh Figma)
//  - Thêm chữ số "Number" + vùng bấm "Plus" + component CounterDisplay
//  - Nút X2 ở popup Win gọi OnNextLevelX2 (nhận gấp đôi xu)
// Menu: Tools > Meowgical > Setup Coins and Lives
public static class CoinsLivesSetup
{
    private const string GP = "Assets/_Projects/Sprites/Meogical_UI_Full/01_Gameplay/png/";
    private const string MM = "Assets/_Projects/Sprites/Meogical_UI_Full/04_MainMenu/png/";
    private static readonly Color Ink = new Color32(0x3D, 0x27, 0x66, 255);

    [MenuItem("Tools/Meowgical/Setup Coins and Lives")]
    public static void Setup()
    {
        ImportSprites();
        var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/_Projects/Fonts/Baloo2-ExtraBold SDF.asset");

        // (đường dẫn, loại, ảnh trống, tâm chữ số theo tỉ lệ ngang của ảnh)
        Counter("Canvas/GameplayPanel/HUD/Counters/coin_counter", CounterDisplay.Kind.Coins, GP + "015_coin_counter_blank.png", 0.51f, font);
        Counter("Canvas/GameplayPanel/HUD/Counters/lives_counter", CounterDisplay.Kind.Lives, GP + "014_lives_counter_blank.png", 0.56f, font);
        Counter("Canvas/MainMenuPanel/TopBar/Ô_xu", CounterDisplay.Kind.Coins, MM + "011b_O_xu_blank.png", 0.51f, font);
        Counter("Canvas/MainMenuPanel/TopBar/Ô_potion_+_ô_xu", CounterDisplay.Kind.Lives, MM + "011_O_potion_o_xu_blank.png", 0.52f, font);

        RewireX2();
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        Debug.Log("Đã nối ô xu / ô tim");
    }

    private static void Counter(string path, CounterDisplay.Kind kind, string blankSprite, float numberX, TMP_FontAsset font)
    {
        Transform t = Find(path);
        if (t == null) { Debug.LogWarning("Không thấy " + path); return; }
        var rect = (RectTransform)t;

        Image image = t.GetComponent<Image>();
        Undo.RecordObject(image, "Blank counter");
        image.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(blankSprite);

        // Chữ số: 1 dải ở giữa ô, canh giữa quanh numberX
        Transform old = t.Find("Number");
        TextMeshProUGUI number = old != null ? old.GetComponent<TextMeshProUGUI>() : NewChild(t, "Number").gameObject.AddComponent<TextMeshProUGUI>();
        RectTransform nr = number.rectTransform;
        nr.anchorMin = new Vector2(numberX - 0.2f, 0.1f);
        nr.anchorMax = new Vector2(numberX + 0.2f, 0.85f);
        nr.offsetMin = nr.offsetMax = Vector2.zero;
        if (font != null) number.font = font;
        number.text = "0";
        number.color = Ink;
        number.alignment = TextAlignmentOptions.Center;
        number.enableAutoSizing = true;
        number.fontSizeMin = 10f;
        number.fontSizeMax = rect.rect.height * 0.5f;
        number.raycastTarget = false;

        // Vùng bấm trong suốt phủ lên nút "+" (khoảng 30% bên phải ảnh)
        Transform oldPlus = t.Find("Plus");
        RectTransform plus = oldPlus != null ? (RectTransform)oldPlus : NewChild(t, "Plus");
        plus.anchorMin = new Vector2(0.7f, 0f);
        plus.anchorMax = Vector2.one;
        plus.offsetMin = plus.offsetMax = Vector2.zero;
        Image hit = GetOrAdd<Image>(plus.gameObject);
        hit.color = Color.clear;
        hit.raycastTarget = true;
        Button button = GetOrAdd<Button>(plus.gameObject);
        button.transition = Selectable.Transition.None;

        CounterDisplay display = GetOrAdd<CounterDisplay>(t.gameObject);
        var so = new SerializedObject(display);
        so.FindProperty("kind").enumValueIndex = (int)kind;
        so.FindProperty("number").objectReferenceValue = number;
        so.FindProperty("plusButton").objectReferenceValue = button;
        so.ApplyModifiedProperties();
    }

    // Nút X2 trước đây gọi OnNextLevel (giống nút Next) => đổi sang OnNextLevelX2
    private static void RewireX2()
    {
        Transform x2 = Find("Canvas/GameplayPanel/WinPanel/X2CoinsButton");
        GameUI gameUI = Object.FindFirstObjectByType<GameUI>(FindObjectsInactive.Include);
        if (x2 == null || gameUI == null) return;

        Button button = x2.GetComponent<Button>();
        Undo.RecordObject(button, "Rewire X2");
        for (int i = button.onClick.GetPersistentEventCount() - 1; i >= 0; i--)
        {
            string method = button.onClick.GetPersistentMethodName(i);
            if (method == "OnNextLevel" || method == "OnNextLevelX2") UnityEventTools.RemovePersistentListener(button.onClick, i);
        }
        UnityEventTools.AddVoidPersistentListener(button.onClick, gameUI.OnNextLevelX2);
    }

    private static void ImportSprites()
    {
        string[] paths =
        {
            GP + "015_coin_counter_blank.png", GP + "014_lives_counter_blank.png",
            MM + "011b_O_xu_blank.png", MM + "011_O_potion_o_xu_blank.png",
            "Assets/_Projects/Resources/UI/Coin.png", "Assets/_Projects/Resources/UI/Life.png",
        };
        AssetDatabase.Refresh();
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

    private static RectTransform NewChild(Transform parent, string name)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.layer = parent.gameObject.layer;
        Undo.RegisterCreatedObjectUndo(go, "Create " + name);
        var r = (RectTransform)go.transform;
        r.SetParent(parent, false);
        return r;
    }

    // Tìm theo đường dẫn, kể cả object đang ẩn
    private static Transform Find(string path)
    {
        string[] parts = path.Split('/');
        foreach (GameObject root in EditorSceneManager.GetActiveScene().GetRootGameObjects())
        {
            if (root.name != parts[0]) continue;
            Transform t = root.transform;
            for (int i = 1; i < parts.Length && t != null; i++) t = t.Find(parts[i]);
            if (t != null) return t;
        }
        return null;
    }
    // Lấy component có sẵn, chưa có thì thêm (không dùng "??" vì Unity trả về null giả trong Editor)
    private static T GetOrAdd<T>(GameObject go) where T : Component
    {
        T c = go.GetComponent<T>();
        return c != null ? c : Undo.AddComponent<T>(go);
    }
}
#endif
