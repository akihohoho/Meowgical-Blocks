#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

// Dựng HUD màn Gameplay theo Figma (Meogical_UI_Full/01_Gameplay/layout.json).
// Menu: Tools > Meowgical > Build Gameplay HUD. Chạy lại bao nhiêu lần cũng được.
// Toạ độ trong layout.json: px trên canvas 1080x1920, gốc ở góc trên-trái.
public static class GameplayHudBuilder
{
    private const string GameplayRoot = "Assets/_Projects/Sprites/Meogical_UI_Full/01_Gameplay/";
    private const string MenuRoot = "Assets/_Projects/Sprites/Meogical_UI_Full/04_MainMenu/";
    private static string Root = GameplayRoot;
    private const float W = 1080f, H = 1920f;

    [System.Serializable] private class Item
    {
        public string type, name, file, text, color;
        public float x_px, y_px, w_px, h_px, size_pt, center_x_pt, center_y_pt;
    }
    [System.Serializable] private class Layout { public List<Item> items; }

    private static Dictionary<string, Item> items;

    [MenuItem("Tools/Meowgical/Build Gameplay HUD")]
    public static void Build()
    {
        LoadLayout(GameplayRoot);

        var gameUI = Object.FindFirstObjectByType<GameUI>(FindObjectsInactive.Include);
        var pause = Object.FindFirstObjectByType<PauseController>(FindObjectsInactive.Include);
        if (gameUI == null || pause == null) { Debug.LogError("Không tìm thấy GameUI / PauseController trong scene"); return; }

        Transform hud = pause.transform.Find("HUD");
        Stretch((RectTransform)hud);

        // ---- Nền: canvas riêng, vẽ SAU các block/board (world sprite) ----
        BuildBackground();

        // ---- Thanh trên ----
        var ears = Group(hud, "TopBar", 0);
        Img(ears, "bar ear L"); Img(ears, "bar ear R");
        Img(ears, "top bar"); Img(ears, "witch hat");
        Img(ears, "level tag");
        Txt(ears, "LevelLabel", "level label", 200);
        Txt(ears, "TimerLabel", "timer label", 200);
        Img(ears, "timer pill");

        // Tái dùng object cũ để giữ nguyên reference của GameUI / PauseController
        var levelText = FindDeep(hud, "LevelText");
        StyleText(levelText.GetComponent<TextMeshProUGUI>(), items["level number"], 200);
        levelText.GetComponent<TextMeshProUGUI>().text = items["level number"].text; // chữ mẫu, runtime sẽ ghi đè
        levelText.SetParent(ears, false);
        Place((RectTransform)levelText, items["level number"], 200, 110);

        var timerText = FindDeep(hud, "TimerText");
        StyleText(timerText.GetComponent<TextMeshProUGUI>(), items["timer text"], 300);
        timerText.GetComponent<TextMeshProUGUI>().text = items["timer text"].text;
        timerText.SetParent(ears, false);
        Place((RectTransform)timerText, items["timer text"], 300, 100);

        var restart = FindDeep(hud, "Restart");
        restart.SetParent(ears, false);
        SetSprite(restart, items["restart btn"]);
        var restartLabel = restart.Find("Text (TMP)"); if (restartLabel) restartLabel.gameObject.SetActive(false);

        var oldPlate = FindDeep(hud, "TimerPlate"); if (oldPlate) oldPlate.gameObject.SetActive(false);

        // ---- Potion / coin (số đang nằm sẵn trong ảnh) ----
        var counters = Group(hud, "Counters", 1);
        Img(counters, "lives counter"); Img(counters, "coin counter");

        // ---- Booster + Pause ----
        var bottom = Group(hud, "Boosters", 2);
        foreach (var b in new[] { "Wand", "Hourglass", "Magnet" })
        {
            var btn = Img(bottom, "booster " + b);
            btn.raycastTarget = true;
            if (!btn.GetComponent<Button>()) btn.gameObject.AddComponent<Button>();
            Img(bottom, "booster " + b + " count");
            Txt(bottom, b + "CountText", "booster " + b + " count text", 60);
        }
        var shuffle = Img(bottom, "booster Shuffle");
        Img(bottom, "booster Shuffle lv tag");
        Txt(bottom, "ShuffleLockText", "booster Shuffle unlock", 115);

        var pauseBtn = FindDeep(hud, "PauseButton");
        pauseBtn.SetParent(bottom, false);
        SetSprite(pauseBtn, items["pause btn"]);

        EditorSceneManager.MarkSceneDirty(pause.gameObject.scene);
        Debug.Log("Gameplay HUD đã dựng xong từ layout.json");
    }

    // ===================== Main menu =====================

    [MenuItem("Tools/Meowgical/Build Main Menu")]
    public static void BuildMainMenu()
    {
        LoadLayout(MenuRoot);

        var gameUI = Object.FindFirstObjectByType<GameUI>(FindObjectsInactive.Include);
        if (gameUI == null) { Debug.LogError("Không tìm thấy GameUI trong scene"); return; }
        var so = new SerializedObject(gameUI);
        var panel = ((GameObject)so.FindProperty("mainMenuPanel").objectReferenceValue).transform;
        Stretch((RectTransform)panel);
        var panelImg = panel.GetComponent<Image>();
        // Nền tường: dải sọc tím cắt từ ảnh phòng, kéo dọc phủ cả màn (sọc dọc nên kéo không bị méo)
        if (panelImg)
        {
            panelImg.sprite = ImportUiSprite("Assets/_Projects/Sprites/UI/MainMenu/wall_strip.png");
            panelImg.type = Image.Type.Simple;
            panelImg.preserveAspect = false;
            panelImg.color = Color.white;
        }

        var logo = panel.Find("Logo"); if (logo) logo.gameObject.SetActive(false);

        // Sàn: phần dưới màn tô màu sàn, phòng hở dưới thì không lộ tường
        var floor = panel.Find("FloorFill");
        if (floor == null)
        {
            var go = new GameObject("FloorFill", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            go.layer = panel.gameObject.layer;
            floor = go.transform;
            floor.SetParent(panel, false);
        }
        floor.SetAsFirstSibling();
        var frt = (RectTransform)floor;
        frt.anchorMin = Vector2.zero; frt.anchorMax = new Vector2(1f, 0.4f);
        frt.offsetMin = frt.offsetMax = Vector2.zero;
        var fimg = floor.GetComponent<Image>();
        fimg.color = new Color32(243, 221, 240, 255);
        fimg.raycastTarget = false;

        // Phòng phù thủy: RoomFitter tự co giãn + căn giữa theo từng màn hình
        var room = Group(panel, "Room", 0);
        GameObjectUtility.RemoveMonoBehavioursWithMissingScript(room.gameObject);
        if (!room.GetComponent<RoomFitter>()) room.gameObject.AddComponent<RoomFitter>();
        Img(room, "Nền phòng (tường + sàn)");
        Img(room, "Cửa sổ trăng");
        Img(room, "Kệ sách + potion");
        Img(room, "Vạc phép");
        Img(room, "Cuộn len phép");
        Img(room, "Đồ khoá - Level 30");
        Img(room, "Đồ khoá - Level 28");
        Img(room, "Mochi + gối sao");

        // Thanh trên: neo mép trên
        var top = Group(panel, "TopBar", 0);
        Img(top, "Avatar Mochi");
        Img(top, "Nút hộp thư");
        Img(top, "Ô potion + ô xu");
        Img(top, "Nút cài đặt");

        // Nút Play + thanh tab: neo mép dưới
        var bottom = Group(panel, "Bottom", 2);
        var play = FindDeep(panel, "PlayButton");
        play.SetParent(bottom, false);
        var it = items["Nút Level 62"];
        SetSprite(play, it);
        var playImg = play.GetComponent<Image>();
        playImg.sprite = ImportUiSprite("Assets/_Projects/Sprites/UI/MainMenu/btn_level_blank.png"); // nút đã xoá chữ "Level 62"
        playImg.preserveAspect = true;

        var label = play.GetComponentInChildren<TextMeshProUGUI>(true);
        label.gameObject.SetActive(true);
        var lrt = label.rectTransform;
        lrt.anchorMin = lrt.anchorMax = new Vector2(0.5f, 0.5f);
        lrt.pivot = new Vector2(0.5f, 0.5f);
        lrt.sizeDelta = new Vector2(600, 110);
        lrt.anchoredPosition = new Vector2(-6, 14);
        label.text = "Level 1";
        label.fontSize = 84;
        label.enableAutoSizing = false;
        label.fontStyle = FontStyles.Bold;
        label.alignment = TextAlignmentOptions.Center;
        label.textWrappingMode = TextWrappingModes.NoWrap;
        label.color = Color.white;
        label.raycastTarget = false;
        label.fontSharedMaterial = OutlineMaterial(label, new Color32(24, 120, 66, 255));

        Img(bottom, "Thanh tab");

        so.FindProperty("playLevelText").objectReferenceValue = label;
        so.ApplyModifiedProperties();

        EditorSceneManager.MarkSceneDirty(gameUI.gameObject.scene);
        Debug.Log("Main menu đã dựng xong từ layout.json");
    }

    private static Sprite ImportUiSprite(string path)
    {
        var ti = (TextureImporter)AssetImporter.GetAtPath(path);
        if (ti.textureType != TextureImporterType.Sprite || ti.spriteImportMode != SpriteImportMode.Single
            || ti.textureCompression != TextureImporterCompression.Uncompressed)
        {
            ti.textureType = TextureImporterType.Sprite;
            ti.spriteImportMode = SpriteImportMode.Single;
            ti.mipmapEnabled = false;
            ti.textureCompression = TextureImporterCompression.Uncompressed;
            ti.SaveAndReimport();
        }
        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }

    // Material viền chữ lưu thành asset riêng, không sửa material gốc của font
    private static Material OutlineMaterial(TextMeshProUGUI tmp, Color outline)
    {
        const string path = "Assets/_Projects/Sprites/UI/MainMenu/PlayText_Outline.mat";
        var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat == null)
        {
            mat = new Material(tmp.font.material);
            AssetDatabase.CreateAsset(mat, path);
        }
        mat.SetColor("_OutlineColor", outline);
        mat.SetFloat("_OutlineWidth", 0.28f);
        mat.SetFloat("_FaceDilate", 0.2f);
        mat.EnableKeyword("OUTLINE_ON");
        EditorUtility.SetDirty(mat);
        return mat;
    }

    // ===================== helpers =====================

    private static void LoadLayout(string root)
    {
        Root = root;
        ImportSprites();
        var layout = JsonUtility.FromJson<Layout>(File.ReadAllText(Root + "layout.json"));
        items = new Dictionary<string, Item>();
        foreach (var i in layout.items) items[i.name] = i;
    }

    private static void ImportSprites()
    {
        foreach (var guid in AssetDatabase.FindAssets("t:Texture2D", new[] { Root + "png" }))
        {
            var path = AssetDatabase.GUIDToAssetPath(guid);
            var ti = (TextureImporter)AssetImporter.GetAtPath(path);
            if (ti.textureType == TextureImporterType.Sprite && ti.spriteImportMode == SpriteImportMode.Single
                && ti.textureCompression == TextureImporterCompression.Uncompressed && !ti.mipmapEnabled) continue;
            ti.textureType = TextureImporterType.Sprite;
            ti.spriteImportMode = SpriteImportMode.Single;   // ảnh nguyên tấm, không cắt
            ti.mipmapEnabled = false;
            ti.alphaIsTransparency = true;
            ti.filterMode = FilterMode.Bilinear;
            ti.maxTextureSize = 2048;
            ti.textureCompression = TextureImporterCompression.Uncompressed; // nén làm ảnh UI bị vỡ màu
            ti.SaveAndReimport();
        }
    }

    private static void BuildBackground()
    {
        var go = GameObject.Find("BackgroundCanvas");
        if (go == null)
        {
            go = new GameObject("BackgroundCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
            go.layer = LayerMask.NameToLayer("UI");
        }
        var canvas = go.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceCamera;
        canvas.worldCamera = Camera.main;
        canvas.planeDistance = 50;
        canvas.sortingOrder = -100; // sau các SpriteRenderer (order 0)
        var scaler = go.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(W, H);
        scaler.matchWidthOrHeight = 0f;

        var bg = Img(go.transform, "bg night");
        bg.raycastTarget = false;
        Stretch(bg.rectTransform);
        bg.preserveAspect = false;

        var scenery = Img(Group(go.transform, "Bottom", 2), "scenery");
        scenery.raycastTarget = false;
    }

    // anchorMode: 0 = neo trên, 1 = neo trên (hàng counter), 2 = neo dưới
    private static Transform Group(Transform parent, string name, int anchorMode)
    {
        var t = parent.Find(name);
        if (t == null)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.layer = parent.gameObject.layer;
            t = go.transform;
            t.SetParent(parent, false);
        }
        var rt = (RectTransform)t;
        float ay = anchorMode == 2 ? 0f : 1f;
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, ay);
        rt.pivot = new Vector2(0.5f, ay);
        rt.sizeDelta = new Vector2(W, H);
        // Con bên trong group dùng hệ toạ độ 1080x1920 tính từ góc trên-trái của group;
        // group neo trên hoặc dưới màn hình để màn cao/thấp hơn 16:9 không bị lệch.
        rt.anchoredPosition = Vector2.zero;
        rt.localScale = Vector3.one;
        return t;
    }

    private static Image Img(Transform parent, string key)
    {
        var it = items[key];
        string goName = key.Replace(' ', '_');
        var t = parent.Find(goName);
        Image img;
        if (t == null)
        {
            var go = new GameObject(goName, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            go.layer = LayerMask.NameToLayer("UI");
            go.transform.SetParent(parent, false);
            img = go.GetComponent<Image>();
        }
        else img = t.GetComponent<Image>();
        img.transform.SetAsLastSibling();
        img.sprite = LoadSprite(it.file);
        img.color = Color.white;
        img.raycastTarget = false;
        img.preserveAspect = true;
        Place(img.rectTransform, it.x_px, it.y_px, it.w_px, it.h_px);
        return img;
    }

    private static void SetSprite(Transform t, Item it)
    {
        t.SetAsLastSibling();
        var img = t.GetComponent<Image>();
        img.sprite = LoadSprite(it.file);
        img.color = Color.white;
        img.type = Image.Type.Simple;
        img.raycastTarget = true;
        var btn = t.GetComponent<Button>();
        if (btn) btn.transition = Selectable.Transition.ColorTint;
        Place((RectTransform)t, it.x_px, it.y_px, it.w_px, it.h_px);
    }

    private static TextMeshProUGUI Txt(Transform parent, string goName, string key, float w)
    {
        var t = parent.Find(goName);
        TextMeshProUGUI tmp;
        if (t == null)
        {
            var go = new GameObject(goName, typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
            go.layer = LayerMask.NameToLayer("UI");
            go.transform.SetParent(parent, false);
            tmp = go.GetComponent<TextMeshProUGUI>();
        }
        else tmp = t.GetComponent<TextMeshProUGUI>();
        tmp.transform.SetAsLastSibling();
        var it = items[key];
        tmp.text = it.text;
        StyleText(tmp, it, w);
        Place(tmp.rectTransform, it, w, it.size_pt * 3f * 1.4f);
        return tmp;
    }

    private static void StyleText(TextMeshProUGUI tmp, Item it, float w)
    {
        tmp.fontSize = it.size_pt * 3f;   // 1pt = 3px
        tmp.enableAutoSizing = false;
        tmp.fontStyle = FontStyles.Bold;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.textWrappingMode = TextWrappingModes.NoWrap;
        tmp.raycastTarget = false;
        if (ColorUtility.TryParseHtmlString(it.color, out var c)) tmp.color = c;
        tmp.transform.SetAsLastSibling();
    }

    // Tìm object theo tên ở mọi cấp con (kể cả object đang tắt)
    private static Transform FindDeep(Transform root, string name)
    {
        foreach (var t in root.GetComponentsInChildren<Transform>(true))
            if (t.name == name) return t;
        Debug.LogError("Không tìm thấy " + name + " trong " + root.name);
        return null;
    }

    // Đặt theo tâm chữ (pt) của layout
    private static void Place(RectTransform rt, Item it, float w, float h)
    {
        float cx = it.center_x_pt * 3f, cy = it.center_y_pt * 3f;
        Place(rt, cx - w / 2f, cy - h / 2f, w, h);
    }

    // x,y = góc trên-trái (px, gốc trên-trái của khung 1080x1920)
    private static void Place(RectTransform rt, float x, float y, float w, float h)
    {
        rt.anchorMin = rt.anchorMax = new Vector2(0f, 1f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = new Vector2(w, h);
        rt.anchoredPosition = new Vector2(x + w / 2f, -(y + h / 2f));
        rt.localScale = Vector3.one;
        rt.localRotation = Quaternion.identity;
    }

    private static void Stretch(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.offsetMin = rt.offsetMax = Vector2.zero;
        rt.localScale = Vector3.one;
    }

    private static Sprite LoadSprite(string file)
    {
        var s = AssetDatabase.LoadAssetAtPath<Sprite>(Root + file);
        if (s == null) Debug.LogWarning("Thiếu sprite: " + Root + file);
        return s;
    }
}
#endif
