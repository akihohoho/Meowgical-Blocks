#if UNITY_EDITOR
using System.Reflection;
using UnityEditor;
using UnityEngine;

// Bấm thử các nút chính khi đang Play (không cần chạm màn hình) và in trạng thái game ra Console.
// Menu: Tools > Meowgical > Debug Flow > ...
public static class FlowDebugMenu
{
    private static T Get<T>() where T : Object => Object.FindFirstObjectByType<T>(FindObjectsInactive.Include);

    [MenuItem("Tools/Meowgical/Debug Flow/1 Play")] private static void Play() { Get<GameUI>().Play(); Log("Play"); }
    [MenuItem("Tools/Meowgical/Debug Flow/2 Pause")] private static void Pause() { Get<PauseController>().Pause(); Log("Pause"); }
    [MenuItem("Tools/Meowgical/Debug Flow/3 Resume")] private static void Resume() { Get<PauseController>().Resume(); Log("Resume"); }
    [MenuItem("Tools/Meowgical/Debug Flow/4 Restart (from Pause)")] private static void Restart() { Get<PauseController>().RestartFromPause(); Log("Restart"); }
    [MenuItem("Tools/Meowgical/Debug Flow/5 Home (from Pause)")] private static void Home() { Get<PauseController>().HomeFromPause(); Log("Home"); }
    [MenuItem("Tools/Meowgical/Debug Flow/6 State")] private static void State() => Log("State");

    // Thử nhanh: nhảy tới Level 7 (có mũi tên) và cho mỗi booster 5 lượt
    [MenuItem("Tools/Meowgical/Debug Flow/7 Level 7 + 5 boosters")]
    private static void TestLevel()
    {
        foreach (BoosterType t in System.Enum.GetValues(typeof(BoosterType)))
        {
            PlayerPrefs.SetInt("Booster_" + t, 5);
            PlayerPrefs.SetInt("BoosterGiven_" + t, 1);
        }
        Get<LevelManager>().LoadLevelByIndex(6);
        Log("Level 7");
    }

    // Bấm thử nút booster (giống người chơi bấm)
    [MenuItem("Tools/Meowgical/Debug Flow/8 Press Hourglass")] private static void Hourglass() => Press("booster_Hourglass");
    [MenuItem("Tools/Meowgical/Debug Flow/9 Press Shuffle")] private static void ShuffleBtn() => Press("booster_Shuffle");

    // Bấm Magnet rồi "chạm" khối đầu tiên tìm được
    [MenuItem("Tools/Meowgical/Debug Flow/10 Magnet first block")]
    private static void MagnetTest()
    {
        Press("booster_Magnet");
        var block = Get<BlockInstance>();
        Vector3 p = block.GetComponentInChildren<Collider2D>().bounds.center;
        bool used = Get<BoosterManager>().TryUseOnTap(p);
        Debug.Log($"[Flow] Magnet on {block.name} ({block.ColorType}): tapUsed={used} count={PlayerPrefs.GetInt("Booster_Magnet")}");
    }

    private static void Press(string name)
    {
        var go = GameObject.Find(name);
        if (go == null) { Debug.LogWarning("Không thấy " + name); return; }
        go.GetComponent<UnityEngine.UI.Button>().onClick.Invoke();
        Debug.Log($"[Flow] {name}: count={PlayerPrefs.GetInt("Booster_" + name.Replace("booster_", ""))} time={typeof(GameManager).GetField("timeLeft", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(Get<GameManager>())}");
    }

    // Chụp Game view ra file Temp/flow.png
    [MenuItem("Tools/Meowgical/Debug Flow/Screenshot")]
    private static void Shot() => ScreenCapture.CaptureScreenshot("Temp/flow.png");

    private static void Log(string step)
    {
        var gm = Get<GameManager>();
        var input = Get<InputHandler>();
        var music = Get<MusicFMOD>();
        string snaps = "";
        if (music != null)
        {
            foreach (string f in new[] { "pauseSnap", "duckSnap", "music" })
            {
                var field = typeof(MusicFMOD).GetField(f, BindingFlags.NonPublic | BindingFlags.Instance);
                var inst = (FMOD.Studio.EventInstance)field.GetValue(music);
                string st = "-";
                if (inst.isValid()) { inst.getPlaybackState(out var ps); st = ps.ToString(); }
                snaps += $" {f}={st}";
            }
        }
        Debug.Log($"[Flow] {step}: timeScale={Time.timeScale} input={(input != null && input.enabled)} playing={(gm != null && gm.IsPlaying)}{snaps}");
    }
}
#endif
