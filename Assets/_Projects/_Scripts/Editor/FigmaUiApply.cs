#if UNITY_EDITOR
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Canh toàn bộ UI theo Figma "Meowgical Blocks" (khung 360x640, nhân 3 ra khung 1080x1920).
// Ảnh đã xuất lại từ Figma ở x3 (chữ động như số level, đồng hồ, số lượt được ẩn để Unity vẽ bằng font Baloo).
// Toạ độ là TÂM ảnh: HUD/menu tính từ góc trên trái khung thiết kế, popup tính từ tâm màn hình (y dương = lên trên).
// Menu: Tools > Meowgical > Apply Figma UI (all). Chạy lại bao nhiêu lần cũng được.
public static class FigmaUiApply
{
    private const string UI = "Assets/_Projects/Sprites/Meogical_UI_Full/";
    private const string GP = UI + "01_Gameplay/png/";
    private const string MM = UI + "04_MainMenu/png/";
    private const string PP = UI + "06_Popups/";
    private static readonly Color Dim = new Color(0.04f, 0.02f, 0.1f, 0.65f);   // Lớp tối sau popup (Figma "Dim")

    [MenuItem("Tools/Meowgical/Apply Figma UI (all)")]
    public static void Apply()
    {
        ImportSprites();
        Gameplay();
        MainMenu();
        Pause();
        Lose();
        Win();
        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        Debug.Log("Đã canh toàn bộ UI theo Figma");
    }

    // ---------------- Màn chơi ----------------
    private static void Gameplay()
    {
        const string hud = "Canvas/GameplayPanel/HUD/";
        Top(hud + "TopBar/top_bar", GP + "005_top_bar.png", 539f, 138.2f, 1024f, 270.3f);   // Thanh trên gồm luôn tai mèo + mũ
        Hide(hud + "TopBar/bar_ear_L"); Hide(hud + "TopBar/bar_ear_R"); Hide(hud + "TopBar/witch_hat");
        Top(hud + "TopBar/level_tag", GP + "007_level_tag.png", 162.6f, 171f, 181.2f, 168f);
        Top(hud + "TopBar/timer_pill", GP + "011_timer_pill.png", 540f, 211.5f, 336f, 129f);
        Top(hud + "TopBar/PauseButton", GP + "047_pause_btn_orange.png", 939f, 176.6f, 132f, 143.1f);
        Top(hud + "Counters/coin_counter", GP + "015_coin_counter.png", 870f, 363.6f, 324f, 103.2f);

        Text(hud + "TopBar/LevelLabel", 164f, 137.7f, 120f, 60f, 37.5f);
        Text(hud + "TopBar/LevelText", 163.8f, 195.3f, 150f, 123f, 77.5f);
        Text(hud + "TopBar/TimerLabel", 539.7f, 129.3f, 160f, 69f, 42.5f);
        Text(hud + "TopBar/TimerText", 540f, 207f, 300f, 100f, 66f);

        // Thứ tự trái -> phải = thứ tự mở khoá (Hourglass, Magnet, Shuffle, Wand).
        // Nhãn khoá + nút bấm cho từng ô do Tools > Meowgical > Setup Boosters tạo
        Booster(hud, "Hourglass", "038_booster_Hourglass.png", "039_booster_Hourglass_count.png", 216f);
        Booster(hud, "Magnet", "041_booster_Magnet.png", "042_booster_Magnet_count.png", 432f);
        Top(hud + "Boosters/booster_Shuffle", GP + "046_booster_Shuffle_open.png", 648f, 1707f, 168f, 180f);
        Top(hud + "Boosters/booster_Shuffle_lv_tag", GP + "045_booster_Shuffle_lv_tag.png", 648f, 1782f, 123f, 54f);
        Text(hud + "Boosters/ShuffleLockText", 648f, 1782f, 123f, 54f, 33f);
        Booster(hud, "Wand", "035_booster_Wand.png", "036_booster_Wand_count.png", 864f);

        Top("BackgroundCanvas/Bottom/scenery", GP + "002_scenery.png", 540f, 1168.6f, 1080f, 1503.3f);
        SetSprite("BackgroundCanvas/bg_night", GP + "001_bg_night.png");
        // Nền trời phải vẽ trước (nằm dưới) dãy đồi, nếu không sẽ che mất đồi
        Transform sky = Find("BackgroundCanvas/bg_night");
        if (sky != null) { Undo.SetSiblingIndex(sky, 0, "Sky behind scenery"); }
    }

    private static void Booster(string hud, string name, string icon, string badge, float x)
    {
        Top(hud + "Boosters/booster_" + name, GP + icon, x, 1707f, 168f, 180f);
        Top(hud + "Boosters/booster_" + name + "_count", GP + badge, x + 60f, 1761f, 60f, 60f);
        Text(hud + "Boosters/" + name + "CountText", x + 60f, 1761f, 60f, 60f, 36f);
    }

    // ---------------- Main menu ----------------
    private static void MainMenu()
    {
        const string top = "Canvas/MainMenuPanel/TopBar/";
        Top(top + "Avatar_Mochi", MM + "009_Avatar_Mochi.png", 93.3f, 168f, 138.6f, 144f);
        Top(top + "Nút_hộp_thư", MM + "010_Nut_hop_thu.png", 246f, 168f, 132f, 132f);
        Top(top + "Ô_potion_+_ô_xu", MM + "011_O_potion_o_xu.png", 441f, 171.6f, 234f, 103.2f);   // Giờ chỉ còn ô potion
        Transform coin = Clone(top + "Ô_potion_+_ô_xu", "Ô_xu");
        Top(coin, MM + "011b_O_xu.png", 732f, 171.6f, 324f, 103.2f);
        Top(top + "Nút_cài_đặt", MM + "012_Nut_cai_at.png", 972f, 173.6f, 132f, 143.1f);
        Top("Canvas/MainMenuPanel/Bottom/Thanh_tab", MM + "014_Thanh_tab.png", 540f, 1811.6f, 1080f, 239.1f);

        Text("Canvas/MainMenuPanel/Room/PlayButton/Text (TMP)", -1.5f, -3f, 600f, 110f, 72f, centered: true);
    }

    // ---------------- Popup Pause ----------------
    private static void Pause()
    {
        const string p = "Canvas/GameplayPanel/PausePanel";
        DimBg(p);
        Center(p + "/Frame", PP + "pause_panel.png", 0f, 12f, 936f, 1230f);    // Khung có tai mèo, tiêu đề "Paused", hàng nút âm thanh
        Hide(p + "/Frame/Title");                                                // Chữ "Paused" đã nằm trong ảnh
        // Vị trí nút tính từ tâm khung (khung lệch lên 12 so với tâm màn)
        Center(p + "/Frame/ResumeButton", PP + "pause_resume.png", 0f, 186f, 738f, 156f);
        Center(p + "/Frame/RestartButton", PP + "pause_restart.png", 0f, -6f, 738f, 156f);
        Center(p + "/Frame/HomeButton", PP + "pause_home.png", 0f, -198f, 738f, 156f);
        foreach (string b in new[] { "ResumeButton", "RestartButton", "HomeButton" }) HideTexts(p + "/Frame/" + b);
        Transform close = Clone(p + "/Frame/ResumeButton", "CloseButton");      // Nút X = tiếp tục chơi
        Center(close, PP + "close.png", 366f, 415.5f, 108f, 117f);
    }

    // ---------------- Popup thua (Figma "Retry") ----------------
    private static void Lose()
    {
        const string p = "Canvas/GameplayPanel/LosePanel";
        DimBg(p);
        Center(p + "/Imgae", PP + "retry_panel.png", 0f, 33.3f, 936f, 1187.4f);
        Center(p + "/Restart", PP + "retry_button.png", 0f, -299.4f, 600f, 180f);
        HideTexts(p + "/Restart");

        // Tiêu đề "Level N" (chữ động, GameUI điền khi thua)
        Transform title = Clone("Canvas/GameplayPanel/PausePanel/Frame/Title", "LevelTitle", p);
        if (title != null)
        {
            title.gameObject.SetActive(true);
            Text(title, 0f, 432f, 600f, 90f, 72f, centered: true);
            var tmp = title.GetComponent<TMP_Text>();
            tmp.text = "Level 1";
            var gameUi = Object.FindFirstObjectByType<GameUI>(FindObjectsInactive.Include);
            if (gameUi != null)
            {
                var so = new SerializedObject(gameUi);
                so.FindProperty("loseLevelText").objectReferenceValue = tmp;
                so.ApplyModifiedProperties();
            }
        }

        Transform close = Clone("Canvas/GameplayPanel/PausePanel/Frame/HomeButton", "CloseButton", p);   // Nút X = về Home
        HideTexts(close);
        Center(close, PP + "close.png", 366f, 427.5f, 108f, 117f);
    }

    // ---------------- Popup thắng ----------------
    private static void Win()
    {
        const string p = "Canvas/GameplayPanel/WinPanel";
        DimBg(p);
        Center(p + "/Image", PP + "win_title.png", -1.4f, 341.3f, 687.3f, 193.5f);          // "Purrfect!"
        Transform bar = Clone(p + "/Image", "RewardProgress");
        Center(bar, PP + "win_progress.png", 6.6f, -245f, 751.2f, 117.9f);
        Center(p + "/NextLevel", PP + "win_next.png", -242.3f, -497f, 451.5f, 225.9f);
        HideTexts(p + "/NextLevel");
        Transform x2 = Clone(p + "/NextLevel", "X2CoinsButton");                         // Chưa có quảng cáo: tạm cũng sang level tiếp
        Center(x2, PP + "win_x2.png", 243.8f, -484.6f, 451.5f, 250.5f);
        Transform home = Clone("Canvas/GameplayPanel/PausePanel/Frame/HomeButton", "HomeButton", p);
        HideTexts(home);
        Center(home, PP + "win_home.png", -426f, 588.5f, 132f, 143.1f);
    }

    // ================= Tiện ích =================
    private static void ImportSprites()
    {
        foreach (string guid in AssetDatabase.FindAssets("t:Texture2D", new[] { PP.TrimEnd('/'), MM.TrimEnd('/') }))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            var imp = AssetImporter.GetAtPath(path) as TextureImporter;
            if (imp == null || (imp.textureType == TextureImporterType.Sprite && imp.spriteImportMode == SpriteImportMode.Single)) continue;
            imp.textureType = TextureImporterType.Sprite;
            imp.spriteImportMode = SpriteImportMode.Single;
            imp.mipmapEnabled = false;
            imp.alphaIsTransparency = true;
            imp.textureCompression = TextureImporterCompression.Uncompressed;
            imp.SaveAndReimport();
        }
    }

    private static Transform Find(string path)
    {
        int slash = path.IndexOf('/');
        string root = slash < 0 ? path : path.Substring(0, slash);
        foreach (GameObject go in SceneManager.GetActiveScene().GetRootGameObjects())
        {
            if (go.name != root) continue;
            Transform t = slash < 0 ? go.transform : go.transform.Find(path.Substring(slash + 1));
            if (t != null) return t;
        }
        Debug.LogWarning("Không tìm thấy: " + path);
        return null;
    }

    // Nhân bản object (giữ nguyên nút bấm/sự kiện), chạy lại thì dùng bản đã có
    private static Transform Clone(string sourcePath, string newName, string parentPath = null)
    {
        Transform src = Find(sourcePath);
        if (src == null) return null;
        Transform parent = parentPath != null ? Find(parentPath) : src.parent;
        Transform existing = parent.Find(newName);
        if (existing != null) return existing;
        GameObject go = Object.Instantiate(src.gameObject, parent);
        go.name = newName;
        Undo.RegisterCreatedObjectUndo(go, "Clone " + newName);
        return go.transform;
    }

    private static void Hide(string path)
    {
        Transform t = Find(path);
        if (t == null) return;
        Undo.RecordObject(t.gameObject, "Hide");
        t.gameObject.SetActive(false);
    }

    private static void HideTexts(string path) => HideTexts(Find(path));
    private static void HideTexts(Transform t)
    {
        if (t == null) return;
        foreach (TMP_Text txt in t.GetComponentsInChildren<TMP_Text>(true))
        {
            Undo.RecordObject(txt.gameObject, "Hide text");
            txt.gameObject.SetActive(false);
        }
    }

    private static void DimBg(string path)
    {
        Transform t = Find(path);
        var img = t != null ? t.GetComponent<Image>() : null;
        if (img == null) return;
        Undo.RecordObject(img, "Dim");
        img.sprite = null;
        img.color = Dim;
    }

    private static Sprite Load(string path)
    {
        var s = AssetDatabase.LoadAssetAtPath<Sprite>(path);
        if (s == null) Debug.LogWarning("Thiếu sprite: " + path);
        return s;
    }

    private static void SetSprite(string path, string sprite)
    {
        Transform t = Find(path);
        var img = t != null ? t.GetComponent<Image>() : null;
        if (img == null) return;
        Undo.RecordObject(img, "Sprite");
        img.sprite = Load(sprite);
    }

    // Toạ độ tính từ góc trên trái khung cha (y hướng xuống)
    private static void Top(string path, string sprite, float x, float y, float w, float h) => Top(Find(path), sprite, x, y, w, h);
    private static void Top(Transform t, string sprite, float x, float y, float w, float h)
        => Place(t, sprite, new Vector2(0f, 1f), new Vector2(x, -y), w, h);

    // Toạ độ tính từ tâm khung cha (y hướng lên)
    private static void Center(string path, string sprite, float x, float y, float w, float h) => Center(Find(path), sprite, x, y, w, h);
    private static void Center(Transform t, string sprite, float x, float y, float w, float h)
        => Place(t, sprite, new Vector2(0.5f, 0.5f), new Vector2(x, y), w, h);

    private static void Place(Transform t, string sprite, Vector2 anchor, Vector2 pos, float w, float h)
    {
        if (t == null) return;
        var rt = (RectTransform)t;
        Undo.RecordObject(rt, "Place " + t.name);
        rt.anchorMin = rt.anchorMax = anchor;
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = pos;
        rt.sizeDelta = new Vector2(w, h);
        rt.localScale = Vector3.one;
        var img = t.GetComponent<Image>();
        if (img != null && sprite != null)
        {
            Undo.RecordObject(img, "Sprite " + t.name);
            img.sprite = Load(sprite);
            img.color = Color.white;
            img.preserveAspect = true;
            img.type = Image.Type.Simple;
        }
    }

    private static void Text(string path, float x, float y, float w, float h, float size, bool centered = false)
        => Text(Find(path), x, y, w, h, size, centered);
    private static void Text(Transform t, float x, float y, float w, float h, float size, bool centered = false)
    {
        if (t == null) return;
        if (centered) Place(t, null, new Vector2(0.5f, 0.5f), new Vector2(x, y), w, h);
        else Place(t, null, new Vector2(0f, 1f), new Vector2(x, -y), w, h);
        var txt = t.GetComponent<TMP_Text>();
        if (txt == null) return;
        Undo.RecordObject(txt, "Text");
        txt.fontSize = size;
        txt.enableAutoSizing = false;
        txt.alignment = TextAlignmentOptions.Center;
        txt.textWrappingMode = TextWrappingModes.NoWrap;
        txt.margin = Vector4.zero;
    }
}
#endif
