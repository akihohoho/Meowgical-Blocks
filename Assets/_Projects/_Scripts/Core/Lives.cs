using System;
using UnityEngine;

// Tim (mạng) của người chơi, lưu PlayerPrefs.
//  - Tối đa 5 tim. Thua / Restart / về Home giữa chừng => mất 1 tim.
//  - Cứ 20 phút (giờ thật, kể cả khi tắt game) hồi 1 tim.
//  - Hết tim thì không vào chơi được, có thể mua đầy tim bằng 200 xu.
public static class Lives
{
    public const int Max = 5;
    public const int RefillPrice = 200;
    private const double RegenMinutes = 20;

    private const string CountKey = "Meowgical.Lives";
    private const string TimeKey = "Meowgical.Lives.Since";   // Mốc bắt đầu đếm giờ hồi tim

    public static event Action<int> OnChanged;   // gửi số tim mới

    // Số tim hiện tại (tự cộng thêm số tim đã hồi được từ lần trước tới giờ)
    public static int Count
    {
        get
        {
            Regen();
            return PlayerPrefs.GetInt(CountKey, Max);
        }
    }

    public static bool IsFull => Count >= Max;

    // Còn bao lâu nữa hồi 1 tim (tim đầy thì = 0)
    public static TimeSpan TimeToNext
    {
        get
        {
            if (Count >= Max) return TimeSpan.Zero;
            TimeSpan passed = DateTime.UtcNow - Since();
            TimeSpan left = TimeSpan.FromMinutes(RegenMinutes) - passed;
            return left < TimeSpan.Zero ? TimeSpan.Zero : left;
        }
    }

    // Mất 1 tim. Đang đầy thì bắt đầu đếm giờ hồi từ bây giờ
    public static void LoseOne(bool playSound = true)
    {
        int count = Count;
        if (count <= 0) return;
        if (count >= Max) SetSince(DateTime.UtcNow);
        Save(count - 1);
        if (playSound) Sfx.Play(SfxType.LifeLost);
    }

    // Mua đầy tim bằng xu. Không đủ xu thì trả về false
    public static bool BuyRefill()
    {
        if (IsFull || !Wallet.Spend(RefillPrice)) return false;
        Save(Max);
        return true;
    }

    // Tính số tim đã hồi được trong lúc chờ (mỗi 20 phút +1)
    private static void Regen()
    {
        int count = PlayerPrefs.GetInt(CountKey, Max);
        if (count >= Max) return;

        double minutes = (DateTime.UtcNow - Since()).TotalMinutes;
        int gained = (int)(minutes / RegenMinutes);
        if (gained <= 0) return;

        int newCount = Mathf.Min(Max, count + gained);
        // Giữ phần lẻ thời gian để tim kế tiếp vẫn hồi đúng giờ
        SetSince(Since().AddMinutes(gained * RegenMinutes));
        Save(newCount);
    }

    private static void Save(int count)
    {
        PlayerPrefs.SetInt(CountKey, count);
        PlayerPrefs.Save();
        OnChanged?.Invoke(count);
    }

    private static DateTime Since()
    {
        string saved = PlayerPrefs.GetString(TimeKey, "");
        return long.TryParse(saved, out long ticks) ? new DateTime(ticks, DateTimeKind.Utc) : DateTime.UtcNow;
    }

    private static void SetSince(DateTime time) => PlayerPrefs.SetString(TimeKey, time.Ticks.ToString());
}
