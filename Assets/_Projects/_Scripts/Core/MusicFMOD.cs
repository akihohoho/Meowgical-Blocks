using FMOD.Studio;
using FMODUnity;
using UnityEngine;

// Nhạc nền chạy bằng FMOD: đổi bài menu/màn chơi, Tension khi sắp hết giờ, snapshot Pause và Duck
public class MusicFMOD : MonoBehaviour
{
    [SerializeField] private GameManager gameManager;
    [SerializeField] private EventReference menuMusic;     // event:/Music/Menu
    [SerializeField] private EventReference gameMusic;     // event:/Music/Game
    [SerializeField] private EventReference pauseSnapshot; // snapshot:/Pause
    [SerializeField] private EventReference duckSnapshot;  // snapshot:/Duck
    [SerializeField] private float lowTime = 30f;          // còn bao nhiêu giây thì nhạc bắt đầu nhanh lên
    [SerializeField, Range(0.8f, 1f)] private float frozenPitch = 0.92f;

    private EventInstance music;
    private EventReference playing;
    private EventInstance pauseSnap;
    private EventInstance duckSnap;
    private float currentPitch = 1f;
    private float targetPitch = 1f;
    private float progress;
    private float targetProgress;

    private void Start()
    {
        PlayMusic(menuMusic);
        ApplyMusicSetting();   // Áp âm lượng tổng đã lưu ngay khi mở game
    }

    private void OnEnable()
    {
        gameManager.OnLevelStart += HandleLevelStart;
        gameManager.OnLevelStop += HandleLevelStop;
        gameManager.OnTimeChanged += HandleTime;
        gameManager.OnFreezeChanged += HandleFreeze;
        gameManager.OnProgressChanged += HandleProgress;
        gameManager.OnGameEnd += HandleGameEnd;
        PauseController.OnPaused += HandlePause;
        PauseController.OnResumed += HandleResume;
        GameSettings.OnChanged += ApplyMusicSetting;
    }

    // Settings đổi (công tắc Music, thanh trượt Nhạc / Tổng): áp ngay lên bài đang phát.
    // Âm lượng tổng: FMOD master bus ("bus:/" = mọi thứ FMOD phát: nhạc, tiếng mèo) + AudioListener.volume (mọi tiếng Unity)
    private void ApplyMusicSetting()
    {
        if (music.isValid()) music.setVolume(GameSettings.MusicGain);
        float master = GameSettings.MasterVolume;
        AudioListener.volume = master;
        try { RuntimeManager.GetBus("bus:/").setVolume(master); }
        catch (System.Exception) { }   // Bank chưa nạp (FMOD lỗi khởi động) thì bỏ qua, không làm hỏng game
    }

    private void OnDisable()
    {
        gameManager.OnLevelStart -= HandleLevelStart;
        gameManager.OnLevelStop -= HandleLevelStop;
        gameManager.OnTimeChanged -= HandleTime;
        gameManager.OnFreezeChanged -= HandleFreeze;
        gameManager.OnProgressChanged -= HandleProgress;
        gameManager.OnGameEnd -= HandleGameEnd;
        PauseController.OnPaused -= HandlePause;
        PauseController.OnResumed -= HandleResume;
        GameSettings.OnChanged -= ApplyMusicSetting;
        ResetPitch();
    }

    // Đang phát đúng bài đó thì giữ nguyên, để restart không phát lại từ đầu
    private void PlayMusic(EventReference next)
    {
        if (music.isValid() && playing.Guid.Equals(next.Guid)) return;
        StopMusic();
        music = RuntimeManager.CreateInstance(next);
        music.setVolume(GameSettings.MusicGain);   // Công tắc + thanh trượt Nhạc trong Settings
        music.start();
        playing = next;
    }

    private void StopMusic()
    {
        if (!music.isValid()) return;
        EventInstance old = music;
        music.clearHandle();  // Bỏ tham chiếu trước để Update không phát lại bài đang tắt dần
        old.stop(STOP_MODE.ALLOWFADEOUT);
        old.release();        // FMOD giải phóng khi dừng xong, không rò bộ nhớ
    }

    // Hết bài mà event FMOD không có vùng lặp (loop region) thì tự phát lại từ đầu
    private void Update()
    {
        if (!music.isValid()) return;
        if (currentPitch != targetPitch)
        {
            currentPitch = Mathf.MoveTowards(currentPitch, targetPitch, Time.unscaledDeltaTime * 0.4f);
            music.setPitch(currentPitch);
        }
        if (progress != targetProgress)
        {
            progress = Mathf.MoveTowards(progress, targetProgress, Time.deltaTime * 1.4f);
            music.setParameterByName("Progress", progress);
        }
        music.getPlaybackState(out PLAYBACK_STATE state);
        if (state == PLAYBACK_STATE.STOPPED) music.start();
    }

    private void HandleLevelStart()
    {
        StopSnapshot(ref duckSnap);
        StopSnapshot(ref pauseSnap);   // Restart từ popup Pause: gỡ luôn snapshot Pause cho chắc
        PlayMusic(gameMusic);
        ResetPitch();
        music.setParameterByName("Tension", 0f);
        progress = targetProgress = 0f;
        music.setParameterByName("Progress", 0f);
    }

    private void HandleLevelStop()
    {
        StopSnapshot(ref duckSnap);
        StopSnapshot(ref pauseSnap);   // Về Home từ popup Pause
        ResetPitch();
        progress = targetProgress = 0f;
        PlayMusic(menuMusic);
    }

    private void HandleTime(float timeLeft)
    {
        // TODO 2: còn nhiều hơn lowTime giây -> 0, về 0 giây -> 1, ở giữa tăng đều
        float tension = 1f - Mathf.Clamp01(timeLeft / lowTime);
        music.setParameterByName("Tension", tension);
    }

    private void HandleFreeze(float secondsLeft)
    {
        if (playing.Guid.Equals(gameMusic.Guid))
            targetPitch = secondsLeft > 0f ? frozenPitch : 1f;
    }

    private void HandleProgress(float cleared) => targetProgress = cleared;

    private void ResetPitch()
    {
        currentPitch = targetPitch = 1f;
        if (music.isValid()) music.setPitch(1f);
    }

    private void HandleGameEnd(bool won) => StartSnapshot(ref duckSnap, duckSnapshot);
    private void HandlePause() => StartSnapshot(ref pauseSnap, pauseSnapshot);
    private void HandleResume() => StopSnapshot(ref pauseSnap);

    // Snapshot cũng là một EventInstance: start để bật, stop để tắt
    private void StartSnapshot(ref EventInstance snap, EventReference reference)
    {
        if (snap.isValid()) return;
        snap = RuntimeManager.CreateInstance(reference);
        snap.start();
    }

    private void StopSnapshot(ref EventInstance snap)
    {
        if (!snap.isValid()) return;
        snap.stop(STOP_MODE.ALLOWFADEOUT);
        snap.release();
        snap.clearHandle();
    }

    private void OnDestroy()
    {
        StopMusic();
        StopSnapshot(ref pauseSnap);
        StopSnapshot(ref duckSnap);
    }
}
