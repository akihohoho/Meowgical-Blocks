using System;
using UnityEngine;

// Ví xu của người chơi (lưu PlayerPrefs). Thắng được cộng xu theo độ khó, mua booster thì trừ.
// Bảng giá / thưởng theo spec: Easy 40, Hard 60, SuperHard 80; Hourglass 100, Magnet 150, Shuffle 200, Wand 400.
public static class Wallet
{
    private const string Key = "Meowgical.Coins";
    private const int StartCoins = 400;   // Người chơi mới có sẵn 400 xu (như Figma)

    public static event Action<int> OnChanged;   // gửi số xu mới

    public static int Coins => PlayerPrefs.GetInt(Key, StartCoins);

    public static void Add(int amount)
    {
        PlayerPrefs.SetInt(Key, Mathf.Max(0, Coins + amount));
        PlayerPrefs.Save();
        OnChanged?.Invoke(Coins);
    }

    // Trừ xu nếu đủ. Trả về false nếu không đủ (không trừ gì)
    public static bool Spend(int amount)
    {
        if (Coins < amount) return false;
        Add(-amount);
        return true;
    }

    public static int WinReward(LevelDifficulty difficulty)
    {
        switch (difficulty)
        {
            case LevelDifficulty.Hard: return 60;
            case LevelDifficulty.SuperHard: return 80;
            default: return 40;
        }
    }

    public static int Price(BoosterType type)
    {
        switch (type)
        {
            case BoosterType.Hourglass: return 100;
            case BoosterType.Magnet: return 150;
            case BoosterType.Shuffle: return 200;
            default: return 400;   // Wand
        }
    }
}
