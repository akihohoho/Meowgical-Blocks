using System;
using DG.Tweening;
using UnityEngine;

// Các tiếng "sự kiện" của game (mechanic, booster, mua bán, popup).
// Chỗ nào cần tiếng chỉ việc gọi Sfx.Play(SfxType.IceBreak, viTri);
// AudioManager nghe sự kiện OnPlay rồi chọn file + lệch trái/phải theo vị trí.
// Nhờ vậy code hiệu ứng không cần biết tới AudioManager.
public enum SfxType
{
    IceCrack,          // băng giảm 1
    IceBreak,          // băng vỡ hẳn
    LockTick,          // ổ khoá nhận thêm 1 chìa (chưa đủ)
    Unlock,            // ổ khoá bật ra
    KeyCollect,        // khối chìa vào cửa, chìa bay đi
    LayerPeel,         // lớp ngoài của khối Layer bị ăn
    BoosterHourglass,
    BoosterMagnet,
    BoosterWand,
    BoosterShuffle,
    BoosterSelect,     // bấm Magnet/Wand: bàn tối lại chờ chọn khối
    BoosterDeny,       // bấm booster không dùng được
    Buy,               // mua thành công
    NewBooster,        // mở khoá booster mới
    Popup,             // popup thông báo / hướng dẫn hiện lên
    LockedTap,         // chạm vào khối đang khoá / đóng băng (thêm ở cuối để không lệch số của các loại cũ)
    Click,             // nút UI dựng bằng code (Settings, popup nhỏ)
    Toggle,            // gạt công tắc trong Settings
    CoinArrive,        // 1 đồng xu bay tới ô xu
    LifeLost,          // mất 1 tim
    WrongDoor,         // đẩy khối vào cửa sai màu, mèo lắc đầu
}

public static class Sfx
{
    public static event Action<SfxType, Vector2> OnPlay;

    // pos: vị trí trên thế giới (để lệch trái/phải). Bỏ trống = giữa màn hình
    public static void Play(SfxType type, Vector2 pos = default) => OnPlay?.Invoke(type, pos);

    // Phát sau 1 khoảng (ví dụ chờ chìa bay tới ổ khoá rồi mới kêu)
    public static void PlayDelayed(SfxType type, Vector2 pos, float delay)
    {
        if (delay <= 0f) { Play(type, pos); return; }
        DOVirtual.DelayedCall(delay, () => Play(type, pos));
    }
}
