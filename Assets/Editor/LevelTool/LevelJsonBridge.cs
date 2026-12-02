using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Cầu nối giữa app xếp level (Tools/LevelTool/index.html) và game: đổi JSON <-> LevelData
// Menu: Tools > Meowgical > Nhập level từ JSON / Xuất level ra JSON
public static class LevelJsonBridge
{
    private const string DefaultFolder = "LevelsJson"; // Nằm ngoài Assets nên không vào build

    [Serializable]
    private class BoardJson
    {
        public int width;
        public int height;
        public List<Vector2Int> blocked = new List<Vector2Int>();
    }

    [Serializable]
    private class BlockJson
    {
        public string color;
        public List<Vector2Int> cells = new List<Vector2Int>(); // Đã chuẩn hóa: ô dưới-trái là (0,0)
        public Vector2Int pos;                                   // Vị trí ô dưới-trái trên bàn
        public string arrowAxis = "Free";
        public bool hasLayer;
        public string innerColor;
        public int iceCount;
        public bool isMagic;
        public bool isKey;
        public int lockCount;
    }

    [Serializable]
    private class DoorJson
    {
        public string color;
        public string direction;
        public Vector2Int pos;
        public int length;
        public bool isMagic;
        public int iceCount;
    }

    [Serializable]
    private class LevelJson
    {
        public int version = 1;
        public string name;
        public int levelNumber;
        public float timeLimit;
        public string difficulty;
        public BoardJson board = new BoardJson();
        public List<BlockJson> blocks = new List<BlockJson>();
        public List<DoorJson> doors = new List<DoorJson>();
    }

    [MenuItem("Tools/Meowgical/Xuất level ra JSON")]
    private static void ExportAll()
    {
        string folder = EditorUtility.SaveFolderPanel("Chọn thư mục lưu JSON", DefaultFolder, "");
        if (string.IsNullOrEmpty(folder)) return;

        int count = 0;
        foreach (LevelData level in LevelToolAssets.FindAll<LevelData>(LevelToolAssets.LevelFolder))
        {
            File.WriteAllText(Path.Combine(folder, level.name + ".json"), JsonUtility.ToJson(ToJson(level), true));
            count++;
        }
        EditorUtility.DisplayDialog("Xuất level", "Đã xuất " + count + " level vào\n" + folder, "OK");
    }

    [MenuItem("Tools/Meowgical/Nhập level từ JSON")]
    private static void ImportAll()
    {
        string folder = EditorUtility.OpenFolderPanel("Chọn thư mục chứa JSON level", DefaultFolder, "");
        if (string.IsNullOrEmpty(folder)) return;

        List<LevelData> imported = new List<LevelData>();
        List<string> errors = new List<string>();
        foreach (string path in Directory.GetFiles(folder, "*.json"))
        {
            try { imported.Add(FromJson(JsonUtility.FromJson<LevelJson>(File.ReadAllText(path)))); }
            catch (Exception e) { errors.Add(Path.GetFileName(path) + ": " + e.Message); }
        }
        AssetDatabase.SaveAssets();

        string message = "Đã nhập " + imported.Count + " level." + (errors.Count > 0 ? "\n\nLỗi:\n" + string.Join("\n", errors) : "");
        if (imported.Count > 0 && EditorUtility.DisplayDialog("Nhập level", message + "\n\nCập nhật thứ tự level của LevelManager trong scene đang mở theo levelNumber?", "Cập nhật", "Bỏ qua"))
        {
            UpdateGameOrder(imported);
        }
        else if (imported.Count == 0)
        {
            EditorUtility.DisplayDialog("Nhập level", message, "OK");
        }
    }

    private static LevelJson ToJson(LevelData level)
    {
        LevelToolModel model = new LevelToolModel();
        model.Load(level);
        return new LevelJson
        {
            name = level.name,
            levelNumber = model.levelNumber,
            timeLimit = model.timeLimit,
            difficulty = model.difficulty.ToString(),
            board = new BoardJson { width = model.size.x, height = model.size.y, blocked = model.blocked.OrderBy(c => c.y).ThenBy(c => c.x).ToList() },
            blocks = model.blocks.Where(b => b.type != null && b.type.Child != null).Select(b => new BlockJson
            {
                color = b.type.colorType.ToString(),
                cells = LevelToolAssets.Normalize(b.type.Child),
                pos = b.pos + LevelToolAssets.MinCell(b.type.Child),
                arrowAxis = b.arrowAxis.ToString(),
                hasLayer = b.hasLayer,
                innerColor = b.innerColor.ToString(),
                iceCount = b.iceCount,
                isMagic = b.isMagic,
                isKey = b.isKey,
                lockCount = b.lockCount
            }).ToList(),
            doors = model.doors.Where(d => d.type != null).Select(d => new DoorJson
            {
                color = d.type.Color.ToString(),
                direction = d.direction.ToString(),
                pos = d.pos,
                length = d.direction == Direction.Up || d.direction == Direction.Down ? d.type.Size.x : d.type.Size.y,
                isMagic = d.isMagic,
                iceCount = d.iceCount
            }).ToList()
        };
    }

    // Cập nhật level cùng tên nếu đã có (giữ nguyên asset để scene không mất tham chiếu), chưa có thì tạo mới
    private static LevelData FromJson(LevelJson data)
    {
        if (string.IsNullOrWhiteSpace(data.name)) throw new Exception("thiếu tên level");

        LevelData level = LevelToolAssets.FindAll<LevelData>(LevelToolAssets.LevelFolder).FirstOrDefault(l => l.name == data.name)
                          ?? LevelToolAssets.CreateLevel(data.name, null, data.levelNumber, data.timeLimit);

        LevelToolModel model = new LevelToolModel();
        model.Load(level);
        model.levelNumber = data.levelNumber;
        model.timeLimit = data.timeLimit;
        model.difficulty = Parse(data.difficulty, LevelDifficulty.Easy);
        model.size = new Vector2Int(data.board.width, data.board.height);
        model.blocked = new HashSet<Vector2Int>(data.board.blocked ?? new List<Vector2Int>());

        model.blocks = (data.blocks ?? new List<BlockJson>()).Select(b =>
        {
            ColorType color = Parse(b.color, ColorType.Red);
            BlockDataSO type = LevelToolAssets.FindOrCreateBlock(color, b.cells);
            return new LevelToolModel.BlockItem
            {
                type = type,
                // Asset tìm được có thể đặt gốc ở ô khác, nên bù lại theo ô dưới-trái
                pos = b.pos + LevelToolAssets.MinCell(b.cells) - LevelToolAssets.MinCell(type.Child),
                arrowAxis = Parse(b.arrowAxis, MoveAxis.Free),
                hasLayer = b.hasLayer,
                innerColor = Parse(b.innerColor, color),
                iceCount = b.iceCount,
                isMagic = b.isMagic,
                isKey = b.isKey,
                lockCount = b.lockCount
            };
        }).ToList();

        model.doors = (data.doors ?? new List<DoorJson>()).Select(d =>
        {
            Direction direction = Parse(d.direction, Direction.Down);
            int length = Mathf.Max(1, d.length);
            Vector2Int size = direction == Direction.Up || direction == Direction.Down ? new Vector2Int(length, 1) : new Vector2Int(1, length);
            return new LevelToolModel.DoorItem
            {
                type = LevelToolAssets.FindOrCreateDoor(Parse(d.color, ColorType.Red), size),
                pos = d.pos,
                direction = direction,
                isMagic = d.isMagic,
                iceCount = d.iceCount
            };
        }).ToList();

        model.SaveBoard("Nhập level JSON");
        model.SaveLevel("Nhập level JSON");
        return level;
    }

    // Gộp level vừa nhập vào list levels của LevelManager rồi xếp theo levelNumber
    private static void UpdateGameOrder(List<LevelData> imported)
    {
        LevelManager manager = UnityEngine.Object.FindFirstObjectByType<LevelManager>(FindObjectsInactive.Include);
        if (manager == null)
        {
            EditorUtility.DisplayDialog("Nhập level", "Không tìm thấy LevelManager. Hãy mở _TestScene rồi nhập lại.", "OK");
            return;
        }

        SerializedObject so = new SerializedObject(manager);
        SerializedProperty list = so.FindProperty("levels");
        List<LevelData> levels = new List<LevelData>();
        for (int i = 0; i < list.arraySize; i++)
        {
            if (list.GetArrayElementAtIndex(i).objectReferenceValue is LevelData level) levels.Add(level);
        }
        levels.AddRange(imported.Where(l => !levels.Contains(l)));
        levels = levels.OrderBy(l => l.LevelNumber).ThenBy(l => l.name).ToList();

        list.arraySize = levels.Count;
        for (int i = 0; i < levels.Count; i++) list.GetArrayElementAtIndex(i).objectReferenceValue = levels[i];
        so.ApplyModifiedProperties();
        EditorSceneManager.MarkSceneDirty(manager.gameObject.scene);
        EditorUtility.DisplayDialog("Nhập level", "Đã xếp " + levels.Count + " level theo levelNumber. Bấm Ctrl+S để lưu scene.", "OK");
    }

    private static T Parse<T>(string value, T fallback) where T : struct
    {
        return Enum.TryParse(value, out T result) ? result : fallback;
    }
}
