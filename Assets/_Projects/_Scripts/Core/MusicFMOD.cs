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

    private EventInstance music;
    private EventReference playing;
    private EventInstance pauseSnap;
    private EventInstance duckSnap;

    private void Start() => PlayMusic(menuMusic);

    private void OnEnable()
    {
        gameManager.OnLevelStart += HandleLevelStart;
        gameManager.OnLevelStop += HandleLevelStop;
        gameManager.OnTimeChanged += HandleTime;
        gameManager.OnGameEnd += HandleGameEnd;
        PauseController.OnPaused += HandlePause;
        PauseController.OnResumed += HandleResume;
    }

    private void OnDisable()
    {
        gameManager.OnLevelStart -= HandleLevelStart;
        gameManager.OnLevelStop -= HandleLevelStop;
        gameManager.OnTimeChanged -= HandleTime;
        gameManager.OnGameEnd -= HandleGameEnd;
        PauseController.OnPaused -= HandlePause;
        PauseController.OnResumed -= HandleResume;
    }

    // Đang phát đúng bài đó thì giữ nguyên, để restart không phát lại từ đầu
    private void PlayMusic(EventReference next)
    {
        if (music.isValid() && playing.Guid.Equals(next.Guid)) return;
        StopMusic();
        music = RuntimeManager.CreateInstance(next);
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
        music.getPlaybackState(out PLAYBACK_STATE state);
        if (state == PLAYBACK_STATE.STOPPED) music.start();
    }

    private void HandleLevelStart()
    {
        StopSnapshot(ref duckSnap);
        StopSnapshot(ref pauseSnap);   // Restart từ popup Pause: gỡ luôn snapshot Pause cho chắc
        PlayMusic(gameMusic);
        music.setParameterByName("Tension", 0f);
    }

    private void HandleLevelStop()
    {
        StopSnapshot(ref duckSnap);
        StopSnapshot(ref pauseSnap);   // Về Home từ popup Pause
        PlayMusic(menuMusic);
    }

    private void HandleTime(float timeLeft)
    {
        // TODO 2: còn nhiều hơn lowTime giây -> 0, về 0 giây -> 1, ở giữa tăng đều
        float tension = 1f - Mathf.Clamp01(timeLeft / lowTime);
        music.setParameterByName("Tension", tension);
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