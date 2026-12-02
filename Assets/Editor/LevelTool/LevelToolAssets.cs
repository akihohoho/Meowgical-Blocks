using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

// Tìm và tạo asset level, board, khối, cửa theo đúng định dạng hiện có của game
public static class LevelToolAssets
{
    public const string LevelFolder = "Assets/_Projects/DataSO/Level";
    public const string BoardFolder = "Assets/_Projects/DataSO/Board";
    public const string BlockFolder = "Assets/_Projects/DataSO/Block";
    public const string DoorFolder = "Assets/_Projects/DataSO/Door";

    // Hình mẫu sẵn có, đã chuẩn hóa (ô thấp nhất bên trái = 0,0)
    public static readonly Vector2Int[][] PresetShapes =
    {
        new[] { V(0, 0) },
        new[] { V(0, 0), V(1, 0) },
        new[] { V(0, 0), V(1, 0), V(2, 0) },
        new[] { V(0, 0), V(1, 0), V(2, 0), V(3, 0) },
        new[] { V(0, 0), V(1, 0), V(0, 1), V(1, 1) },
        new[] { V(0, 0), V(1, 0), V(0, 1) },
        new[] { V(0, 0), V(1, 0), V(0, 1), V(0, 2) },
        new[] { V(0, 0), V(1, 0), V(1, 1), V(1, 2) },
        new[] { V(0, 0), V(1, 0), V(2, 0), V(1, 1) },
        new[] { V(0, 0), V(1, 0), V(1, 1), V(2, 1) },
        new[] { V(1, 0), V(2, 0), V(0, 1), V(1, 1) },
        new[] { V(0, 0), V(1, 0), V(2, 0), V(0, 1), V(2, 1) },
        new[] { V(1, 0), V(0, 1), V(1, 1), V(2, 1), V(1, 2) },
    };

    private static Vector2Int V(int x, int y) => new Vector2Int(x, y);

    public static List<T> FindAll<T>(string folder) where T : ScriptableObject
    {
        return AssetDatabase.FindAssets("t:" + typeof(T).Name, new[] { folder })
            .Select(guid => AssetDatabase.LoadAssetAtPath<T>(AssetDatabase.GUIDToAssetPath(guid)))
            .Where(asset => asset != null)
            .OrderBy(asset => asset.name)
            .ToList();
    }

    // ---- Hình khối ----

    public static List<Vector2Int> Normalize(IEnumerable<Vector2Int> cells)
    {
        List<Vector2Int> list = cells.Distinct().ToList();
        if (list.Count == 0) return list;
        int minX = list.Min(c => c.x), minY = list.Min(c => c.y);
        return list.Select(c => new Vector2Int(c.x - minX, c.y - minY))
            .OrderBy(c => c.y).ThenBy(c => c.x).ToList();
    }

    public static string ShapeKey(IEnumerable<Vector2Int> cells)
    {
        return string.Join(";", Normalize(cells).Select(c => c.x + "," + c.y));
    }

    // Xoay 90 độ theo chiều kim đồng hồ: (x, y) -> (y, -x)
    public static List<Vector2Int> Rotate(IEnumerable<Vector2Int> cells) => Normalize(cells.Select(c => new Vector2Int(c.y, -c.x)));

    public static List<Vector2Int> Flip(IEnumerable<Vector2Int> cells) => Normalize(cells.Select(c => new Vector2Int(-c.x, c.y)));

    public static Vector2Int MinCell(IEnumerable<Vector2Int> cells)
    {
        List<Vector2Int> list = cells.ToList();
        return new Vector2Int(list.Min(c => c.x), list.Min(c => c.y));
    }

    // Game lưu hình + màu chung 1 asset, nên mỗi tổ hợp hình × màu là 1 BlockDataSO
    public static BlockDataSO FindOrCreateBlock(ColorType color, IEnumerable<Vector2Int> shape)
    {
        string key = ShapeKey(shape);
        BlockDataSO found = FindAll<BlockDataSO>(BlockFolder)
            .FirstOrDefault(b => b.colorType == color && b.Child != null && ShapeKey(b.Child) == key);
        if (found != null) return found;

        List<Vector2Int> cells = Normalize(shape);
        BlockDataSO block = ScriptableObject.CreateInstance<BlockDataSO>();
        string folder = EnsureFolder(BlockFolder + "/" + color);
        string path = AssetDatabase.GenerateUniqueAssetPath(folder + "/Shape_" + key.Replace(";", "_").Replace(",", "") + ".asset");
        AssetDatabase.CreateAsset(block, path);

        SerializedObject so = new SerializedObject(block);
        so.FindProperty("color").enumValueIndex = (int)color;
        SetVectorList(so.FindProperty("child"), cells);
        so.ApplyModifiedPropertiesWithoutUndo();
        AssetDatabase.SaveAssets();
        return block;
    }

    // Tìm cửa theo màu thật trong file, không theo tên thư mục (tên thư mục hiện đang lệch màu)
    public static DoorDataSO FindOrCreateDoor(ColorType color, Vector2Int size)
    {
        DoorDataSO found = FindAll<DoorDataSO>(DoorFolder).FirstOrDefault(d => d.Color == color && d.Size == size);
        if (found != null) return found;

        DoorDataSO door = ScriptableObject.CreateInstance<DoorDataSO>();
        string folder = EnsureFolder(DoorFolder + "/" + color);
        string path = AssetDatabase.GenerateUniqueAssetPath(folder + "/" + size.x + "x" + size.y + ".asset");
        AssetDatabase.CreateAsset(door, path);

        SerializedObject so = new SerializedObject(door);
        so.FindProperty("color").enumValueIndex = (int)color;
        so.FindProperty("size").vector2IntValue = size;
        so.ApplyModifiedPropertiesWithoutUndo();
        AssetDatabase.SaveAssets();
        return door;
    }

    // ---- Level và board ----

    public static BoardDataSO CreateBoard(string name, Vector2Int size, IEnumerable<Vector2Int> blocked)
    {
        BoardDataSO board = ScriptableObject.CreateInstance<BoardDataSO>();
        string path = AssetDatabase.GenerateUniqueAssetPath(EnsureFolder(BoardFolder) + "/" + name + ".asset");
        AssetDatabase.CreateAsset(board, path);

        SerializedObject so = new SerializedObject(board);
        so.FindProperty("boardSize").vector2IntValue = size;
        so.FindProperty("cellSize").floatValue = 1f;
        so.FindProperty("cellDistance").vector2Value = Vector2.one;
        SetVectorList(so.FindProperty("unValidCells"), blocked);
        so.ApplyModifiedPropertiesWithoutUndo();
        return board;
    }

    public static BoardDataSO CloneBoard(BoardDataSO source, string name)
    {
        return CreateBoard(name, source.BoardSize, source.UnValidCells ?? new List<Vector2Int>());
    }

    public static LevelData CreateLevel(string name, BoardDataSO board, int number, float time)
    {
        LevelData level = ScriptableObject.CreateInstance<LevelData>();
        string path = AssetDatabase.GenerateUniqueAssetPath(EnsureFolder(LevelFolder) + "/" + name + ".asset");
        AssetDatabase.CreateAsset(level, path);

        SerializedObject so = new SerializedObject(level);
        so.FindProperty("levelNumber").intValue = number;
        so.FindProperty("timeLimit").floatValue = time;
        so.FindProperty("boardData").objectReferenceValue = board;
        so.ApplyModifiedPropertiesWithoutUndo();
        AssetDatabase.SaveAssets();
        return level;
    }

    // Nhân bản level kèm board riêng, để sửa bản mới không ảnh hưởng bản cũ
    public static LevelData DuplicateLevel(LevelData source)
    {
        string sourcePath = AssetDatabase.GetAssetPath(source);
        string path = AssetDatabase.GenerateUniqueAssetPath(sourcePath);
        AssetDatabase.CopyAsset(sourcePath, path);
        LevelData copy = AssetDatabase.LoadAssetAtPath<LevelData>(path);

        if (source.BoardData != null)
        {
            SerializedObject so = new SerializedObject(copy);
            so.FindProperty("boardData").objectReferenceValue = CloneBoard(source.BoardData, copy.name + "_Board");
            so.ApplyModifiedPropertiesWithoutUndo();
        }
        AssetDatabase.SaveAssets();
        return copy;
    }

    public static int CountLevelsUsingBoard(BoardDataSO board)
    {
        if (board == null) return 0;
        return FindAll<LevelData>(LevelFolder).Count(level => level.BoardData == board);
    }

    public static string NextLevelName()
    {
        HashSet<string> names = new HashSet<string>(FindAll<LevelData>(LevelFolder).Select(l => l.name));
        for (int i = 1; ; i++)
        {
            string name = "Level_" + i.ToString("000");
            if (!names.Contains(name)) return name;
        }
    }

    public static void SetVectorList(SerializedProperty list, IEnumerable<Vector2Int> values)
    {
        List<Vector2Int> items = values.ToList();
        list.arraySize = items.Count;
        for (int i = 0; i < items.Count; i++) list.GetArrayElementAtIndex(i).vector2IntValue = items[i];
    }

    private static string EnsureFolder(string folder)
    {
        if (AssetDatabase.IsValidFolder(folder)) return folder;
        string parent = Path.GetDirectoryName(folder).Replace('\\', '/');
        EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent, Path.GetFileName(folder));
        return folder;
    }
}
