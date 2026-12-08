#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Gắn BoardCameraFitter lên Main Camera và nối sẵn các tham chiếu.
// Menu: Tools > Meowgical > Setup Board Camera. Chạy lại bao nhiêu lần cũng được.
public static class BoardCameraSetup
{
    [MenuItem("Tools/Meowgical/Setup Board Camera")]
    public static void Setup()
    {
        Camera cam = Camera.main;
        var level = Object.FindFirstObjectByType<LevelManager>(FindObjectsInactive.Include);
        var pause = Object.FindFirstObjectByType<PauseController>(FindObjectsInactive.Include);
        if (cam == null || level == null || pause == null) { Debug.LogError("Thiếu Main Camera / LevelManager / PauseController"); return; }

        var fitter = cam.GetComponent<BoardCameraFitter>();
        if (fitter == null) fitter = Undo.AddComponent<BoardCameraFitter>(cam.gameObject);

        var levelSo = new SerializedObject(level);
        Transform hud = pause.transform.Find("HUD");

        var so = new SerializedObject(fitter);
        var targets = so.FindProperty("targets");
        targets.arraySize = 2;
        targets.GetArrayElementAtIndex(0).objectReferenceValue = levelSo.FindProperty("boardContainer").objectReferenceValue;
        targets.GetArrayElementAtIndex(1).objectReferenceValue = levelSo.FindProperty("doorContainer").objectReferenceValue;
        so.FindProperty("topLimit").objectReferenceValue = hud.Find("Counters/coin_counter");
        so.FindProperty("bottomLimit").objectReferenceValue = hud.Find("Boosters/booster_Wand");
        so.ApplyModifiedProperties();

        levelSo.FindProperty("cameraFitter").objectReferenceValue = fitter;
        levelSo.ApplyModifiedProperties();

        EditorSceneManager.MarkSceneDirty(cam.gameObject.scene);
        Debug.Log("Đã gắn BoardCameraFitter cho Main Camera");
    }
}
#endif
