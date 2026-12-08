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

    private LevelData currentLevel;
    private float timeLeft;
    private int blocksLeft;
    private bool isPlaying;

    private void OnEnable()
    {
        BlockEaterEffects.OnBlockEaten += HandleBlockEaten;
    }

    private void OnDisable()
    {
        BlockEaterEffects.OnBlockEaten -= HandleBlockEaten;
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
        OnLevelStart?.Invoke();
    }

    private void Update()
    {
        if (!isPlaying) return;

        timeLeft -= Time.deltaTime;
        OnTimeChanged?.Invoke(timeLeft);

        if (timeLeft <= 0f) EndGame(false);
    }

    private void HandleBlockEaten()
    {
        if (!isPlaying) return;
        blocksLeft--;
        if (blocksLeft <= 0) EndGame(true);
    }

    private void EndGame(bool win)
    {
        isPlaying = false;
        inputHandler.enabled = false;
        OnGameEnd?.Invoke(win);
    }

    // [MỚI] Dừng đếm giờ khi về Home giữa chừng, nếu không đồng hồ vẫn chạy ngầm rồi báo thua
    public void StopLevel()
    {
        isPlaying = false;
        inputHandler.enabled = false;
        OnLevelStop?.Invoke();
    }

    // [MỚI] Booster Hourglass: cộng thêm giây vào đồng hồ
    public void AddTime(float seconds)
    {
        if (!isPlaying) return;
        timeLeft += seconds;
        OnTimeChanged?.Invoke(timeLeft);
    }

    public void Restart()
    {
        levelManager.LoadLevel(currentLevel);
    }
}