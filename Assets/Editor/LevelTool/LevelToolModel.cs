using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

// Bản sao dữ liệu 1 level để vẽ và sửa. Mọi thay đổi được ghi ngược vào asset qua SerializedObject (có Undo)
public class LevelToolModel
{
    public class BlockItem
    {
        public BlockDataSO type;
        public Vector2Int pos;
        public MoveAxis arrowAxis;
        public bool hasLayer;
        public ColorType innerColor;
        public int iceCount;
        public bool isMagic;
        public bool isKey;
        public int lockCount;

        public IEnumerable<Vector2Int> Cells => type == null || type.Child == null
            ? Enumerable.Empty<Vector2Int>()
            : type.Child.Select(offset => pos + offset);
    }

    public class DoorItem
    {
        public DoorDataSO type;
        public Vector2Int pos;
        public Direction direction;
        public bool isMagic;
        public int iceCount;

        public IEnumerable<Vector2Int> Cells
        {
            get
            {
                if (type == null) yield break;
                for (int i = 0; i < type.Size.x; i++)
                    for (int j = 0; j < type.Size.y; j++)
                        yield return pos + new Vector2Int(i, j);
            }
        }
    }

    public LevelData level;
    public BoardDataSO board;
    public Vector2Int size;
    public HashSet<Vector2Int> blocked = new HashSet<Vector2Int>();
    public List<BlockItem> blocks = new List<BlockItem>();
    public List<DoorItem> doors = new List<DoorItem>();
    public int levelNumber;
    public float timeLimit;
    public LevelDifficulty difficulty;

    public bool IsValidCell(Vector2Int cell)
    {
        return cell.x >= 0 && cell.y >= 0 && cell.x < size.x && cell.y < size.y && !blocked.Contains(cell);
    }

    public void Load(LevelData source)
    {
        level = source;
        blocks.Clear();
        doors.Clear();
        blocked.Clear();
        if (level == null) return;

        SerializedObject so = new SerializedObject(level);
        levelNumber = so.FindProperty("levelNumber").intValue;
        timeLimit = so.FindProperty("timeLimit").floatValue;
        difficulty = (LevelDifficulty)so.FindProperty("difficulty").enumValueIndex;
        board = so.FindProperty("boardData").objectReferenceValue as BoardDataSO;

        SerializedProperty blockList = so.FindProperty("blockList");
        for (int i = 0; i < blockList.arraySize; i++)
        {
            SerializedProperty item = blockList.GetArrayElementAtIndex(i);
            blocks.Add(new BlockItem
            {
                type = item.FindPropertyRelative("blockType").objectReferenceValue as BlockDataSO,
                pos = item.FindPropertyRelative("pos").vector2IntValue,
                arrowAxis = (MoveAxis)item.FindPropertyRelative("arrowAxis").enumValueIndex,
                hasLayer = item.FindPropertyRelative("hasLayer").boolValue,
                innerColor = (ColorType)item.FindPropertyRelative("innerColor").enumValueIndex,
                iceCount = item.FindPropertyRelative("iceCount").intValue,
                isMagic = item.FindPropertyRelative("isMagic").boolValue,
                isKey = item.FindPropertyRelative("isKey").boolValue,
                lockCount = item.FindPropertyRelative("lockCount").intValue
            });
        }

        SerializedProperty doorList = so.FindProperty("doorList");
        for (int i = 0; i < doorList.arraySize; i++)
        {
            SerializedProperty item = doorList.GetArrayElementAtIndex(i);
            doors.Add(new DoorItem
            {
                type = item.FindPropertyRelative("doorType").objectReferenceValue as DoorDataSO,
                pos = item.FindPropertyRelative("pos").vector2IntValue,
                direction = (Direction)item.FindPropertyRelative("direction").enumValueIndex,
                isMagic = item.FindPropertyRelative("isMagic").boolValue,
                iceCount = item.FindPropertyRelative("iceCount").intValue
            });
        }

        size = board != null ? board.BoardSize : new Vector2Int(5, 6);
        if (board != null && board.UnValidCells != null) blocked.UnionWith(board.UnValidCells);
    }

    // Ghi khối, cửa, thông số level vào asset. ApplyModifiedProperties tự ghi Undo
    public void SaveLevel(string undoName)
    {
        SerializedObject so = new SerializedObject(level);
        so.FindProperty("levelNumber").intValue = levelNumber;
        so.FindProperty("timeLimit").floatValue = timeLimit;
        so.FindProperty("difficulty").enumValueIndex = (int)difficulty;
        so.FindProperty("boardData").objectReferenceValue = board;

        SerializedProperty blockList = so.FindProperty("blockList");
        blockList.arraySize = blocks.Count;
        for (int i = 0; i < blocks.Count; i++)
        {
            SerializedProperty item = blockList.GetArrayElementAtIndex(i);
            item.FindPropertyRelative("blockType").objectReferenceValue = blocks[i].type;
            item.FindPropertyRelative("pos").vector2IntValue = blocks[i].pos;
            item.FindPropertyRelative("arrowAxis").enumValueIndex = (int)blocks[i].arrowAxis;
            item.FindPropertyRelative("hasLayer").boolValue = blocks[i].hasLayer;
            item.FindPropertyRelative("innerColor").enumValueIndex = (int)blocks[i].innerColor;
            item.FindPropertyRelative("iceCount").intValue = blocks[i].iceCount;
            item.FindPropertyRelative("isMagic").boolValue = blocks[i].isMagic;
            item.FindPropertyRelative("isKey").boolValue = blocks[i].isKey;
            item.FindPropertyRelative("lockCount").intValue = blocks[i].lockCount;
        }

        SerializedProperty doorList = so.FindProperty("doorList");
        doorList.arraySize = doors.Count;
        for (int i = 0; i < doors.Count; i++)
        {
            SerializedProperty item = doorList.GetArrayElementAtIndex(i);
            item.FindPropertyRelative("doorType").objectReferenceValue = doors[i].type;
            item.FindPropertyRelative("pos").vector2IntValue = doors[i].pos;
            item.FindPropertyRelative("direction").enumValueIndex = (int)doors[i].direction;
            item.FindPropertyRelative("isMagic").boolValue = doors[i].isMagic;
            item.FindPropertyRelative("iceCount").intValue = doors[i].iceCount;
        }

        so.ApplyModifiedProperties();
        Undo.SetCurrentGroupName(undoName);
    }

    // Board dùng chung cho nhiều level thì tách bản riêng trước khi sửa, để không làm hỏng level khác
    public void SaveBoard(string undoName)
    {
        if (board == null || LevelToolAssets.CountLevelsUsingBoard(board) > 1)
        {
            board = LevelToolAssets.CreateBoard(level.name + "_Board", size, blocked);
            SaveLevel(undoName);
            return;
        }

        SerializedObject so = new SerializedObject(board);
        so.FindProperty("boardSize").vector2IntValue = size;
        LevelToolAssets.SetVectorList(so.FindProperty("unValidCells"), blocked.OrderBy(c => c.y).ThenBy(c => c.x));
        so.ApplyModifiedProperties();
        Undo.SetCurrentGroupName(undoName);
    }

    public BlockItem BlockAt(Vector2Int cell) => blocks.LastOrDefault(b => b.Cells.Contains(cell));

    public DoorItem DoorAt(Vector2Int cell) => doors.LastOrDefault(d => d.Cells.Contains(cell));

    // Ô bị nhiều khối cùng chiếm hoặc nằm ngoài bàn: tô đỏ để thấy ngay (kiểm tra đầy đủ ở giai đoạn 2)
    public HashSet<Vector2Int> ConflictCells()
    {
        HashSet<Vector2Int> seen = new HashSet<Vector2Int>();
        HashSet<Vector2Int> conflict = new HashSet<Vector2Int>();
        foreach (BlockItem block in blocks)
        {
            foreach (Vector2Int cell in block.Cells)
            {
                if (!seen.Add(cell) || !IsValidCell(cell)) conflict.Add(cell);
            }
        }
        return conflict;
    }
}
