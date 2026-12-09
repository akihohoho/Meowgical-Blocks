using System;
using UnityEngine;

public class GameManager : MonoBehaviour
{
    [SerializeField] private LevelManager levelManager;
    [SerializeField] private InputHandler inputHandler;

    public event Action<float> OnTimeChanged;   // gửi số giây còn lại
    public event Action<bool> OnGameEnd;        // true = thắng, false = thua
    public event Action OnLevelStart;           // vừa vào màn chơi
    public event Action OnLevelStop;            // rời màn chơi giữa chừng (về Home)
    public event Action<float> OnFreezeChanged; // booster Hourglass: số giây đóng băng còn lại (0 = hết băng)
    public event Action<float> OnProgressChanged;

    private LevelData currentLevel;
    private float timeLeft;
    private int blocksLeft;
    private bool isPlaying;
    private bool clockRunning;    // Đồng hồ chỉ bắt đầu chạy khi người chơi chạm vào bàn/khối lần đầu
    private float freezeLeft;     // > 0: đồng hồ đang bị đóng băng (booster Hourglass), không trừ giờ

    public bool ClockRunning => clockRunning;
    public event Action OnClockStart;           // lần chạm đầu tiên của level: bắt đầu tính giờ

    private void OnEnable()
    {
        BlockEaterEffects.OnBlockEaten += HandleBlockEaten;
        inputHandler.OnPress += HandleFirstTouch;
    }

    private void OnDisable()
    {
        BlockEaterEffects.OnBlockEaten -= HandleBlockEaten;
        inputHandler.OnPress -= HandleFirstTouch;
    }

    // Chạm bàn/khối lần đầu => bắt đầu đếm giờ
    private void HandleFirstTouch(Vector2 pos)
    {
        if (!isPlaying || clockRunning) return;
        if (!GridManager.instance.IsInsideTheBoard(GridManager.instance.WorldToGrid(pos))) return;   // Bấm nút UI không tính
        clockRunning = true;
        OnClockStart?.Invoke();
    }

    // LevelManager gọi sau khi load xong level
    public bool IsPlaying => isPlaying;

    public void StartLevel(LevelData level)
    {
        Time.timeScale = 1f;      // Phòng trường hợp còn sót timeScale = 0 từ popup Pause
        currentLevel = level;
        timeLeft = level.TimeLimit;
        blocksLeft = level.BlockList.Count;
        inputHandler.enabled = true;
        isPlaying = true;
        clockRunning = false;
        ClearFreeze();
        OnLevelStart?.Invoke();
        OnProgressChanged?.Invoke(0f);
        OnTimeChanged?.Invoke(timeLeft);   // Hiện đủ giờ ngay, nhưng chưa trừ
    }

    private void Update()
    {
        if (!isPlaying || !clockRunning) return;

        // Đang đóng băng: trừ thời gian băng thay vì trừ giờ chơi
        float elapsed = Time.deltaTime;
        if (freezeLeft > 0f && elapsed > 0f)
        {
            float frozenElapsed = Mathf.Min(freezeLeft, elapsed);
            freezeLeft -= frozenElapsed;
            elapsed -= frozenElapsed;
            OnFreezeChanged?.Invoke(freezeLeft);
        }

        if (elapsed <= 0f) return;
        timeLeft -= elapsed;
        OnTimeChanged?.Invoke(timeLeft);

        if (timeLeft <= 0f) EndGame(false);
    }

    private void HandleBlockEaten()
    {
        if (!isPlaying) return;
        blocksLeft--;
        int total = currentLevel.BlockList.Count;
        if (total > 0) OnProgressChanged?.Invoke(1f - Mathf.Clamp01((float)blocksLeft / total));
        if (blocksLeft <= 0) EndGame(true);
    }

    private void EndGame(bool win)
    {
        isPlaying = false;
        inputHandler.enabled = false;
        ClearFreeze();
        OnGameEnd?.Invoke(win);
    }

    // [MỚI] Dừng đếm giờ khi về Home giữa chừng, nếu không đồng hồ vẫn chạy ngầm rồi báo thua
    public void StopLevel()
    {
        isPlaying = false;
        inputHandler.enabled = false;
        ClearFreeze();
        OnLevelStop?.Invoke();
    }

    // Booster Hourglass: đóng băng đồng hồ trong vài giây (dùng tiếp khi đang băng thì cộng dồn)
    public bool IsFrozen => freezeLeft > 0f;

    public void FreezeTime(float seconds)
    {
        if (!isPlaying || seconds <= 0f) return;
        freezeLeft += seconds;
        if (!clockRunning)     // Dùng booster cũng tính là đã bắt đầu chơi
        {
            clockRunning = true;
            OnClockStart?.Invoke();
        }
        OnFreezeChanged?.Invoke(freezeLeft);
    }

    private void ClearFreeze()
    {
        if (freezeLeft <= 0f) return;
        freezeLeft = 0f;
        OnFreezeChanged?.Invoke(0f);
    }

    public void Restart()
    {
        levelManager.LoadLevel(currentLevel);
    }
}
