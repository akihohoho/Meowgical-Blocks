#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Gán các file âm thanh vào AudioManager theo thư mục Audio đã chia lại.
// Menu: Tools > Meowgical > Assign Audio Clips. Chạy lại bao nhiêu lần cũng được.
public static class AudioClipsAssign
{
    private const string A = "Assets/_Projects/Audio/";

    [MenuItem("Tools/Meowgical/Assign Audio Clips")]
    public static void Apply()
    {
        var am = Object.FindFirstObjectByType<AudioManager>(FindObjectsInactive.Include);
        if (am == null) { Debug.LogError("Không tìm thấy AudioManager trong scene"); return; }

        var so = new SerializedObject(am);
        Set(so, "click", A + "SFX/UI/ui_click_01.ogg");
        Set(so, "tap", A + "SFX/UI/ui_click_02.ogg");
        Set(so, "pick", A + "SFX/Block/block_pick_01.ogg");
        so.FindProperty("blocked").objectReferenceValue = null; // tạm tắt tiếng đụng tường, file để sẵn: SFX/Block/block_blocked_01
        Set(so, "eat", A + "SFX/Block/block_eat_01.ogg");
        Set(so, "tick", A + "SFX/Timer/timer_tick_01.ogg");
        Set(so, "win", A + "SFX/Result/result_win_01.wav");
        Set(so, "lose", A + "SFX/Result/result_lose_01_meowpoof.wav");

        // Chỉ dùng tiếng đi gốc: trộn nhiều loại tiếng khác nhau nghe rối và khó chịu
        string[] moves = { A + "SFX/Block/block_move_01.wav" };
        so.FindProperty("moveMinGap").floatValue = 0.09f;
        so.FindProperty("moveVolume").floatValue = 0.35f;
        SerializedProperty arr = so.FindProperty("moveVariants");
        arr.arraySize = moves.Length;
        for (int i = 0; i < moves.Length; i++)
            arr.GetArrayElementAtIndex(i).objectReferenceValue = Load(moves[i]);

        so.ApplyModifiedProperties();
        EditorSceneManager.MarkSceneDirty(am.gameObject.scene);
        EditorSceneManager.SaveScene(am.gameObject.scene);
        Debug.Log("AudioManager: đã gán đủ file âm thanh và lưu scene.");
    }

    private static void Set(SerializedObject so, string field, string path)
    {
        SerializedProperty p = so.FindProperty(field);
        if (p == null) { Debug.LogWarning("AudioManager không có ô " + field); return; }
        p.objectReferenceValue = Load(path);
    }

    private static AudioClip Load(string path)
    {
        var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(path);
        if (clip == null) Debug.LogWarning("Không tìm thấy file " + path);
        return clip;
    }
}
#endif
