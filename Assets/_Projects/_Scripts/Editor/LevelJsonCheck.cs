#if UNITY_EDITOR
using System.Linq;
using UnityEditor;
using UnityEngine;

// Đọc thử mọi file level JSON trong Resources/Levels và in tóm tắt ra Console (lỗi thì báo tên file).
// Menu: Tools > Meowgical > Check Level JSON
public static class LevelJsonCheck
{
    [MenuItem("Tools/Meowgical/Check Level JSON")]
    public static void Check()
    {
        TextAsset[] files = Resources.LoadAll<TextAsset>("Levels");
        if (files.Length == 0) { Debug.LogWarning("Resources/Levels chưa có file .json nào"); return; }

        foreach (TextAsset f in files.OrderBy(x => x.name))
        {
            LevelData lv = LevelJson.Load(f);
            if (lv == null) continue;   // LevelJson đã báo lỗi

            var b = lv.BoardData;
            string blocks = string.Join(" | ", lv.BlockList.Select(p =>
                $"{p.blockType.colorType}@{p.pos} {p.blockType.Child.Count}ô" + Extra(p)));
            string doors = string.Join(" | ", lv.DoorList.Select(d =>
                $"{d.doorType.Color} {d.direction}@{d.pos} size{d.doorType.Size}" + (d.isMagic ? " magic" : "") + (d.iceCount > 0 ? $" ice{d.iceCount}" : "")));
            Debug.Log($"[Level #{lv.LevelNumber}] {f.name} | {lv.Difficulty} | {lv.TimeLimit}s | bàn {b.BoardSize} khoét {b.UnValidCells.Count} ô\n" +
                      $"Khối ({lv.BlockList.Count}): {blocks}\nCửa ({lv.DoorList.Count}): {doors}");
        }
    }

    private static string Extra(BlockPlacement p)
    {
        string s = "";
        if (p.arrowAxis != MoveAxis.Free) s += " arrow" + p.arrowAxis;
        if (p.hasLayer) s += " layer>" + p.innerColor;
        if (p.iceCount > 0) s += " ice" + p.iceCount;
        if (p.isMagic) s += " magic";
        if (p.keyId > 0) s += " key" + p.keyId;
        if (p.lockId > 0) s += " lock" + p.lockId;
        return s;
    }
}
#endif
