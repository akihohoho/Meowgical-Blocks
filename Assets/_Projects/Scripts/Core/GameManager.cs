using System;
using UnityEngine;

public class GameManager : MonoBehaviour
{
    [SerializeField] private LevelManager levelManager;
    [SerializeField] private InputHandler inputHandler;

    public event Action<float> OnTimeChanged;   // gửi số giây còn lại
    public event Action<bool> OnGameEnd;        // true = thắng, false = thua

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
    public void StartLevel(LevelData level)
    {
        currentLevel = level;
        timeLeft = level.TimeLimit;
        blocksLeft = level.BlockList.Count;
        inputHandler.enabled = true;
        isPlaying = true;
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
    }

    public void Restart()
    {
        levelManager.LoadLevel(currentLevel);
    }
}