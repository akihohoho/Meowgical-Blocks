#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

// Canh Main menu theo Figma (frame "02 - Main Menu", 360x640, nhân 3 ra khung 1080x1920):
//  - Phòng bám mép trên giống thanh TopBar (trước đây phòng canh giữa nên màn dài bị tụt xuống so với HUD)
//  - Vị trí/kích thước 4 nút trên cùng đúng Figma, giữ đúng tỉ lệ ảnh
// Menu: Tools > Meowgical > Apply Figma Main Menu. Chạy lại bao nhiêu lần cũng được.
public static class MainMenuFigmaFix
{
    [MenuItem("Tools/Meowgical/Apply Figma Main Menu")]
    public static void Apply()
    {
        var fitter = Object.FindFirstObjectByType<RoomFitter>(FindObjectsInactive.Include);
        if (fitter == null) { Debug.LogError("Không tìm thấy RoomFitter (Room của Main menu)"); return; }

        var so = new SerializedObject(fitter);
        so.FindProperty("verticalAlign").floatValue = 0f;
        so.FindProperty("offsetY").floatValue = 0f;
        so.FindProperty("contentMinX").floatValue = 0f;
        so.FindProperty("contentMaxX").floatValue = 1080f;
        so.ApplyModifiedProperties();

        // Nền phòng: trong Figma ảnh nền to 800x1422 đặt góc trên trái, khung 360x640 chỉ lộ phần tường sọc tím
        // (sàn hồng bắt đầu ở y=935, nằm ngoài khung). Giữ đúng tỉ lệ 1:1 x3 => 2400x4266, phần thừa tràn ra ngoài màn.
        Transform bg = fitter.transform.Find("Nền_phòng_(tường_+_sàn)");
        if (bg != null)
        {
            var rt = (RectTransform)bg;
            Undo.RecordObject(rt, "Room background");
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = Vector2.zero;
            rt.sizeDelta = new Vector2(2400f, 4266f);
            var img = bg.GetComponent<Image>();
            if (img != null) { Undo.RecordObject(img, "Room bg"); img.preserveAspect = false; }
        }

        Transform panel = fitter.transform.parent;

        // Lớp sàn hồng phía sau phòng không có trong Figma (Figma là tường tím tới tận thanh tab)
        Transform floor = panel.Find("FloorFill");
        if (floor != null) { Undo.RecordObject(floor.gameObject, "Hide floor"); floor.gameObject.SetActive(false); }
        Transform top = panel.Find("TopBar");
        // Figma: Avatar (8,32) 46.2x48 | Hộp thư (60,34) 44 | Potion + xu (108..298, 40) cao 32 | Cài đặt (302,34) 44
        Place(top, "Avatar_Mochi", 93.3f, -168f, 138.6f, 144f);
        Place(top, "Nút_hộp_thư", 246f, -168f, 132f, 132f);
        Place(top, "Ô_potion_+_ô_xu", 609f, -168f, 570f, 96f);
        Place(top, "Nút_cài_đặt", 972f, -168f, 132f, 132f);

        EditorSceneManager.MarkSceneDirty(fitter.gameObject.scene);
        Debug.Log("Đã canh Main menu theo Figma");
    }

    private static void Place(Transform parent, string name, float x, float y, float w, float h)
    {
        Transform t = parent != null ? parent.Find(name) : null;
        if (t == null) { Debug.LogWarning("Thiếu object: " + name); return; }
        var rt = (RectTransform)t;
        Undo.RecordObject(rt, "Place " + name);
        rt.anchorMin = rt.anchorMax = new Vector2(0f, 1f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = new Vector2(x, y);
        rt.sizeDelta = new Vector2(w, h);
        var img = t.GetComponent<Image>();
        if (img != null) { Undo.RecordObject(img, "Preserve aspect"); img.preserveAspect = true; }
    }
}
#endif
