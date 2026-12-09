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

    // Mở popup Profile như người chơi bấm avatar ở Main Menu
    [MenuItem("Tools/Meowgical/Debug Flow/13 Open Profile")]
    private static void OpenProfile()
    {
        var go = GameObject.Find("Avatar_Mochi");
        var btn = go != null ? go.GetComponent<UnityEngine.UI.Button>() : null;
        if (btn == null) { Debug.LogWarning("Không thấy nút Avatar_Mochi"); return; }
        btn.onClick.Invoke();
    }

    // Xoá dấu đã xem tutorial Level 1 + giới thiệu mechanic để xem lại
    [MenuItem("Tools/Meowgical/Debug Flow/14 Reset tutorials")]
    private static void ResetTutorials()
    {
        MechanicIntro.ResetSeen();
        Debug.Log("[Flow] Đã reset popup mechanic. Tutorial Level 1 hiện lại mỗi lượt.");
    }

    [MenuItem("Tools/Meowgical/Debug Flow/12 Level 6")]
    private static void Level6() { Get<LevelManager>().LoadLevelByIndex(5); Log("Level 6"); }

    // In ra các UI nằm dưới tâm từng nút booster (cái đầu tiên là cái nhận click)
    [MenuItem("Tools/Meowgical/Debug Flow/11 Raycast boosters")]
    private static void RaycastBoosters()
    {
        foreach (string n in new[] { "booster_Hourglass", "booster_Magnet", "booster_Shuffle", "booster_Wand" })
        {
            var go = GameObject.Find(n);
            if (go == null) { Debug.Log("[Flow] missing " + n); continue; }
            var rt = (RectTransform)go.transform;
            Canvas c = go.GetComponentInParent<Canvas>().rootCanvas;
            Camera cam = c.renderMode == RenderMode.ScreenSpaceOverlay ? null : c.worldCamera;
            Vector2 screen = RectTransformUtility.WorldToScreenPoint(cam, rt.TransformPoint(rt.rect.center));
            var data = new UnityEngine.EventSystems.PointerEventData(UnityEngine.EventSystems.EventSystem.current) { position = screen };
            var hits = new System.Collections.Generic.List<UnityEngine.EventSystems.RaycastResult>();
            UnityEngine.EventSystems.EventSystem.current.RaycastAll(data, hits);
            string s = "";
            for (int i = 0; i < Mathf.Min(4, hits.Count); i++) s += " > " + hits[i].gameObject.name;
            var btn = go.GetComponent<UnityEngine.UI.Button>();
            Debug.Log($"[Flow] {n} at {screen} interactable={(btn != null && btn.interactable)} hits:{s}");
        }
    }

    private static void Press(string name)
    {
        var go = GameObject.Find(name);
        if (go == null) { Debug.LogWarning("Không thấy " + name); return; }
        go.GetComponent<UnityEngine.UI.Button>().onClick.Invoke();
        Debug.Log($"[Flow] {name}: count={PlayerPrefs.GetInt("Booster_" + name.Replace("booster_", ""))} time={typeof(GameManager).GetField("timeLeft", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(Get<GameManager>())}");
    }

    // Thử xu / tim: ép thắng hoặc thua ngay, rồi in số xu + tim
    [MenuItem("Tools/Meowgical/Debug Flow/11 Force Win")] private static void ForceWin() => End(true);
    [MenuItem("Tools/Meowgical/Debug Flow/12 Force Lose")] private static void ForceLose() => End(false);
    [MenuItem("Tools/Meowgical/Debug Flow/13 Press Next (claim coins)")] private static void Next() { Get<GameUI>().OnNextLevel(); Wallet_(); }
    [MenuItem("Tools/Meowgical/Debug Flow/14 Coins and Lives")] private static void Wallet_() =>
        Debug.Log($"[Flow] coins={Wallet.Coins} lives={Lives.Count} next={Lives.TimeToNext}");

    private static void End(bool win)
    {
        typeof(GameManager).GetMethod("EndGame", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(Get<GameManager>(), new object[] { win });
        Wallet_();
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
