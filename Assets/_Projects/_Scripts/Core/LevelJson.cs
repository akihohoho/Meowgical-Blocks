using System;
using System.Collections.Generic;
using UnityEngine;

// Đọc file level JSON xuất từ Level Tool (Tools/LevelTool) và dựng thành LevelData để game chạy.
// Các lớp *Json bên dưới có tên trường giống hệt file JSON để JsonUtility đọc được.
// Lưu ý: JsonUtility không đọc được enum dạng chữ ("Red", "Down"...), nên các trường đó để string rồi tự đổi sang enum.
public static class LevelJson
{
    [Serializable] public class PointJson { public int x, y; }

    [Serializable]
    public class BoardJson
    {
        public int width, height;
        public List<PointJson> blocked;     // Ô bị khoét (không đặt được gì)
    }

    [Serializable]
    public class BlockJson
    {
        public string color;
        public List<PointJson> cells;       // Hình khối, toạ độ tương đối, (0,0) là ô gốc
        public PointJson pos;               // Vị trí ô gốc trên bàn
        public string arrowAxis;            // Free / Horizontal / Vertical
        public bool hasLayer;
        public string innerColor;
        public int iceCount;
        public bool isMagic;
        public bool isKey;
        public int lockCount;
        public int keyId;
        public int lockId;
    }

    [Serializable]
    public class DoorJson
    {
        public string color;
        public string direction;            // Up / Down / Left / Right: cửa nằm phía nào của bàn
        public PointJson pos;               // Ô đầu tiên của cửa (nằm ngoài lưới)
        public int length;                  // Cửa dài mấy ô
        public bool isMagic;
        public int iceCount;
    }

    [Serializable]
    public class LevelFile
    {
        public int version;
        public string name;
        public int levelNumber;
        public float timeLimit;
        public string difficulty;           // Easy / Hard / SuperHard
        public string note;
        public BoardJson board;
        public List<BlockJson> blocks;
        public List<DoorJson> doors;
    }

    // Level Tool không lưu cỡ ô: dùng giống các board hiện có, board to thì camera tự lùi ra
    private const float CellSize = 1f;
    private static readonly Vector2 CellDistance = Vector2.one;

    // Đọc 1 file. Lỗi thì báo rõ tên file và trả về null (bỏ qua level đó, game vẫn chạy)
    public static LevelData Load(TextAsset file)
    {
        LevelFile f;
        try { f = JsonUtility.FromJson<LevelFile>(file.text); }
        catch (Exception e)
        {
            Debug.LogError($"[LevelJson] {file.name}: JSON lỗi cú pháp - {e.Message}");
            return null;
        }
        if (f == null || f.board == null || f.board.width <= 0 || f.board.height <= 0)
        {
            Debug.LogError($"[LevelJson] {file.name}: thiếu thông tin bàn chơi (board.width / board.height)");
            return null;
        }

        string label = string.IsNullOrEmpty(f.name) ? file.name : f.name;

        // ---- Bàn chơi ----
        var board = ScriptableObject.CreateInstance<BoardDataSO>();
        board.name = label + "_Board";
        board.Init(new Vector2Int(f.board.width, f.board.height), CellSize, CellDistance, ToCells(f.board.blocked));

        // ---- Khối: mỗi khối có hình riêng nên tạo 1 BlockDataSO riêng ----
        var blocks = new List<BlockPlacement>();
        if (f.blocks != null)
        {
            for (int i = 0; i < f.blocks.Count; i++)
            {
                BlockJson b = f.blocks[i];
                var shape = ScriptableObject.CreateInstance<BlockDataSO>();
                shape.name = $"{label}_Block{i}";
                ColorType color = Parse(b.color, ColorType.Red, label, "màu khối");
                shape.Init(color, ToCells(b.cells));

                blocks.Add(new BlockPlacement
                {
                    blockType = shape,
                    pos = ToVector(b.pos),
                    arrowAxis = Parse(b.arrowAxis, MoveAxis.Free, label, "arrowAxis"),
                    hasLayer = b.hasLayer,
                    innerColor = Parse(b.innerColor, color, label, "innerColor"),
                    iceCount = b.iceCount,
                    isMagic = b.isMagic,
                    isKey = b.isKey,
                    lockCount = b.lockCount,
                    keyId = b.keyId,
                    lockId = b.lockId,
                });
            }
        }

        // ---- Cửa: Up/Down trải ngang (length x 1), Left/Right trải dọc (1 x length), giống doorCells() của Level Tool ----
        var doors = new List<DoorPlacement>();
        if (f.doors != null)
        {
            for (int i = 0; i < f.doors.Count; i++)
            {
                DoorJson d = f.doors[i];
                Direction dir = Parse(d.direction, Direction.None, label, "hướng cửa");
                if (dir == Direction.None)
                {
                    Debug.LogError($"[LevelJson] {label}: cửa thứ {i} không có hướng, bỏ qua cửa này");
                    continue;
                }
                int length = Mathf.Max(1, d.length);
                bool horizontal = dir == Direction.Up || dir == Direction.Down;

                var type = ScriptableObject.CreateInstance<DoorDataSO>();
                type.name = $"{label}_Door{i}";
                type.Init(horizontal ? new Vector2Int(length, 1) : new Vector2Int(1, length),
                    Parse(d.color, ColorType.Red, label, "màu cửa"));

                doors.Add(new DoorPlacement
                {
                    pos = ToVector(d.pos),
                    doorType = type,
                    direction = dir,
                    isMagic = d.isMagic,
                    iceCount = d.iceCount,
                });
            }
        }

        var level = ScriptableObject.CreateInstance<LevelData>();
        level.name = label;
        level.Init(f.levelNumber, f.timeLimit > 0 ? f.timeLimit : 300f,
            Parse(f.difficulty, LevelDifficulty.Easy, label, "difficulty"), board, blocks, doors);
        return level;
    }

    private static Vector2Int ToVector(PointJson p) => p == null ? Vector2Int.zero : new Vector2Int(p.x, p.y);

    private static List<Vector2Int> ToCells(List<PointJson> points)
    {
        var list = new List<Vector2Int>();
        if (points != null) foreach (PointJson p in points) list.Add(ToVector(p));
        return list;
    }

    // Đổi chữ sang enum, sai tên thì báo lỗi và dùng giá trị mặc định
    private static T Parse<T>(string value, T fallback, string level, string field) where T : struct
    {
        if (string.IsNullOrEmpty(value)) return fallback;
        if (Enum.TryParse(value, true, out T result)) return result;
        Debug.LogError($"[LevelJson] {level}: {field} \"{value}\" không có trong {typeof(T).Name}, dùng {fallback}");
        return fallback;
    }
}
