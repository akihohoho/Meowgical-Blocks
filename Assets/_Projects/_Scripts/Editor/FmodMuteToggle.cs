#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

// Tắt/bật toàn bộ âm thanh khi test trong Editor: cả FMOD (nhạc, tiếng mèo) lẫn AudioSource của Unity (tiếng hiệu ứng).
// Menu: Tools > Meowgical > Mute FMOD   hoặc phím tắt Ctrl + Shift + M (chỉ có tác dụng lúc đang Play)
public static class FmodMuteToggle
{
    private const string Key = "Meowgical_FmodMuted";

    [MenuItem("Tools/Meowgical/Mute FMOD %#m")]
    private static void Toggle()
    {
        bool muted = !EditorPrefs.GetBool(Key, false);
        EditorPrefs.SetBool(Key, muted);
        Apply(muted);
        string when = Application.isPlaying ? "" : " (sẽ áp dụng khi bấm Play)";
        Debug.Log((muted ? "FMOD: đang TẮT tiếng" : "FMOD: đang BẬT tiếng") + when);
    }

    [MenuItem("Tools/Meowgical/Mute FMOD %#m", true)]
    private static bool ToggleCheck()
    {
        Menu.SetChecked("Tools/Meowgical/Mute FMOD", EditorPrefs.GetBool(Key, false));
        return true;
    }

    // Mỗi lần bấm Play thì áp dụng lại trạng thái tắt tiếng đã chọn
    [InitializeOnLoadMethod]
    private static void Init()
    {
        EditorApplication.playModeStateChanged += state =>
        {
            if (state != PlayModeStateChange.EnteredPlayMode) return;
            bool muted = EditorPrefs.GetBool(Key, false);
            Apply(muted);
            if (muted) Debug.Log("FMOD: đang TẮT tiếng (Ctrl + Shift + M để bật lại)");
        };
    }

    private static void Apply(bool muted)
    {
        // Tiếng hiệu ứng (AudioManager) phát bằng AudioSource của Unity => tắt bằng nút Mute Audio của Unity
        EditorUtility.audioMasterMute = muted;
        if (!Application.isPlaying) return;   // FMOD chỉ chạy lúc Play
        // Nhạc + tiếng mèo phát bằng FMOD => tắt Master bus của FMOD
        FMODUnity.RuntimeManager.GetBus("bus:/").setMute(muted);   // "bus:/" = Master bus
    }
}
#endif
