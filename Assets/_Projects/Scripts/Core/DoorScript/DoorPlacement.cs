using UnityEngine;

[System.Serializable]
public class DoorPlacement
{
    public Vector2Int pos;
    public DoorDataSO doorType;
    public Direction direction;

    // [MỚI] Dữ liệu cơ chế. Giá trị mặc định = cửa thường. Game CHƯA dùng các trường này.
    public bool isMagic;              // Magic: cửa phép, khối phép chỉ thoát qua cửa này
    public int iceCount;              // Ice: cần bao nhiêu khối thoát thì cửa vỡ băng (0 = không có băng)
}
