using System;
using UnityEngine;

// Cài đặt người chơi (lưu PlayerPrefs): tiếng hiệu ứng, nhạc nền, rung, và 3 mức âm lượng (tổng / nhạc / SFX).
// AudioManager đọc SfxGain; MusicFMOD đọc MusicGain + MasterVolume; Haptics đọc VibrateOn. Đổi gì thì bắn OnChanged.
public static class GameSettings
{
    private const string SoundKey = "Meowgical.Settings.Sound";
    private const string MusicKey = "Meowgical.Settings.Music";
    private const string VibrateKey = "Meowgical.Settings.Vibrate";

    public static event Action OnChanged;

    public static bool SoundOn
    {
        get => PlayerPrefs.GetInt(SoundKey, 1) == 1;
        set => Save(SoundKey, value);
    }

    public static bool MusicOn
    {
        get => PlayerPrefs.GetInt(MusicKey, 1) == 1;
        set => Save(MusicKey, value);
    }

    public static bool VibrateOn
    {
        get => PlayerPrefs.GetInt(VibrateKey, 1) == 1;
        set => Save(VibrateKey, value);
    }

    // ----- Âm lượng (0..1), chỉnh bằng 3 thanh trượt trong Settings -----
    private const string MasterVolKey = "Meowgical.Settings.MasterVolume";
    private const string MusicVolKey = "Meowgical.Settings.MusicVolume";
    private const string SfxVolKey = "Meowgical.Settings.SfxVolume";

    public static float MasterVolume { get => PlayerPrefs.GetFloat(MasterVolKey, 1f); set => SaveVolume(MasterVolKey, value); }
    public static float MusicVolume { get => PlayerPrefs.GetFloat(MusicVolKey, 1f); set => SaveVolume(MusicVolKey, value); }
    public static float SfxVolume { get => PlayerPrefs.GetFloat(SfxVolKey, 1f); set => SaveVolume(SfxVolKey, value); }

    // Mức thật khi phát: công tắc tắt thì 0, bật thì theo thanh trượt (âm lượng tổng áp riêng ở listener / master bus)
    public static float MusicGain => MusicOn ? MusicVolume : 0f;
    public static float SfxGain => SoundOn ? SfxVolume : 0f;

    private static void Save(string key, bool value)
    {
        PlayerPrefs.SetInt(key, value ? 1 : 0);
        PlayerPrefs.Save();
        OnChanged?.Invoke();
    }

    // Kéo thanh trượt gọi rất nhiều lần mỗi giây => chỉ ghi vào bộ nhớ, đóng popup mới ghi xuống đĩa (PlayerPrefs.Save)
    private static void SaveVolume(string key, float value)
    {
        PlayerPrefs.SetFloat(key, Mathf.Clamp01(value));
        OnChanged?.Invoke();
    }
}

// Rung nhẹ trên điện thoại (tắt được trong Settings). Unity chỉ có 1 kiểu rung nên dùng tiết chế: có khoảng nghỉ
public static class Haptics
{
    private static float last = -99f;

    public static void Light()
    {
        if (!GameSettings.VibrateOn || Time.unscaledTime - last < 0.12f) return;
        last = Time.unscaledTime;
#if UNITY_ANDROID || UNITY_IOS
        Handheld.Vibrate();
#endif
    }
}
