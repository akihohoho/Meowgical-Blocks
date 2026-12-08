using UnityEngine;

[System.Serializable]
public class BlockPlacement // Class này dùng để gán vị trí ban đầu (initial setup) không thay đổi dùng để restart hoặc loadd
{
    public BlockDataSO  blockType;
    public Vector2Int pos;

    // [MỚI] Dữ liệu cơ chế. Giá trị mặc định = khối thường, nên level cũ không đổi.
    // Game CHƯA dùng các trường này: mỗi cơ chế sẽ được viết vào luật game ở bước sau.
    public MoveAxis arrowAxis;        // Arrow: chỉ đi theo trục này
    public bool hasLayer;             // Layer: màu đang thấy (blockType) là lớp trên
    public ColorType innerColor;      // Layer: màu lớp trong, lộ ra sau khi lớp trên thoát
    public int iceCount;              // Ice: cần bao nhiêu khối khác thoát thì vỡ băng (0 = không có băng)
    public bool isMagic;              // Magic: chỉ thoát qua cửa phép
    public bool isKey;                // Key: thoát ra thì mở 1 chìa
    public int lockCount;             // Lock: cần bao nhiêu chìa mới mở khóa (0 = không khóa)
    public int keyId;                 // Key: mã chìa (0 = không phải chìa)
    public int lockId;                // Lock: mã ổ khoá, mở bằng chìa cùng mã (0 = không khoá)
}
