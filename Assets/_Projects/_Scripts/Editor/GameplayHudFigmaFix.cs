#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

// Chỉnh HUD màn chơi theo Figma bản mới (frame "08 - Gameplay - Easy", 360x640, nhân 3 ra khung 1080x1920):
//  - Nút Pause màu cam lên góc phải thanh trên (thay chỗ nút Restart, Restart chỉ còn trong popup Pause)
//  - Chỉ giữ ô coin dưới thanh trên (ẩn ô potion)
//  - 4 ô booster cách đều ở đáy, ô thứ 4 là booster bị khoá
// Menu: Tools > Meowgical > Apply Figma Gameplay HUD. Chạy lại bao nhiêu lần cũng được.
public static class GameplayHudFigmaFix
{
    private const string PausePath = "Assets/_Projects/Sprites/Meogical_UI_Full/01_Gameplay/png/047_pause_btn_orange.png";
    private const float BoosterY = -1701f;      // Tâm hàng booster (tính từ mép trên khung 1080x1920)
    private const float BoosterSize = 168f;     // 56px Figma x3

    [MenuItem("Tools/Meowgical/Apply Figma Gameplay HUD")]
    public static void Apply()
    {
        var pause = Object.FindFirstObjectByType<PauseController>(FindObjectsInactive.Include);
        if (pause == null) { Debug.LogError("Không tìm thấy PauseController trong scene"); return; }

        Transform hud = pause.transform.Find("HUD");
        Transform topBar = hud.Find("TopBar");
        Transform counters = hud.Find("Counters");
        Transform boosters = hud.Find("Boosters");

        // ---- Nút Pause: lên góc phải thanh trên, đổi sang màu cam ----
        Transform pauseBtn = boosters.Find("PauseButton") ?? topBar.Find("PauseButton");
        Undo.SetTransformParent(pauseBtn, topBar, "Move Pause button");
        Place(pauseBtn, 939f, -171f, 132f, 140f);
        var sprite = LoadSprite(PausePath);
        if (sprite != null)
        {
            var img = pauseBtn.GetComponent<Image>();
            Undo.RecordObject(img, "Pause sprite");
            img.sprite = sprite;
        }

        // Nút Restart trên thanh trên không có trong Figma (Restart nằm trong popup Pause)
        SetActive(topBar.Find("Restart"), false);

        // ---- Ô đếm: chỉ còn coin ----
        SetActive(counters.Find("lives_counter"), false);
        Place(counters.Find("coin_counter"), 870f, -360f, 324f, 96f);

        // ---- Hàng booster ----
        PlaceBooster(boosters, "Wand", 216f);
        PlaceBooster(boosters, "Hourglass", 432f);
        PlaceBooster(boosters, "Magnet", 648f);

        Place(boosters.Find("booster_Shuffle"), 864f, BoosterY, BoosterSize, 178f);
        Place(boosters.Find("booster_Shuffle_lv_tag"), 864.5f, BoosterY - 63f, 129f, 47f);
        Place(boosters.Find("ShuffleLockText"), 864f, BoosterY - 63.5f, 129f, 39f);

        EditorSceneManager.MarkSceneDirty(pause.gameObject.scene);
        Debug.Log("Đã chỉnh HUD màn chơi theo Figma");
    }

    // Booster + huy hiệu số lượt ở góc dưới phải
    private static void PlaceBooster(Transform boosters, string name, float x)
    {
        Place(boosters.Find("booster_" + name), x, BoosterY, BoosterSize, 178f);
        Place(boosters.Find("booster_" + name + "_count"), x + 62f, BoosterY - 45f, 62f, 62f);
        Place(boosters.Find(name + "CountText"), x + 61f, BoosterY - 47f, 67f, 47f);
    }

    // x, y là tâm (px trong khung 1080x1920, gốc ở góc trên trái của nhóm)
    private static void Place(Transform t, float x, float y, float w, float h)
    {
        if (t == null) return;
        var rt = (RectTransform)t;
        Undo.RecordObject(rt, "Place " + t.name);
        rt.anchorMin = rt.anchorMax = new Vector2(0f, 1f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = new Vector2(x, y);
        rt.sizeDelta = new Vector2(w, h);
    }

    private static void SetActive(Transform t, bool active)
    {
        if (t == null) return;
        Undo.RecordObject(t.gameObject, "Toggle " + t.name);
        t.gameObject.SetActive(active);
    }

    private static Sprite LoadSprite(string path)
    {
        var importer = (TextureImporter)AssetImporter.GetAtPath(path);
        if (importer != null && (importer.textureType != TextureImporterType.Sprite || importer.spriteImportMode != SpriteImportMode.Single))
        {
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.SaveAndReimport();
        }
        var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
        if (sprite == null) Debug.LogWarning("Thiếu sprite: " + path);
        return sprite;
    }
}
#endif
