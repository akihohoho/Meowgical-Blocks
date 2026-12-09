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
        Set(so, "blocked", A + "SFX/Block/block_blocked_01.ogg");   // Khối đụng tường / đụng khối khác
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

        // Bảng tiếng sự kiện: (loại, file, âm lượng)
        var events = new (SfxType type, string path, float volume)[]
        {
            (SfxType.IceCrack, "SFX/Mechanic/mechanic_icebreak_01.ogg", 0.35f),
            (SfxType.IceBreak, "SFX/Mechanic/mechanic_icebreak_01.ogg", 0.9f),
            (SfxType.LockTick, "SFX/Economy/reward_star_01.ogg", 0.6f),
            (SfxType.Unlock, "SFX/Mechanic/mechanic_unlock_01.ogg", 0.9f),
            (SfxType.KeyCollect, "SFX/Economy/reward_unlock_01.ogg", 0.7f),
            (SfxType.LayerPeel, "SFX/Block/block_eat_01.ogg", 0.7f),
            (SfxType.BoosterHourglass, "SFX/Booster/booster_hourglass_01.ogg", 0.9f),
            (SfxType.BoosterMagnet, "SFX/Booster/booster_magnet_01.ogg", 0.9f),
            (SfxType.BoosterWand, "SFX/Booster/booster_wand_01.ogg", 0.9f),
            (SfxType.BoosterShuffle, "SFX/UI/ui_whoosh_01.ogg", 0.9f),
            (SfxType.BoosterSelect, "SFX/Booster/magic_spellready_01.ogg", 0.7f),
            (SfxType.BoosterDeny, "SFX/Booster/magic_fizzle_01.ogg", 0.6f),
            (SfxType.Buy, "SFX/Economy/shop_buy_01.wav", 0.8f),
            (SfxType.NewBooster, "SFX/Economy/reward_unlock_02.ogg", 0.9f),
            (SfxType.Popup, "SFX/UI/ui_popup_01.ogg", 0.5f),
            (SfxType.LockedTap, "SFX/UI/ui_cancel_01.ogg", 0.6f),
            (SfxType.Click, "SFX/UI/ui_click_01.ogg", 1f),
            (SfxType.Toggle, "SFX/UI/ui_toggle_01.ogg", 0.9f),
            (SfxType.CoinArrive, "SFX/Economy/coin_get_01.ogg", 0.5f),
            (SfxType.LifeLost, "SFX/UI/ui_cancel_02.ogg", 0.7f),
            (SfxType.WrongDoor, "SFX/UI/ui_back_01.ogg", 0.6f),
        };
        SerializedProperty list = so.FindProperty("eventClips");
        list.arraySize = events.Length;
        for (int i = 0; i < events.Length; i++)
        {
            SerializedProperty e = list.GetArrayElementAtIndex(i);
            e.FindPropertyRelative("type").enumValueIndex = (int)events[i].type;
            e.FindPropertyRelative("clip").objectReferenceValue = Load(A + events[i].path);
            e.FindPropertyRelative("volume").floatValue = events[i].volume;
        }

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
